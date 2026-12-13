"""Retarget a Mixamo-named mocap clip onto the player's Mesh2Motion rig and export it as an FBX.

Run headless (no Blender add-on needed):
  blender -b --factory-startup --python tools/blender/retarget_mocap.py -- <mocap.fbx> <rig.fbx> <out.fbx> [clip_name] [--turn DEG]

It is a command-line script: run it from a terminal, not from Blender's Text editor.
--turn DEG turns the whole clip about the vertical after the automatic facing fix: positive turns the character
to its left, negative to its right (use it when the first frame's stance makes the clip face the wrong way).

<rig.fbx> is any FBX that holds the player rig (root/pelvis/spine_01/...), for example
game/Assets/Art/Animations/hit-chest.fbx. Only its armature and rest pose are used; its own animation is dropped.

How it works: for every mapped bone the source's world rotation change from its rest pose is applied to the
target bone's rest pose. Before that, each target rest bone is turned so it points the same way as its source
rest bone (this absorbs small T-pose / A-pose differences). The pelvis also takes the hips' movement, scaled by
the ratio of the two hip heights; its horizontal movement is measured from the first frame so the clip starts
in place, and the whole motion is turned so the first frame faces like the rest pose. Unmapped bones (root, leaves, weapon slot) keep their rest pose. The exported FBX holds the armature
and one baked action only.
"""
import math
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

# Source (Mixamo-style names, no prefix) -> target (Mesh2Motion rig).
BONE_MAP = {
    "Hips": "pelvis",
    "Spine": "spine_01",
    "Spine1": "spine_02",
    "Spine2": "spine_03",
    "Neck": "neck_01",
    "Head": "head",
}
for side_src, side_tgt in (("Left", "l"), ("Right", "r")):
    BONE_MAP.update({
        f"{side_src}Shoulder": f"clavicle_{side_tgt}",
        f"{side_src}Arm": f"upperarm_{side_tgt}",
        f"{side_src}ForeArm": f"lowerarm_{side_tgt}",
        f"{side_src}Hand": f"hand_{side_tgt}",
        f"{side_src}UpLeg": f"thigh_{side_tgt}",
        f"{side_src}Leg": f"calf_{side_tgt}",
        f"{side_src}Foot": f"foot_{side_tgt}",
        f"{side_src}ToeBase": f"ball_{side_tgt}",
    })
    for finger in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
        for i in (1, 2, 3):
            BONE_MAP[f"{side_src}Hand{finger}{i}"] = f"{finger.lower()}_0{i}_{side_tgt}"

# The pelvis keeps its own rest orientation: hip bone directions are arbitrary between rigs.
NO_DIRECTION_FIX = {"Hips"}


def import_armature(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    arms = [o for o in new if o.type == "ARMATURE"]
    if len(arms) != 1:
        raise RuntimeError(f"{path}: expected one armature, found {len(arms)}")
    return arms[0], new


def world_rest_rot(obj, bone):
    return (obj.matrix_world @ bone.matrix_local).to_quaternion()


def world_dir(obj, bone, child_name):
    """World direction from the bone's head to its mapped child's head (or its own tail when it has none)."""
    head = obj.matrix_world @ bone.head_local
    if child_name is not None:
        end = obj.matrix_world @ obj.data.bones[child_name].head_local
    else:
        end = obj.matrix_world @ bone.tail_local
    return (end - head).normalized()


def mapped_child(bones, name, mapped):
    kids = [c.name for c in bones[name].children if c.name in mapped]
    return kids[0] if len(kids) == 1 else None


def retarget(src, tgt, frame_step=1, in_place=False, turn_deg=0.0):
    """Keys the source armature's action onto the target armature as a new action.

    Every source frame f0..f1 becomes target frame (f - f0) * frame_step + 1, so frame_step 2 turns a 30 fps
    take into 60 fps frame numbers (keys on every other frame, interpolated between). turn_deg adds a turn about the vertical after the automatic
    facing fix (positive: to the character's left). With in_place, the pelvis
keeps only the hips' up/down movement, not their horizontal travel. Returns a dict of stats.
    """
    scene = bpy.context.scene
    src_action = src.animation_data.action
    f0, f1 = (int(round(x)) for x in src_action.frame_range)
    missing = [s for s, t in BONE_MAP.items() if s not in src.data.bones or t not in tgt.data.bones]
    if missing:
        raise RuntimeError(f"Bones missing for: {missing}")

    sb, tb = src.data.bones, tgt.data.bones
    src_mapped = set(BONE_MAP)
    tgt_to_src = {t: s for s, t in BONE_MAP.items()}

    # Rest data, all in world space.
    s_rest = {s: world_rest_rot(src, sb[s]) for s in BONE_MAP}
    t_rest_fixed = {}
    for s, t in BONE_MAP.items():
        t_rest = world_rest_rot(tgt, tb[t])
        if s in NO_DIRECTION_FIX:
            t_rest_fixed[t] = t_rest
            continue
        s_child = mapped_child(sb, s, src_mapped)
        t_child = BONE_MAP[s_child] if s_child else None
        fix = world_dir(tgt, tb[t], t_child).rotation_difference(world_dir(src, sb[s], s_child))
        t_rest_fixed[t] = fix @ t_rest

    s_obj_rot = src.matrix_world.to_quaternion()
    t_obj_rot_inv = tgt.matrix_world.to_quaternion().inverted()
    t_world_inv = tgt.matrix_world.inverted()

    hips_rest = src.matrix_world @ sb["Hips"].head_local
    pelvis_rest = tgt.matrix_world @ tb["pelvis"].head_local
    ratio = pelvis_rest.z / hips_rest.z
    scene.frame_set(f0)
    hips_first = src.matrix_world @ src.pose.bones["Hips"].head

    # The performer may face any way on the first frame. Turn the whole motion about the vertical so the
    # first frame faces like the rest pose (left thigh to right thigh, flattened to the ground plane).
    def across_hips(left, right):
        v = left - right
        return Vector((v.x, v.y, 0.0)).normalized()

    rest_across = across_hips(src.matrix_world @ sb["LeftUpLeg"].head_local, src.matrix_world @ sb["RightUpLeg"].head_local)
    first_across = across_hips(src.matrix_world @ src.pose.bones["LeftUpLeg"].head,
                               src.matrix_world @ src.pose.bones["RightUpLeg"].head)
    face_fix = first_across.rotation_difference(rest_across)  # a turn about world Z only
    face_fix_deg = math.degrees(face_fix.angle)
    # Extra turn chosen by the user. The rig faces -Y with its left on +X, so a positive turn about +Z turns it left.
    face_fix = Quaternion(Vector((0.0, 0.0, 1.0)), math.radians(turn_deg)) @ face_fix

    # Parents before children.
    order = []

    def walk(bone):
        order.append(bone)
        for c in bone.children:
            walk(c)

    for b in tb:
        if b.parent is None:
            walk(b)

    for pb in tgt.pose.bones:
        pb.rotation_mode = "QUATERNION"

    prev_q = {}
    max_travel = 0.0
    for f in range(f0, f1 + 1):
        scene.frame_set(f)
        pose_arm = {}  # target bone name -> armature-space pose matrix this frame
        for bone in order:
            parent = bone.parent
            parent_pose = pose_arm[parent.name] if parent else Matrix.Identity(4)
            # Where the bone sits when it only follows its parent.
            follow = parent_pose @ parent.matrix_local.inverted() @ bone.matrix_local if parent else bone.matrix_local.copy()
            s = tgt_to_src.get(bone.name)
            if s is None:
                pose_arm[bone.name] = follow
                continue
            s_now = s_obj_rot @ src.pose.bones[s].matrix.to_quaternion()
            delta = face_fix @ s_now @ s_rest[s].inverted()
            rot_arm = t_obj_rot_inv @ (delta @ t_rest_fixed[bone.name])
            loc_arm = follow.to_translation()
            if s == "Hips":
                hips_now = src.matrix_world @ src.pose.bones["Hips"].head
                move = face_fix @ Vector((hips_now.x - hips_first.x, hips_now.y - hips_first.y, 0.0))
                move = Vector((move.x, move.y, hips_now.z - hips_rest.z)) * ratio
                max_travel = max(max_travel, Vector((move.x, move.y)).length / ratio)  # performer's travel
                if in_place:
                    move.x = move.y = 0.0
                loc_arm = t_world_inv @ (pelvis_rest + move)
            pose_arm[bone.name] = Matrix.LocRotScale(loc_arm, rot_arm, None)

        for bone in order:
            pb = tgt.pose.bones[bone.name]
            parent = bone.parent
            basis = bone.convert_local_to_pose(
                pose_arm[bone.name],
                bone.matrix_local,
                parent_matrix=pose_arm[parent.name] if parent else Matrix.Identity(4),
                parent_matrix_local=parent.matrix_local if parent else Matrix.Identity(4),
                invert=True,
            )
            loc, q, _ = basis.decompose()
            last = prev_q.get(bone.name)
            if last is not None and last.dot(q) < 0:
                q.negate()
            prev_q[bone.name] = q
            pb.location = loc
            pb.rotation_quaternion = q
            pb.scale = (1, 1, 1)
            frame = (f - f0) * frame_step + 1
            pb.keyframe_insert("location", frame=frame)
            pb.keyframe_insert("rotation_quaternion", frame=frame)

    frames = f1 - f0 + 1
    return {
        "source_frames": frames,
        "last_frame": (frames - 1) * frame_step + 1,
        "hip_ratio": ratio,
        "facing_fix_deg": face_fix_deg,
        "max_hip_travel_src_m": max_travel,
    }


def drop_action(obj):
    if obj.animation_data and obj.animation_data.action:
        old = obj.animation_data.action
        obj.animation_data.action = None
        bpy.data.actions.remove(old)


def script_args(usage):
    """Arguments after "--" on the command line, with a clear error when run without them (e.g. from the Text editor)."""
    if "--" not in sys.argv:
        raise SystemExit(f"This script takes its arguments on the command line. Run it from a terminal:\n  {usage}")
    return sys.argv[sys.argv.index("--") + 1:]


def pop_turn(argv):
    """Removes "--turn DEG" from argv and returns (argv, degrees)."""
    if "--turn" not in argv:
        return argv, 0.0
    i = argv.index("--turn")
    if i + 1 >= len(argv):
        raise SystemExit("--turn needs a number of degrees, e.g. --turn 90")
    deg = float(argv[i + 1])
    return argv[:i] + argv[i + 2:], deg


def main():
    argv = script_args("blender -b --factory-startup --python tools/blender/retarget_mocap.py -- "
                       "<mocap.fbx> <rig.fbx> <out.fbx> [clip_name] [--turn DEG]")
    argv, turn_deg = pop_turn(argv)
    mocap_path, rig_path, out_path = argv[0], argv[1], argv[2]
    clip_name = argv[3] if len(argv) > 3 else "MocapAttack_1"

    bpy.ops.wm.read_factory_settings(use_empty=True)
    src, src_objs = import_armature(mocap_path)
    scene = bpy.context.scene
    fps = scene.render.fps  # the FBX importer sets the scene rate from the mocap file
    src_action = src.animation_data.action

    tgt, tgt_objs = import_armature(rig_path)
    for o in tgt_objs:
        if o is not tgt:
            bpy.data.objects.remove(o, do_unlink=True)
    drop_action(tgt)
    scene.render.fps = fps

    stats = retarget(src, tgt, turn_deg=turn_deg)
    tgt.animation_data.action.name = clip_name
    frames = stats["source_frames"]
    scene.frame_start, scene.frame_end = 1, frames

    for o in src_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.actions.remove(src_action)

    bpy.ops.object.select_all(action="DESELECT")
    tgt.select_set(True)
    bpy.context.view_layer.objects.active = tgt
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        object_types={"ARMATURE"},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,
    )
    print(f"RETARGET OK frames={frames} fps={fps} seconds={(frames - 1) / fps:.3f} "
          f"hip_ratio={stats['hip_ratio']:.5f} facing_fix_deg={stats['facing_fix_deg']:.1f} turn_deg={turn_deg:g} "
          f"max_hip_travel_src_m={stats['max_hip_travel_src_m']:.3f} out={out_path}")


if __name__ == "__main__":
    main()
