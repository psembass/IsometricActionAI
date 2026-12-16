"""Export a plain-armature clip .blend (made by retime_clip.py, or edited by hand) as an FBX for Unity.

Run headless on the saved .blend (the .blend itself is not changed):
  blender -b "<clip.blend>" --factory-startup --python tools/blender/export_clip.py -- <out.fbx> [take_name]

For files whose rig is already laid out like the game's clips: one armature named "Armature" at 1/100 scale
(as Blender imports the mesh2motion FBX files). Mocap editing scenes with a Hero_Rig use export_mocap_edit.py.

The range exported is the action's own key range, not the scene's, so a timeline set to 1..30 over keys on
0..29 still exports every key. The take is named take_name (default: the action's name), which the Unity
import settings refer to.
"""
import math
import os
import sys

import bpy

RIG_NAME = "Armature"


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
    take_name = argv[1] if len(argv) > 1 else action.name

    # Only in memory: the .blend is never saved by this script.
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    rig.hide_set(False)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig

    first, last = action.frame_range
    scene.frame_start, scene.frame_end = math.floor(first + 1e-3), math.ceil(last - 1e-3)
    scene.name = take_name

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
    print(f"EXPORT OK take={take_name} frames={scene.frame_start}..{scene.frame_end} ({frames}) fps={fps:g} "
          f"seconds={(frames - 1) / fps:.3f} out={out_path}")


main()
