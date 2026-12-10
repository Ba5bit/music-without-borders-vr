"""Turn the downloaded instrument models into Quest-ready GLBs (one joined mesh per model, decimated, 2K/1K textures,
base at z=0, centred, facing -Y). Usage:
    python3 optimize_models.py -- <raw_models_dir> <out_dir>
<raw_models_dir> is the team's "All 3d models" + "Vietnam Instuments" folders' parent (paths below are relative to it)."""
import sys, os, bpy, bmesh
from mathutils import Vector, Matrix

# key: (relative source path, max triangles, max texture size, extra: dict)
MODELS = {
    "KZ_Dombra":   ("All 3d models/kazakh_dombra.glb", 16000, 2048, {}),
    "KZ_Kobyz":    ("All 3d models/kazakh_qobyz_kobyz.glb", 12000, 1024, {"fit_height": 0.70}),
    "KR_Eunggo":   ("All 3d models/eunggo.glb", 12000, 2048, {"split_drum": True}),
    "KR_Geomungo": ("All 3d models/geomungo.glb", 8000, 1024, {}),
    "KR_Haegeum":  ("All 3d models/haegeum.glb", 9000, 1024, {}),
    "VN_DanBau":   ("Vietnam Instuments/DanBau.fbx", 16000, 1024, {}),
    "VN_DanTranh": ("Vietnam Instuments/DanTranh.fbx", 12000, 1024, {}),
    "VN_DanNguyet": ("Vietnam Instuments/DanNguyet.fbx", 8000, 1024, {}),
    "VN_DanNhi":   ("Vietnam Instuments/DanNhi.fbx", 8000, 1024, {}),
    "VN_DongSonDrum": ("Vietnam Instuments/Dong Son Drum.fbx", 16000, 2048, {}),
}

args = sys.argv[sys.argv.index("--") + 1:]
src_dir, out_dir = args[0], args[1]
only = set(args[2:])
os.makedirs(out_dir, exist_ok=True)


def bbox(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = o.data.name = name
    return o


def decimate(o, max_tris):
    tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if tris <= max_tris:
        return tris
    m = o.modifiers.new("dec", "DECIMATE")
    m.ratio = max_tris / tris
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier="dec")
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


for key, (rel, max_tris, tex, extra) in MODELS.items():
    if only and key not in only:
        continue
    path = os.path.join(src_dir, rel)
    if not os.path.exists(path):
        print("SKIP (missing)", key, path)
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.lower().endswith(".glb"):
        bpy.ops.import_scene.gltf(filepath=path)
    else:
        bpy.ops.import_scene.fbx(filepath=path)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    for o in meshes:  # unparent keeping transforms
        w = o.matrix_world.copy(); o.parent = None; o.matrix_world = w
    for o in [o for o in bpy.data.objects if o.type != "MESH"]:
        bpy.data.objects.remove(o)
    obj = join(meshes, key + "_Model")
    # normalise: base at z=0, centred in XY
    mn, mx = bbox([obj])
    s = 1.0
    if "fit_height" in extra:
        s = extra["fit_height"] / (mx.z - mn.z)
    obj.data.transform(Matrix.Translation(-Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))))
    obj.data.transform(Matrix.Scale(s, 4))
    outs = [obj]
    if extra.get("split_drum"):
        # the eunggo drum hangs between the posts: |x|<0.23, 0.74<z<1.28 -> separate carry-able part
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_mode(type="VERT")
        bpy.ops.mesh.select_all(action="DESELECT")
        bm = bmesh.from_edit_mesh(obj.data)
        bm.verts.ensure_lookup_table()
        for v in bm.verts:
            v.select = False
        # select whole loose islands whose bbox lies in the drum zone
        seen = set()
        for v in bm.verts:
            if v.index in seen:
                continue
            island, stack = [], [v]
            seen.add(v.index)
            while stack:
                a = stack.pop(); island.append(a)
                for e in a.link_edges:
                    b = e.other_vert(a)
                    if b.index not in seen:
                        seen.add(b.index); stack.append(b)
            xs = [a.co.x for a in island]; zs = [a.co.z for a in island]
            if max(abs(min(xs)), abs(max(xs))) < 0.23 and min(zs) > 0.74 and max(zs) < 1.28:
                for a in island:
                    a.select = True
        bm.select_flush(True)
        bmesh.update_edit_mesh(obj.data)
        bpy.ops.mesh.separate(type="SELECTED")
        bpy.ops.object.mode_set(mode="OBJECT")
        drum = [o for o in bpy.data.objects if o.type == "MESH" and o != obj][0]
        drum.name = drum.data.name = key + "_Drum_Model"
        # drum origin at its own centre
        dmn, dmx = bbox([drum])
        c = (dmn + dmx) / 2
        drum.data.transform(Matrix.Translation(-c))
        drum["mwb_offset"] = list(c)
        outs.append(drum)
    for o in outs:
        t = decimate(o, max_tris if o is obj else max_tris // 2)
        print("MODEL", o.name, "tris", t, "size", tuple(round(v, 3) for v in o.dimensions))
    for img in bpy.data.images:
        if img.size[0] > tex or img.size[1] > tex:
            f = tex / max(img.size[0], img.size[1])
            img.scale(int(img.size[0] * f), int(img.size[1] * f))
    for o in outs:
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.ops.export_scene.gltf(filepath=os.path.join(out_dir, o.name.replace("_Model", "") + ".glb"), export_format="GLB",
                                  use_selection=True, export_apply=True, export_image_format="JPEG", export_image_quality=88,
                                  export_extras=True)
print("DONE")
