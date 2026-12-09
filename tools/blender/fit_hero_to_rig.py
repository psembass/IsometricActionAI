"""Fit a generated, unrigged character mesh onto the project's existing player rig.

Run headless (no Blender add-on needed):
  blender -b --factory-startup --python tools/blender/fit_hero_to_rig.py -- <new.glb> <rig.fbx> <out.fbx> <out_albedo.png> [target_faces] [normal_smooth_iterations]

Steps: scale the new mesh to the rig's height; decimate to the face budget; pose the rig's
upper arms (rotation + length) so its fingertips meet the new mesh's; copy skin weights from
the posed old body (nearest face, max 4 influences); then invert linear-blend skinning per
vertex so the new mesh sits in the rig's own rest pose. Last, the shading normals are copied from a
smoothed copy of the body (the silhouette and hard forms stay; only the light/shadow bands and the
ink-line normals stop following every lump of the generated surface). The rig is not changed, so every
Generic clip keeps working. Unity side: Game > Art > Build Hero Mesh (HeroMeshBuilder.cs).
Requires both meshes in the same T-pose family.
"""
import bpy, sys, math, time
from mathutils import Vector, Matrix
args = sys.argv[sys.argv.index("--") + 1:]
NEW_GLB, RIG_FBX, OUT_FBX, OUT_TEX = args[:4]
TARGET_FACES = int(args[4]) if len(args) > 4 else 48000
NORMAL_SMOOTH_ITERATIONS = int(args[5]) if len(args) > 5 else 12
t0 = time.time()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=RIG_FBX)
arm = [o for o in bpy.context.scene.objects if o.type=='ARMATURE'][0]
old = [o for o in bpy.context.scene.objects if o.type=='MESH' and o.vertex_groups][0]
if arm.animation_data: arm.animation_data.action = None
for pb in arm.pose.bones: pb.matrix_basis = Matrix.Identity(4)
bpy.context.view_layer.update()
bpy.ops.import_scene.gltf(filepath=NEW_GLB)
new = [o for o in bpy.context.selected_objects if o.type=='MESH'][0]
new.name = "Hero_Body"

def world_bounds(o):
    dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); m = e.to_mesh()
    mw = o.matrix_world; xs = [mw @ v.co for v in m.vertices]; e.to_mesh_clear(); return xs
oldv = world_bounds(old)
oz = (min(v.z for v in oldv), max(v.z for v in oldv))
# Fit the new mesh: uniform scale to the old height, feet on the same floor, centred in X/Y.
new.data.transform(Matrix.Identity(4)); 
nv = [new.matrix_world @ v.co for v in new.data.vertices]
nz = (min(v.z for v in nv), max(v.z for v in nv))
s = (oz[1]-oz[0])/(nz[1]-nz[0])
ncx = (min(v.x for v in nv)+max(v.x for v in nv))/2; ncy = (min(v.y for v in nv)+max(v.y for v in nv))/2
ocx = (min(v.x for v in oldv)+max(v.x for v in oldv))/2; ocy = (min(v.y for v in oldv)+max(v.y for v in oldv))/2
new.matrix_world = Matrix.Translation((ocx, ocy, oz[0])) @ Matrix.Scale(s, 4) @ Matrix.Translation((-ncx, -ncy, -nz[0])) @ new.matrix_world
bpy.context.view_layer.update()
print("scale", round(s,4))

# Generated meshes come split at every UV seam. Weld them (UVs live on the loops, so they are kept),
# or decimation cannot simplify across seams and the seams show as breaks in the shading.
bpy.context.view_layer.objects.active = new
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=1e-5)
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode='OBJECT')
print("verts after weld", len(new.data.vertices), "faces", len(new.data.polygons))

# Decimate first (1M faces is too slow to process and far over a WebGL budget).
bpy.context.view_layer.objects.active = new
dec = new.modifiers.new("dec", 'DECIMATE'); dec.ratio = TARGET_FACES/len(new.data.polygons)
bpy.ops.object.modifier_apply(modifier="dec")
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
print("faces after decimate", len(new.data.polygons), "verts", len(new.data.vertices), round(time.time()-t0,1))

# Landmarks: fingertips (extreme X) of both meshes; pose the old arms onto the new ones.
nv = [v.co.copy() for v in new.data.vertices]
def tip(vs, side): return max(vs, key=lambda v: side*v.x)
aw = arm.matrix_world; awi = aw.inverted()
for side, suffix in ((1,'l'),(-1,'r')):
    oldv = world_bounds(old)
    ot, nt = tip(oldv, side), tip(nv, side)
    if side*ot.x < 0: suffix = 'r' if suffix=='l' else 'l'
    pb = arm.pose.bones['upperarm_'+suffix]
    head = aw @ pb.head
    a, b = (ot-head), (nt-head)
    rot = a.rotation_difference(b)
    P = aw @ pb.matrix
    Pn = Matrix.Translation(head) @ rot.to_matrix().to_4x4() @ Matrix.Translation(-head) @ P
    pb.matrix = awi @ Pn
    bpy.context.view_layer.update()
    pb.scale = (pb.scale.x, pb.scale.y * (b.length/a.length), pb.scale.z)
    bpy.context.view_layer.update()
    print("arm", suffix, "angle", round(math.degrees(a.angle(b)),2), "len ratio", round(b.length/a.length,3))

# Static posed copy of the old body (keeps vertex groups) as the weight source.
src = old.copy(); src.data = old.data.copy(); bpy.context.scene.collection.objects.link(src)
bpy.context.view_layer.objects.active = src
for m in src.modifiers:
    if m.type=='ARMATURE': bpy.ops.object.modifier_apply(modifier=m.name)
src.parent = None; src.matrix_world = old.matrix_world.copy()


# Transfer weights.
bpy.context.view_layer.objects.active = new
dt = new.modifiers.new("dt", 'DATA_TRANSFER'); dt.object = src
dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}; dt.vert_mapping = 'POLYINTERP_NEAREST'
dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
bpy.ops.object.datalayout_transfer(modifier="dt")
bpy.ops.object.modifier_apply(modifier="dt")
bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)

# Inverse skinning: move each vertex from the posed space back to the rig's rest pose.
deform = {pb.name: pb.matrix @ pb.bone.matrix_local.inverted() for pb in arm.pose.bones}
names = {g.index: g.name for g in new.vertex_groups}
nw = new.matrix_world; to_arm = awi @ nw
unweighted = 0
for v in new.data.vertices:
    M = Matrix(((0,0,0,0),(0,0,0,0),(0,0,0,0),(0,0,0,0))); tot = 0
    for g in v.groups:
        n = names[g.group]
        if n in deform and g.weight > 0: M = M + deform[n] * g.weight; tot += g.weight
    p = to_arm @ v.co
    if tot < 1e-4: unweighted += 1; v.co = p; continue
    v.co = (M * (1.0/tot)).inverted() @ p
print("unweighted verts", unweighted)
new.matrix_world = aw.copy()
# Bind to the armature like the old body.
new.parent = arm; new.matrix_parent_inverse = Matrix.Identity(4); new.matrix_basis = Matrix.Identity(4)
mod = new.modifiers.new("Armature", 'ARMATURE'); mod.object = arm
for pb in arm.pose.bones: pb.matrix_basis = Matrix.Identity(4)
bpy.data.objects.remove(src)
bpy.context.view_layer.update()

# Toon shading normals: transfer from a smoothed duplicate onto the real (unsmoothed) shape.
if NORMAL_SMOOTH_ITERATIONS > 0:
    bpy.ops.object.select_all(action='DESELECT')
    smooth = new.copy(); smooth.data = new.data.copy(); smooth.name = "Hero_NormalSource"
    bpy.context.scene.collection.objects.link(smooth)
    for m in list(smooth.modifiers): smooth.modifiers.remove(m)
    sm = smooth.modifiers.new("smooth", 'SMOOTH'); sm.factor = 0.8; sm.iterations = NORMAL_SMOOTH_ITERATIONS
    bpy.context.view_layer.objects.active = smooth
    bpy.ops.object.modifier_apply(modifier="smooth")
    bpy.ops.object.shade_smooth()
    bpy.context.view_layer.objects.active = new
    bpy.ops.object.shade_smooth()
    dt = new.modifiers.new("normals", 'DATA_TRANSFER'); dt.object = smooth
    dt.use_loop_data = True; dt.data_types_loops = {'CUSTOM_NORMAL'}; dt.loop_mapping = 'POLYINTERP_NEAREST'
    bpy.ops.object.modifier_move_to_index(modifier="normals", index=0)
    bpy.ops.object.modifier_apply(modifier="normals")
    bpy.data.objects.remove(smooth)
    print("normals transferred from smoothed copy,", NORMAL_SMOOTH_ITERATIONS, "iterations")

# Albedo at a WebGL-friendly size.
img = None
for m in new.data.materials:
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    if bsdf.inputs["Base Color"].links: img = bsdf.inputs["Base Color"].links[0].from_node.image
if img:
    img = img.copy(); img.scale(2048, 2048); img.filepath_raw = OUT_TEX; img.file_format = 'PNG'; img.save()

bpy.ops.object.select_all(action='DESELECT')
for o in (arm, new): o.hide_set(False); o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
    bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', path_mode='STRIP', embed_textures=False)
print("done", round(time.time() - t0, 1), "s")
