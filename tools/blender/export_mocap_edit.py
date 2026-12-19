"""Export the edited clip from a mocap editing scene (made by mocap_edit_scene.py) as an FBX for Unity.

Run headless on the saved .blend (the .blend itself is not changed):
  blender -b "<scene.blend>" --factory-startup --python tools/blender/export_mocap_edit.py -- <out.fbx> [clip_name]

What is exported: the Hero_Rig armature and its current action only, over the scene's frame range (set the
range in the timeline to trim the clip), at the scene's frame rate. The rig is written exactly like the game's
other clips (hit-chest.fbx): object named "Armature" at 1/100 scale, no added leaf bones, so the bone paths
start at "root" and the clip plays on the Player's Animator. Bone constraints, such as the left-hand grip
from left_grip.py, are baked into the exported keys first. The FBX take is named clip_name (default: the
action's name), which becomes the clip's name in Unity.
"""
import os
import sys

import bpy

RIG_NAME = "Hero_Rig"


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out_path = os.path.abspath(argv[0])
    scene = bpy.context.scene
    rig = bpy.data.objects.get(RIG_NAME)
    if rig is None or rig.type != "ARMATURE":
        raise RuntimeError(f"No armature named {RIG_NAME} in this file")
    action = rig.animation_data.action if rig.animation_data else None
    if action is None:
        raise RuntimeError(f"{RIG_NAME} has no action to export")
    clip_name = argv[1] if len(argv) > 1 else action.name

    # Only in memory: the .blend is never saved by this script.
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    rig.hide_set(False)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig

    # Constraints (the left-hand grip) are turned into plain keys on every frame of the range.
    baked = any(pb.constraints for pb in rig.pose.bones)
    if baked:
        bpy.ops.object.mode_set(mode="POSE")
        bpy.ops.nla.bake(frame_start=scene.frame_start, frame_end=scene.frame_end, only_selected=False,
                         visual_keying=True, clear_constraints=True, use_current_action=True,
                         bake_types={"POSE"})
        bpy.ops.object.mode_set(mode="OBJECT")

    rig.name = "Armature"
    rig.scale = rig.scale * 0.01
    scene.name = clip_name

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
    frames = scene.frame_end - scene.frame_start + 1
    fps = scene.render.fps / scene.render.fps_base
    print(f"EXPORT OK clip={clip_name} frames={scene.frame_start}..{scene.frame_end} ({frames}) fps={fps:g} "
          f"seconds={(frames - 1) / fps:.3f} constraints_baked={baked} out={out_path}")


main()
