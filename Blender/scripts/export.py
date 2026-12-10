"""Export Unity-ready FBX per room (+ hall/foyer/corridors) and one GLB of the whole museum."""
import sys, os, bpy

a = sys.argv[sys.argv.index("--") + 1:]
blend, outdir = a[0], a[1]
os.makedirs(outdir, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=blend)

# make sure everything (incl. roof collections) is included and convert curves/text to meshes
for lc in bpy.context.view_layer.layer_collection.children:
    lc.exclude = lc.name == "OverviewLights"
    for c in lc.children:
        c.exclude = False
bpy.ops.object.select_all(action="DESELECT")
# 3D text is NOT exported: panel/title text is rebuilt in Unity as TextMeshPro (cheaper on Quest, editable).
for o in [o for o in bpy.data.objects if o.type == "FONT"]:
    bpy.data.objects.remove(o)
bpy.context.view_layer.update()
vl_names = {o.name for o in bpy.context.view_layer.objects}
conv = [o for o in bpy.data.objects if o.type == "CURVE" and o.name in vl_names]
for o in conv:
    o.select_set(True)
bpy.context.view_layer.objects.active = conv[0]
bpy.ops.object.convert(target="MESH")
bpy.ops.object.select_all(action="DESELECT")

# ---- Unity helpers: lights become marker empties (LIGHT_<name> + LIGHTAIM_<name>) and a lights.json with their
# settings, so the Unity setup script can rebuild them as Unity lights in exactly the right place.
import json, math
from mathutils import Vector
lights = []
for o in [o for o in bpy.data.objects if o.type == "LIGHT" and o.name in vl_names and not o.name.startswith("Overview")]:
    mw = o.matrix_world.copy()
    par = o.parent
    e = bpy.data.objects.new("LIGHT_" + o.name, None)
    bpy.context.scene.collection.objects.link(e)
    aim = bpy.data.objects.new("LIGHTAIM_" + o.name, None)
    bpy.context.scene.collection.objects.link(aim)
    pos = mw.to_translation()
    d = (mw.to_3x3() @ Vector((0, 0, -1))).normalized()
    e.matrix_world = mw
    aim.location = pos + d * 2.0
    for x in (e, aim):
        if par is not None:
            w = x.matrix_world.copy()
            x.parent = par
            x.matrix_world = w
    L = o.data
    lights.append(dict(name=o.name, type=L.type, color=list(L.color), energy=L.energy,
                       spot_angle=math.degrees(getattr(L, "spot_size", 0.0)), spot_blend=getattr(L, "spot_blend", 0.0),
                       realtime=o.name.startswith("Pad_")))
    bpy.data.objects.remove(o)
with open(os.path.join(outdir, "lights.json"), "w") as f:
    json.dump(dict(lights=lights), f, indent=1)
# player spawn in the foyer, facing north into the hall
fy = bpy.data.objects["Foyer"]
for nm, loc in (("Spawn_Player", (0, -1.0, 0)), ("Spawn_Player_Aim", (0, 3.0, 0))):
    e = bpy.data.objects.new(nm, None)
    bpy.context.scene.collection.objects.link(e)
    e.parent = fy
    e.location = loc
bpy.context.view_layer.update()

groups = {
    "Room_Kazakhstan": ["Room_Kazakhstan"],
    "Room_Korea": ["Room_Korea"],
    "Room_Vietnam": ["Room_Vietnam"],
    "Hall_Stage_Foyer": ["Hall", "Foyer", "Corridor_N", "Corridor_S", "Corridor_W", "Corridor_E"],
}
for fname, roots in groups.items():
    bpy.ops.object.select_all(action="DESELECT")
    for r in roots:
        ro = bpy.data.objects[r]
        ro.select_set(True)
        for ch in ro.children_recursive:
            if ch.type in ("MESH", "EMPTY") and ch.name in bpy.context.view_layer.objects:
                ch.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(outdir, fname + ".fbx"), use_selection=True,
                             object_types={"MESH", "EMPTY"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, use_mesh_modifiers=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="COPY", embed_textures=True)
    print("FBX", fname)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.gltf(filepath=os.path.join(outdir, "VR_Museum_full.glb"), export_format="GLB", use_selection=False,
                          export_apply=True, export_lights=False, export_cameras=False)
print("GLB done")
