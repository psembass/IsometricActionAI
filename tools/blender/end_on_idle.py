"""Ease the end of a mocap editing scene's clip into the game's Idle pose, so the switch to Idle is smooth.

Run inside Blender on an open editing scene (Scripting tab > Text > Open this file > Run Script, Alt+P), then
save. Ctrl+Z undoes it.

What it does:
- Reads the first frame of the Idle_Sword take in game/Assets/Art/Animations/retargeted_animations.fbx (the
  pose the Player's Locomotion blend tree starts idling from). The FBX is imported for a moment and removed
  again; the scene's frame rate, frame range, current frame, selection and mode are put back.
- Turns that pose into Hero_Rig keys. The two rigs have the same bone names, but the bones in their rest poses
  point different ways, so raw key values cannot be copied. Instead every bone gets the same transform
  relative to its parent as in Idle_Sword, which is what Unity plays on the Player.
- Over the last BLEND_FRAMES frames of the scene's range, blends every bone from its own keys to that pose:
  0% at the first frame of the blend, 100% on the last frame (smoothstep), with a key on every frame in
  between. Keys before the blend are not touched, and the clip keeps its length.
- Blends the left-hand "grip" slider on hand_l to 0 over the same frames, so the Idle arm pose is not pulled
  back onto the hilt.

It marks the action when done and refuses to run on it again, because a second blend would pull the tail
further toward Idle. To redo it, undo (Ctrl+Z), or delete the action's "end_on_idle" custom property after
restoring the tail keys.
"""
import math
import os

import bpy
from mathutils import Matrix, Quaternion, Vector

RIG_NAME = "Hero_Rig"
IDLE_TAKE = "Idle_Sword"
IDLE_FBX_REL = os.path.join("game", "Assets", "Art", "Animations", "retargeted_animations.fbx")
BLEND_FRAMES = 12  # frames at the end of the range eased into Idle; 12 is 0.2 s at 60 fps
GRIP_BONE = "hand_l"
GRIP_PROP = "grip"
MARK = "end_on_idle"


def find_idle_fbx():
    """The FBX, found from this script's folder (tools/blender) or by walking up from the open .blend."""
    starts = []
    here = globals().get("__file__")
    if here and os.path.isabs(here):
        starts.append(os.path.dirname(here))
    for text in bpy.data.texts:
        if text.filepath and os.path.basename(text.filepath) == "end_on_idle.py":
            starts.append(os.path.dirname(bpy.path.abspath(text.filepath)))
    if bpy.data.filepath:
        starts.append(os.path.dirname(bpy.data.filepath))
    for d in starts:
        for _ in range(8):
            path = os.path.join(d, IDLE_FBX_REL)
            if os.path.isfile(path):
                return path
            d = os.path.dirname(d)
    raise RuntimeError(f"Cannot find {IDLE_FBX_REL} from this script or the .blend's folder")


def action_fcurves(action):
    layers = getattr(action, "layers", None)
    if layers:
        for layer in layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    yield from bag.fcurves
    else:
        yield from action.fcurves


def parent_relative(pose_bones):
    """bone name -> its pose matrix relative to its parent's (or to the armature for a root bone)."""
    out = {}
    for pb in pose_bones:
        out[pb.name] = (pb.parent.matrix.inverted() @ pb.matrix) if pb.parent else pb.matrix.copy()
    return out


def read_idle_pose(scene):
    """Imports the Idle FBX, reads the take's first frame as parent-relative matrices, removes the import."""
    path = find_idle_fbx()
    kinds = ("objects", "armatures", "actions", "meshes", "materials", "images", "collections")
    before = {k: set(getattr(bpy.data, k)) for k in kinds}
    bpy.ops.import_scene.fbx(filepath=path)
    new = {k: [d for d in getattr(bpy.data, k) if d not in before[k]] for k in kinds}
    try:
        arms = [o for o in new["objects"] if o.type == "ARMATURE"]
        if len(arms) != 1:
            raise RuntimeError(f"{path}: expected one armature, found {len(arms)}")
        arm = arms[0]
        takes = [a for a in new["actions"] if a.name.split("|")[-1] == IDLE_TAKE]
        if not takes:
            raise RuntimeError(f"{path}: no take named {IDLE_TAKE}")
        take = takes[0]
        arm.animation_data.action = take
        if hasattr(arm.animation_data, "action_slot") and arm.animation_data.action_slot is None and take.slots:
            arm.animation_data.action_slot = take.slots[0]
        scene.frame_set(int(round(take.frame_range[0])))
        bpy.context.view_layer.update()
        return parent_relative(arm.pose.bones)
    finally:
        # Everything the import made: the armature, its data and all its takes.
        for kind in kinds:
            coll = getattr(bpy.data, kind)
            for d in new[kind]:
                coll.remove(d, do_unlink=True)


def idle_basis(rig, idle_local):
    """bone name -> (location, quaternion, scale) basis values on rig that give the Idle pose."""
    targets = {}  # bone name -> target pose matrix, filled parents first
    basis = {}
    for pb in rig.pose.bones:  # pose.bones lists parents before children
        bone = pb.bone
        parent = bone.parent
        parent_target = targets[parent.name] if parent else Matrix.Identity(4)
        if pb.name in idle_local:
            target = parent_target @ idle_local[pb.name]
            mat = bone.convert_local_to_pose(
                target,
                bone.matrix_local,
                parent_matrix=parent_target,
                parent_matrix_local=parent.matrix_local if parent else Matrix.Identity(4),
                invert=True,
            )
            loc, rot, scale = mat.decompose()
            basis[pb.name] = (loc, rot, scale)
        else:  # bones only this rig has (leaf ends): keep their rest pose under the new parent
            mat = Matrix.Identity(4)
            target = bone.convert_local_to_pose(
                mat,
                bone.matrix_local,
                parent_matrix=parent_target,
                parent_matrix_local=parent.matrix_local if parent else Matrix.Identity(4),
            )
        targets[pb.name] = target
    return basis


def smoothstep(t):
    return t * t * (3.0 - 2.0 * t)


def blend_tail(rig, action, basis, first, last):
    """Keys every frame first..last, blending each bone's own keys into basis. Returns frames keyed."""
    curves = {(fc.data_path, fc.array_index): fc for fc in action_fcurves(action)}
    frames = list(range(first, last + 1))

    def own(pb, prop, size, f):
        path = pb.path_from_id(prop)
        cur = getattr(pb, prop)
        return [curves[(path, i)].evaluate(f) if (path, i) in curves else cur[i] for i in range(size)]

    # Read every value first: writing keys changes what the curves evaluate to.
    plan = []
    grip_path = f'pose.bones["{GRIP_BONE}"]["{GRIP_PROP}"]'
    grip_curve = curves.get((grip_path, 0))
    for f in frames:
        w = smoothstep((f - first) / (last - first)) if last > first else 1.0
        poses = {}
        for name, (t_loc, t_rot, t_scale) in basis.items():
            pb = rig.pose.bones[name]
            if pb.rotation_mode != "QUATERNION":
                raise RuntimeError(f"{name} uses {pb.rotation_mode}; this script expects quaternion bones")
            loc = Vector(own(pb, "location", 3, f))
            rot = Quaternion(own(pb, "rotation_quaternion", 4, f)).normalized()
            scale = Vector(own(pb, "scale", 3, f))
            if rot.dot(t_rot) < 0.0:
                t_rot = -t_rot
            poses[name] = (loc.lerp(t_loc, w), rot.slerp(t_rot, w), scale.lerp(t_scale, w))
        grip = None
        if grip_curve is not None:
            grip = grip_curve.evaluate(f) * (1.0 - w)
        plan.append((f, poses, grip))

    for f, poses, grip in plan:
        for name, (loc, rot, scale) in poses.items():
            pb = rig.pose.bones[name]
            pb.location, pb.rotation_quaternion, pb.scale = loc, rot, scale
            for prop in ("location", "rotation_quaternion", "scale"):
                pb.keyframe_insert(prop, frame=f)
        if grip is not None:
            rig.pose.bones[GRIP_BONE][GRIP_PROP] = grip
            rig.pose.bones[GRIP_BONE].keyframe_insert(f'["{GRIP_PROP}"]', frame=f)
    return len(frames), grip_curve is not None


def run_in_open_file():
    scene = bpy.context.scene
    rig = bpy.data.objects.get(RIG_NAME)
    if rig is None or rig.type != "ARMATURE":
        raise RuntimeError(f"No armature named {RIG_NAME} in this file")
    action = rig.animation_data.action if rig.animation_data else None
    if action is None:
        raise RuntimeError(f"{RIG_NAME} has no action")
    if MARK in action:
        raise RuntimeError(f"{action.name} already ends on Idle (property '{MARK}'); undo (Ctrl+Z) to redo it")
    if GRIP_BONE not in rig.pose.bones:
        raise RuntimeError(f"{RIG_NAME} has no bone named {GRIP_BONE}: was it renamed? Rename it back to "
                           f"{GRIP_BONE} first, or Unity will not animate it")

    # Everything the FBX import or frame changes can disturb, to put back afterwards.
    state = dict(fps=scene.render.fps, fps_base=scene.render.fps_base, start=scene.frame_start,
                 end=scene.frame_end, frame=scene.frame_current)
    view_layer = bpy.context.view_layer
    active = view_layer.objects.active.name if view_layer.objects.active else None
    selected = {o.name for o in view_layer.objects if o.select_get()}
    mode = bpy.context.mode
    if mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    try:
        idle_local = read_idle_pose(scene)
    finally:
        scene.render.fps, scene.render.fps_base = state["fps"], state["fps_base"]
        scene.frame_start, scene.frame_end = state["start"], state["end"]
        view_layer = bpy.context.view_layer
        for o in view_layer.objects:
            if o is not None:
                o.select_set(o.name in selected)
        view_layer.objects.active = bpy.data.objects.get(active) if active else None
        scene.frame_set(state["frame"])

    missing = sorted(set(idle_local) - set(rig.pose.bones.keys()))
    basis = idle_basis(rig, idle_local)
    last = scene.frame_end
    first = max(scene.frame_start, last - BLEND_FRAMES)
    count, grip = blend_tail(rig, action, basis, first, last)
    action[MARK] = f"frames {first}-{last}"
    scene.frame_set(state["frame"])
    if mode == "POSE" and active is not None:
        bpy.ops.object.mode_set(mode="POSE")

    print(f"END ON IDLE OK: {action.name} eases into {IDLE_TAKE} over frames {first}-{last} ({count} keyed), "
          f"{len(basis)} bones, grip {'blended to 0' if grip else 'not keyed in this clip'}"
          + (f"; Idle bones missing on {RIG_NAME}: {missing}" if missing else ""))
    return first, last


if __name__ == "__main__":
    run_in_open_file()
