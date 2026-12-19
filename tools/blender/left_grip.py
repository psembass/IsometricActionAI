"""Left-hand grip on the sword for mocap editing scenes (see mocap_edit_scene.py).

Adds to the Hero_Rig:
- LeftGrip: an empty parented to weapon_slot_r (so it rides on the sword), where the left wrist goes.
- An IK constraint on lowerarm_l (chain of 2: upper arm and forearm) aiming at LeftGrip, and a Copy Rotation
  constraint on hand_l taking LeftGrip's rotation.
- A "grip" slider (0..1) on the hand_l bone that drives both constraints' influence: 0 leaves the left arm on
  its own keys, 1 locks the hand on the hilt. Key it per take to put the hand on and take it off the sword.
  The driver is a plain average of one property, so it works without allowing Python auto-run.

Run inside Blender on an open editing scene (Scripting tab > Text > Open this file > Run Script, Alt+P):
  1. Go to a frame where the left hand is posed correctly on the hilt.
  2. Run the script. It adds the setup if missing (running it again does not duplicate anything), moves
     LeftGrip to the left hand's current pose (measured with the grip constraints off) and saves that grip,
     relative to the sword, to left_grip.json next to this script. New scenes built by mocap_edit_scene.py
     start with that saved grip.
  3. Save the .blend.
  It then lists the frames where grip is on but the arm is too short to reach LeftGrip (the System Console
  shows it: Window > Toggle System Console). Run it again after keying grip to re-check; that also
  re-captures the grip from the current frame, so run it on a frame where the hand is posed on the hilt.
"""
import json
import os

import bpy
from mathutils import Matrix, Quaternion, Vector

RIG_NAME = "Hero_Rig"
SLOT_NAME = "weapon_slot_r"
GRIP_NAME = "LeftGrip"
PROP = "grip"
HAND = "hand_l"
FOREARM = "lowerarm_l"
IK_NAME = "LeftGrip IK"
ROT_NAME = "LeftGrip Rotation"
JSON_NAME = "left_grip.json"


def json_path():
    """left_grip.json beside this script: found from __file__, or by walking up from the open .blend."""
    dirs = []
    here = globals().get("__file__")
    if here:
        dirs.append(os.path.dirname(os.path.abspath(here)))
    if bpy.data.filepath:
        d = os.path.dirname(bpy.data.filepath)
        for _ in range(8):
            dirs.append(os.path.join(d, "tools", "blender"))
            d = os.path.dirname(d)
    for d in dirs:
        if os.path.isfile(os.path.join(d, "left_grip.py")):
            return os.path.join(d, JSON_NAME)
    return None


def _constraint(pose_bone, name, kind):
    con = pose_bone.constraints.get(name)
    if con is None:
        con = pose_bone.constraints.new(kind)
        con.name = name
    return con


def _drive_influence(rig, con):
    path = con.path_from_id("influence")
    rig.driver_remove(path)
    fc = rig.driver_add(path)
    for m in list(fc.modifiers):
        fc.modifiers.remove(m)
    drv = fc.driver
    drv.type = "AVERAGE"
    var = drv.variables.new()
    var.name = PROP
    var.type = "SINGLE_PROP"
    var.targets[0].id_type = "OBJECT"
    var.targets[0].id = rig
    var.targets[0].data_path = f'pose.bones["{HAND}"]["{PROP}"]'


def setup(rig):
    """Adds LeftGrip, the two constraints and the grip slider. Safe to run again."""
    slot = bpy.data.objects.get(SLOT_NAME)
    if slot is None:
        raise RuntimeError(f"No {SLOT_NAME} empty: build the scene with mocap_edit_scene.py")

    grip = bpy.data.objects.get(GRIP_NAME)
    if grip is None:
        grip = bpy.data.objects.new(GRIP_NAME, None)
        for coll in slot.users_collection:
            coll.objects.link(grip)
        grip.parent = slot
        grip.matrix_parent_inverse = Matrix.Identity(4)
    grip.empty_display_type = "SPHERE"
    grip.empty_display_size = 0.03
    grip.rotation_mode = "QUATERNION"

    hand = rig.pose.bones[HAND]
    if PROP not in hand.keys():
        hand[PROP] = 0.0
    hand.id_properties_ui(PROP).update(
        min=0.0, max=1.0, soft_min=0.0, soft_max=1.0,
        description="0: left arm follows its own keys. 1: left hand locked on the sword at LeftGrip",
    )

    ik = _constraint(rig.pose.bones[FOREARM], IK_NAME, "IK")
    ik.target = grip
    ik.chain_count = 2
    ik.use_tail = True
    ik.use_stretch = False
    ik.use_rotation = False

    rot = _constraint(hand, ROT_NAME, "COPY_ROTATION")
    rot.target = grip
    rot.owner_space = "WORLD"
    rot.target_space = "WORLD"

    _drive_influence(rig, ik)
    _drive_influence(rig, rot)
    return grip


def capture(rig, grip):
    """Moves the grip to the left hand's pose at the current frame, measured with the grip constraints off.

    Its position is the forearm's end (where the IK puts it), not the hand bone's start: in this rig the two are
    3.8 cm apart, so the hand, following the forearm, lands where it was posed. Its rotation is the hand's.
    """
    cons = [rig.pose.bones[FOREARM].constraints[IK_NAME], rig.pose.bones[HAND].constraints[ROT_NAME]]
    muted = [c.mute for c in cons]
    for c in cons:
        c.mute = True
    bpy.context.view_layer.update()
    rot = (rig.matrix_world @ rig.pose.bones[HAND].matrix).to_quaternion()
    wrist = rig.matrix_world @ rig.pose.bones[FOREARM].tail
    for c, was in zip(cons, muted):
        c.mute = was
    grip.matrix_world = Matrix.LocRotScale(wrist, rot, Vector((1.0, 1.0, 1.0)))
    bpy.context.view_layer.update()


def save(grip, path):
    loc, rot, scale = grip.matrix_basis.decompose()
    data = {
        "note": "LeftGrip relative to weapon_slot_r (Blender, Hero_Rig at 1:1). Written by left_grip.py.",
        "location": list(loc),
        "rotation_wxyz": list(rot),
        "scale": list(scale),
    }
    with open(path, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)


def apply_saved(grip, path):
    """Places the grip from left_grip.json. Returns False when there is no saved grip."""
    if not path or not os.path.isfile(path):
        return False
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    grip.matrix_basis = Matrix.LocRotScale(
        Vector(data["location"]), Quaternion(data["rotation_wxyz"]), Vector(data["scale"]))
    return True


def out_of_reach(rig, grip, scene, tolerance_m=0.005):
    """Frames with grip on (above 0) where LeftGrip is farther from the shoulder than the arm is long.

    Returns [(frame, gap in cm)]. Measured from the shoulder, so frames where the grip is only partly blended
    in are not counted.
    """
    hand = rig.pose.bones[HAND]
    w = rig.matrix_world
    upper, fore = rig.data.bones["upperarm_l"], rig.data.bones[FOREARM]
    reach = ((w @ upper.tail_local - w @ upper.head_local).length
             + (w @ fore.tail_local - w @ fore.head_local).length)
    current = scene.frame_current
    misses = []
    for f in range(scene.frame_start, scene.frame_end + 1):
        scene.frame_set(f)
        if float(hand.get(PROP, 0.0)) <= 0.0:
            continue
        gap = (grip.matrix_world.to_translation() - w @ rig.pose.bones["upperarm_l"].head).length - reach
        if gap > tolerance_m:
            misses.append((f, round(gap * 100, 1)))
    scene.frame_set(current)
    return misses


def ranges(misses):
    """[(frame, gap)] -> "90-110 (worst 22.1 cm at 90), ..." """
    out, start, prev, worst = [], None, None, (0, 0)
    for f, gap in misses + [(None, 0)]:
        if start is not None and (f is None or f != prev + 1):
            out.append(f"{start}-{prev} (worst {worst[1]} cm at {worst[0]})")
            start = None
        if f is None:
            break
        if start is None:
            start, worst = f, (f, gap)
        elif gap > worst[1]:
            worst = (f, gap)
        prev = f
    return ", ".join(out)


def run_in_open_file():
    rig = bpy.data.objects.get(RIG_NAME)
    if rig is None or rig.type != "ARMATURE":
        raise RuntimeError(f"No armature named {RIG_NAME} in this file")
    grip = setup(rig)
    capture(rig, grip)
    path = json_path()
    if path:
        save(grip, path)
    scene = bpy.context.scene
    frame = scene.frame_current
    where = path if path else "nowhere (tools/blender not found; the grip is set in this file only)"
    print(f"LEFT GRIP OK: captured from frame {frame}, saved to {where}")
    misses = out_of_reach(rig, grip, scene)
    if misses:
        print("Out of reach while grip is on (bring the sword or right arm closer to the body there): "
              + ranges(misses))
    else:
        print("Reach check: the left hand reaches the grip on every frame where grip is on.")
    return frame, where


if __name__ == "__main__":
    run_in_open_file()
