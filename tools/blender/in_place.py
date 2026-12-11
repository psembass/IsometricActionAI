"""Make the clip of a mocap editing scene play in place: remove the pelvis's horizontal travel.

The game has no root motion: attacks play in place and the forward movement comes from the move's lunge in
code. Any horizontal travel left in a clip moves the body away from the Player and snaps back at the end.

Run inside Blender on an open editing scene (Scripting tab > Text > Open this file > Run Script, Alt+P), then
save. For every pelvis location key it moves the pelvis back over its position on the scene's first frame,
on the ground plane only. Its height, every rotation, and every other bone's keys (left-hand fixes, the grip
slider) are not touched. Running it again changes nothing. The legs keep their stepping motion, so planted
feet slide where the performer stepped; fix those feet by hand.
"""
import bpy
from mathutils import Matrix, Vector

RIG_NAME = "Hero_Rig"
BONE = "pelvis"


def action_fcurves(action):
    layers = getattr(action, "layers", None)
    if layers:
        for layer in layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    yield from bag.fcurves
    else:
        yield from action.fcurves


def make_in_place(rig, scene):
    """Returns (number of keyed frames changed, largest horizontal travel removed in m)."""
    action = rig.animation_data.action if rig.animation_data else None
    if action is None:
        raise RuntimeError(f"{RIG_NAME} has no action")
    path = f'pose.bones["{BONE}"].location'
    curves = {fc.array_index: fc for fc in action_fcurves(action) if fc.data_path == path}
    if len(curves) != 3:
        raise RuntimeError(f"{BONE} has no location keys on all three axes")
    frames = sorted({int(round(kp.co.x)) for fc in curves.values() for kp in fc.keyframe_points})

    pb = rig.pose.bones[BONE]
    bone = pb.bone
    parent = bone.parent
    w = rig.matrix_world
    w_inv = w.inverted()
    current = scene.frame_current

    scene.frame_set(scene.frame_start)
    anchor = w @ pb.head

    targets = {}
    largest = 0.0
    for f in frames:
        scene.frame_set(f)
        head = w @ pb.head
        shift = Vector((anchor.x - head.x, anchor.y - head.y, 0.0))
        largest = max(largest, shift.length)
        pose = pb.matrix.copy()
        moved = Matrix.Translation(w_inv.to_3x3() @ shift) @ pose
        basis = bone.convert_local_to_pose(
            moved,
            bone.matrix_local,
            parent_matrix=rig.pose.bones[parent.name].matrix if parent else Matrix.Identity(4),
            parent_matrix_local=parent.matrix_local if parent else Matrix.Identity(4),
            invert=True,
        )
        targets[f] = basis.to_translation()

    for i, fc in curves.items():
        for kp in fc.keyframe_points:
            f = int(round(kp.co.x))
            delta = targets[f][i] - kp.co.y
            kp.co.y += delta
            kp.handle_left.y += delta
            kp.handle_right.y += delta
        fc.update()

    scene.frame_set(current)
    return len(frames), largest


def run_in_open_file():
    rig = bpy.data.objects.get(RIG_NAME)
    if rig is None or rig.type != "ARMATURE":
        raise RuntimeError(f"No armature named {RIG_NAME} in this file")
    scene = bpy.context.scene
    count, largest = make_in_place(rig, scene)
    print(f"IN PLACE OK: {count} pelvis keys moved back over frame {scene.frame_start}, "
          f"largest travel removed {largest:.2f} m")
    return count, largest


if __name__ == "__main__":
    run_in_open_file()
