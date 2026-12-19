"""Build a Blender scene for hand-editing a mocap clip on the player character, sword in hand.

Run headless (no Blender add-on needed):
  blender -b --factory-startup --python tools/blender/mocap_edit_scene.py -- <mocap.fbx> <out.blend> [clip_name] [fps] [--keep-travel] [--turn DEG]

The clip is made in place (the pelvis keeps its up/down movement but not its horizontal travel), because the game
has no root motion; pass --keep-travel to keep the performer's travel.
The facing is fixed automatically from the first frame's hips. If the clip still faces the wrong way, rebuild it
with --turn DEG: positive turns the character to its left, negative to its right (e.g. --turn 90 when it faces
its right). The root bone stays straight. It is a command-line script: run it from a terminal, not from the Text editor.

The scene holds:
- Hero_Rig: the hero armature (the game's Mesh2Motion rig at 1:1 scale) with the hero body skinned to it. The
  mocap is retargeted onto it as one action named clip_name; this is the action to edit.
- The sword, parented to hand_r through a weapon_slot_r empty with the same grip as in the game (the model
  FBX's slot plus the extra 30 degree tilt set on the Player in Unity), so it follows the hand.
- LeftGrip and the left-hand grip constraints (see left_grip.py), with the grip slider on hand_l at 0. The
  grip is placed from tools/blender/left_grip.json when it exists.
- "Mocap source (reference)": the raw mocap skeleton and its take, hidden, 1.5 m to the side, retimed to
  the same frame rate, for comparing with the original motion.

fps defaults to 60, the game's frame rate for move data: each 30 fps mocap frame becomes two frames, so frame
numbers in the timeline are game frames. Export the edited clip with tools/blender/export_mocap_edit.py.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

sys.dont_write_bytecode = True  # no __pycache__ in tools/blender
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import left_grip  # noqa: E402
import retarget_mocap as rm  # noqa: E402

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ART = os.path.join(REPO, "game", "Assets", "Art")
HERO_FBX = os.path.join(ART, "Models", "Characters", "Hero", "Hero_Rigged.fbx")
HERO_ALBEDO = os.path.join(ART, "Textures", "Character", "Hero", "hero_albedo.png")
SWORD_FBX = os.path.join(ART, "Models", "Characters", "Character_retargeted_textured_sword.fbx")

RIG_NAME = "Hero_Rig"
SWORD_NAME = "Sword_opt"
SLOT_NAME = "weapon_slot_r"

# weapon_slot_r relative to the hand_r bone, as on the Player in Unity: Unity local rotation
# (0.6124, -0.6124, -0.3536, 0.3536) xyzw, converted to the FBX/Blender bone frame by flipping y and z.
# The model FBX's own slot rotation is (0.5, 0.5, 0.5, 0.5) wxyz; the difference is the 30 degree tilt.
SLOT_ROT = Quaternion((math.sqrt(2) / 4, math.sqrt(6) / 4, math.sqrt(6) / 4, math.sqrt(2) / 4))
SLOT_ROT_FBX = Quaternion((0.5, 0.5, 0.5, 0.5))


def imported(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


def action_fcurves(action):
    """F-curves of an action, for both slotted (layers) and legacy actions."""
    layers = getattr(action, "layers", None)
    if layers:
        for layer in layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    yield from bag.fcurves
    else:
        yield from action.fcurves


def scale_action_time(action, step):
    """Moves every key from frame f to (f - 1) * step + 1."""
    for fc in action_fcurves(action):
        for kp in fc.keyframe_points:
            for attr in ("co", "handle_left", "handle_right"):
                v = getattr(kp, attr)
                v.x = (v.x - 1) * step + 1
        fc.update()


def hero_material():
    mat = bpy.data.materials.new("Hero")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(HERO_ALBEDO)
    mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.8
    return mat


def main():
    argv = rm.script_args("blender -b --factory-startup --python tools/blender/mocap_edit_scene.py -- "
                          "<mocap.fbx> <out.blend> [clip_name] [fps] [--keep-travel] [--turn DEG]")
    argv, turn_deg = rm.pop_turn(argv)
    keep_travel = "--keep-travel" in argv
    argv = [a for a in argv if a != "--keep-travel"]
    mocap_path, out_blend = argv[0], argv[1]
    clip_name = argv[2] if len(argv) > 2 else os.path.splitext(os.path.basename(mocap_path))[0].replace(" ", "_")
    fps = int(argv[3]) if len(argv) > 3 else 60

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene

    # Hero body and rig.
    hero_objs = imported(HERO_FBX)
    rig = next(o for o in hero_objs if o.type == "ARMATURE")
    rig.name = RIG_NAME
    rm.drop_action(rig)
    mat = hero_material()
    for o in hero_objs:
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(mat)
        elif o is not rig:
            bpy.data.objects.remove(o, do_unlink=True)

    # Sword: keep only its mesh, then hang it on hand_r with the in-game grip.
    sword_objs = imported(SWORD_FBX)
    sword = next(o for o in sword_objs if o.name.startswith(SWORD_NAME))
    src_slot = sword.parent
    sword_local = sword.matrix_local.copy()
    slot_scale = src_slot.matrix_world.to_scale()  # read before the rest of that FBX is removed
    for o in sword_objs:
        if o is not sword:
            bpy.data.objects.remove(o, do_unlink=True)
    sword.name = SWORD_NAME

    rig.data.pose_position = "REST"
    bpy.context.view_layer.update()
    slot = bpy.data.objects.new(SLOT_NAME, None)
    slot.empty_display_type = "ARROWS"
    slot.empty_display_size = 0.1
    scene.collection.objects.link(slot)
    slot.parent = rig
    slot.parent_type = "BONE"
    slot.parent_bone = "hand_r"
    hand = rig.matrix_world @ rig.data.bones["hand_r"].matrix_local
    slot_local = Matrix.LocRotScale(Vector((-0.0385, 0.099, 0.0)), SLOT_ROT, Vector((1.1, 1.1, 1.1)))
    bpy.context.view_layer.update()
    slot.matrix_world = hand @ slot_local
    sword.parent = slot
    sword.matrix_parent_inverse = Matrix.Identity(4)
    sword.matrix_basis = sword_local
    sword.hide_select = True
    rig.data.pose_position = "POSE"

    # Left-hand grip on the sword, off (grip 0) until keyed; placed from the saved grip when there is one.
    grip = left_grip.setup(rig)
    grip_saved = left_grip.apply_saved(grip, os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                                          left_grip.JSON_NAME))

    # Mocap onto the rig, frame numbers at the chosen rate.
    src, src_objs = rm.import_armature(mocap_path)
    src_fps = scene.render.fps  # the FBX importer set it from the mocap file
    step = fps / src_fps
    if abs(step - round(step)) > 1e-6:
        raise RuntimeError(f"fps {fps} must be a whole multiple of the mocap's {src_fps} fps")
    step = int(round(step))
    stats = rm.retarget(src, rig, frame_step=step, in_place=not keep_travel, turn_deg=turn_deg)
    rig.animation_data.action.name = clip_name
    scene.render.fps = fps
    scene.frame_start, scene.frame_end = 1, stats["last_frame"]
    scene.frame_set(1)

    # Raw mocap as a hidden reference.
    ref = bpy.data.collections.new("Mocap source (reference)")
    scene.collection.children.link(ref)
    for o in src_objs:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        ref.objects.link(o)
    src.location.x += 1.5
    scale_action_time(src.animation_data.action, step)
    src.animation_data.action.name = f"{clip_name}_mocap_source"
    bpy.context.view_layer.layer_collection.children[ref.name].hide_viewport = True

    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    scene.name = clip_name
    bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
    os.makedirs(os.path.dirname(os.path.abspath(out_blend)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(out_blend), compress=True)

    tilt = math.degrees(SLOT_ROT_FBX.rotation_difference(SLOT_ROT).angle)
    print(f"EDIT SCENE OK clip={clip_name} fps={fps} (source {src_fps}, step {step}) frames=1..{stats['last_frame']} "
          f"facing_fix_deg={stats['facing_fix_deg']:.1f} turn_deg={turn_deg:g} max_hip_travel_src_m={stats['max_hip_travel_src_m']:.3f} "
          f"slot_tilt_deg={tilt:.1f} slot_scale={tuple(round(x, 3) for x in slot_scale)} "
          f"left_grip={'saved grip' if grip_saved else 'not captured yet'} in_place={not keep_travel} out={out_blend}")


main()
