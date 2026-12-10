"""Swap the block-out instruments for the team's downloaded models (Blender/models/*.glb, made by optimize_models.py).
Block-out parts that scripts need (strings, drum heads, the bronze drum star) stay as invisible proxies:
material MWB_Proxy, hidden in renders; Unity disables their renderers but keeps their trigger colliders."""
import os, math, bpy
from mathutils import Vector, Matrix
from lib import mat, empty

DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "models")

# root -> (model file, proxies to keep, model rotation about Z, children that are separate exhibits and must be left alone)
SWAPS = {
    "KZ_Dombra":      ("KZ_Dombra", ("KZ_Dombra_String0", "KZ_Dombra_String1"), 0.0, ()),
    "KZ_Kobyz":       ("KZ_Kobyz", ("KZ_Kobyz_Hair0", "KZ_Kobyz_Hair1"), 0.0, ()),
    "KR_Eunggo":      ("KR_Eunggo", (), 0.0, ("KR_Eunggo_Drum", "KR_Eunggo_Mallet")),
    "KR_Eunggo_Drum": ("KR_Eunggo_Drum", ("KR_Eunggo_Drum_HeadL", "KR_Eunggo_Drum_HeadR"), 0.0, ()),
    "KR_Geomungo":    ("KR_Geomungo", ("KR_Geomungo_Strings",), 0.0, ()),
    "KR_Haegeum":     ("KR_Haegeum", ("KR_Haegeum_String0", "KR_Haegeum_String1"), 0.0, ()),
    "VN_DanBau":      ("VN_DanBau", ("VN_DanBau_String",), 0.0, ()),
    "VN_DanTranh":    ("VN_DanTranh", ("VN_DanTranh_Strings",), 0.0, ()),
    "VN_DanNguyet":   ("VN_DanNguyet", (), 0.0, ()),
    "VN_DanNhi":      ("VN_DanNhi", (), 0.0, ()),
    "VN_DongSonDrum": ("VN_DongSonDrum", ("VN_DongSonDrum_Star",), 0.0, ()),
    # finale-state copies on the stage
    "Stage_Dombra":   ("KZ_Dombra", (), 0.0, ()),
    "Stage_Eunggo":   ("KR_Eunggo_Drum", (), 0.0, ()),
    "Stage_DanBau":   ("VN_DanBau", (), 0.0, ()),
}

_cache = {}


def _load(key):
    """Import a GLB once; later uses get a linked copy (same mesh data)."""
    if key in _cache:
        src = _cache[key]
        o = src.copy()
        bpy.context.scene.collection.objects.link(o)
        return o
    path = os.path.join(DIR, key + ".glb")
    if not os.path.exists(path):
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]
    for o in new:
        if o.type != "MESH":
            bpy.data.objects.remove(o)
    o = meshes[0]
    o.parent = None
    o.matrix_world = Matrix.Identity(4)
    o.name = key + "_Model"
    # unique texture names (they become files in Unity: KR_Haegeum_tex0.jpg ...)
    k = 0
    for slot in o.material_slots:
        if slot.material and slot.material.node_tree:
            slot.material.name = key + "_" + slot.material.name
            for n in slot.material.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image and not n.image.name.startswith(key):
                    n.image.name = f"{key}_tex{k}"
                    k += 1
    _cache[key] = o
    return o


def install_all():
    proxy = mat("MWB_Proxy", (1, 0, 1), 0.5)
    rooms = bpy.data.collections.get("Rooms")
    for root_name, (key, keep, rz, skip) in SWAPS.items():
        root = bpy.data.objects.get(root_name)
        if root is None:
            continue
        model = _load(key)
        if model is None:
            print("no model for", root_name)
            continue
        skip_objs = set()
        for s in skip:
            so = bpy.data.objects.get(s)
            if so:
                skip_objs.add(so); skip_objs.update(so.children_recursive)
        for ch in list(root.children_recursive):
            if ch in skip_objs or ch.type != "MESH" and ch.type != "CURVE":
                continue
            if ch.name in keep:
                ch.data.materials.clear()
                ch.data.materials.append(proxy)
                ch.hide_render = True
            else:
                bpy.data.objects.remove(ch)
        if root_name in ("KR_Eunggo_Drum", "Stage_Eunggo"):
            # real drum: heads face +-Y. Put the head proxies there and align the root with the real drum centre.
            for side, y in (("L", -0.33), ("R", 0.33)):
                hp = bpy.data.objects.get(f"{root_name}_Head{side}")
                if hp:
                    hp.location = (0, y, 0)
                    hp.rotation_euler = (math.pi / 2, 0, 0)
            if root_name == "KR_Eunggo_Drum":
                frame = _cache.get("KR_Eunggo")
                off = model.get("mwb_offset") or (_cache["KR_Eunggo_Drum"].get("mwb_offset") if "KR_Eunggo_Drum" in _cache else None)
                if off:
                    root.location = Vector(off)
        for c in list(model.users_collection):
            c.objects.unlink(model)
        (rooms or bpy.context.scene.collection).objects.link(model)
        model.name = root_name + "_Model"
        model.parent = root
        model.matrix_parent_inverse = Matrix.Identity(4)
        model.location = (0, 0, 0)
        model.rotation_euler = (0, 0, rz)
        model.scale = (1, 1, 1)
        print("SWAPPED", root_name, "->", key)
