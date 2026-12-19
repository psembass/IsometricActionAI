"""Retime a whole FBX clip to a fixed number of frames and save it as a .blend for editing and export.

Run headless (the source FBX is only read):
  blender -b --factory-startup --python tools/blender/retime_clip.py -- <source.fbx> <out.blend> \
      [--frames 30] [--fps 60] [--marker name=frame ...]

The source action is squeezed evenly, start to end, into keys on frames 0 .. frames-1: key n samples the
source at start + n * (end - start) / (frames - 1). Keys are linear, one per frame, which is how
art-source/Attack_Air_A.blend was retimed by hand. The armature object, its scale and the action name
(the FBX take name, without Blender's "Armature|" prefix) are kept, so export_clip.py writes an FBX with the
same layout and take name as the source. The scene runs at --fps over frames 0 .. frames-1; --marker adds
timeline markers (for example active=15) for the move's phase markers.
"""
import os
import sys

import bpy


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:]
    src, out = os.path.abspath(argv[0]), os.path.abspath(argv[1])
    frames, fps, markers = 30, 60, []
    i = 2
    while i < len(argv):
        if argv[i] == "--frames":
            frames = int(argv[i + 1])
        elif argv[i] == "--fps":
            fps = int(argv[i + 1])
        elif argv[i] == "--marker":
            name, frame = argv[i + 1].split("=")
            markers.append((name, int(frame)))
        else:
            raise RuntimeError(f"Unknown argument {argv[i]}")
        i += 2
    if frames < 2:
        raise RuntimeError("--frames must be at least 2")
    return src, out, frames, fps, markers


def channelbag_of(action, slot):
    return action.layers[0].strips[0].channelbag(slot)


def main():
    src, out, frames, fps, markers = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)

    rigs = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    if len(rigs) != 1:
        raise RuntimeError(f"Expected one armature in {src}, found {len(rigs)}")
    rig = rigs[0]
    source = rig.animation_data.action
    source_bag = channelbag_of(source, rig.animation_data.action_slot)
    start, end = source.frame_range

    clip_name = source.name.split("|")[-1]
    retimed = bpy.data.actions.new(clip_name + "_retimed")
    slot = retimed.slots.new(id_type="OBJECT", name=rig.name)
    strip = retimed.layers.new("Layer").strips.new(type="KEYFRAME")
    bag = strip.channelbag(slot, ensure=True)
    for curve in source_bag.fcurves:
        group = curve.group.name if curve.group else ""
        new_curve = bag.fcurves.new(curve.data_path, index=curve.array_index, group_name=group)
        new_curve.keyframe_points.add(frames)
        for n, key in enumerate(new_curve.keyframe_points):
            key.co = (n, curve.evaluate(start + n * (end - start) / (frames - 1)))
            key.interpolation = "LINEAR"
        new_curve.update()

    rig.animation_data.action = retimed
    rig.animation_data.action_slot = slot
    bpy.data.actions.remove(source)
    retimed.name = clip_name

    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = fps, 1.0
    scene.frame_start, scene.frame_end = 0, frames - 1
    scene.frame_set(0)
    for name, frame in markers:
        scene.timeline_markers.new(name, frame=frame)

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"RETIME OK clip={clip_name} source={start:g}..{end:g} -> 0..{frames - 1} at {fps} fps "
          f"curves={len(bag.fcurves)} markers={markers} out={out}")


main()
