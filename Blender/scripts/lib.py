"""Shared helpers: collections, materials, primitive meshes, lathe, tubes, text."""
import os
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Euler

FONT_PATH = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
FONT_BOLD = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
_fonts = {}
_state = {"col": None}
MATS = {}


def font(bold=False):
    p = FONT_BOLD if bold else FONT_PATH
    if p not in _fonts:
        _fonts[p] = bpy.data.fonts.load(p)
    return _fonts[p]


# ---------------- collections ----------------
def use_col(name, parent=None):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        (parent or bpy.context.scene.collection).children.link(col)
    _state["col"] = col
    return col


def link(o):
    _state["col"].objects.link(o)
    return o


# ---------------- materials ----------------
def mat(name, color=(0.8, 0.8, 0.8), rough=0.5, metal=0.0, emit=None, emit_strength=0.0,
        transmission=0.0, ior=1.45, coat=0.0, noise=0.0, noise_scale=8.0, variation=0.0, alpha=1.0):
    """Principled material. noise>0 adds subtle colour noise (wood/felt/bronze);
    variation>0 shifts colour per object (planks, slats)."""
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    p = nt.nodes.get("Principled BSDF")
    color = tuple(v ** 2.2 for v in color[:3])  # inputs are sRGB-ish, convert to linear
    c = (*color, 1.0)
    p.inputs["Base Color"].default_value = c
    p.inputs["Roughness"].default_value = rough
    p.inputs["Metallic"].default_value = metal
    if transmission:
        p.inputs["Transmission Weight"].default_value = transmission
        p.inputs["IOR"].default_value = ior
    if coat:
        p.inputs["Coat Weight"].default_value = coat
    if emit:
        p.inputs["Emission Color"].default_value = (*emit, 1.0)
        p.inputs["Emission Strength"].default_value = emit_strength
    if alpha < 1.0:
        p.inputs["Alpha"].default_value = alpha
    if noise or variation:
        base = Vector(color[:3])
        col_in = p.inputs["Base Color"]
        mix_src = None
        if noise:
            tex = nt.nodes.new("ShaderNodeTexNoise")
            tex.inputs["Scale"].default_value = noise_scale
            tex.inputs["Detail"].default_value = 6.0
            ramp = nt.nodes.new("ShaderNodeValToRGB")
            ramp.color_ramp.elements[0].position = 0.3
            ramp.color_ramp.elements[1].position = 0.7
            ramp.color_ramp.elements[0].color = (*(base * (1 - noise)), 1)
            ramp.color_ramp.elements[1].color = (*(base * (1 + noise * 0.6)), 1)
            nt.links.new(tex.outputs["Fac"], ramp.inputs["Fac"])
            mix_src = ramp.outputs["Color"]
        if variation:
            info = nt.nodes.new("ShaderNodeObjectInfo")
            hsv = nt.nodes.new("ShaderNodeHueSaturation")
            mr = nt.nodes.new("ShaderNodeMapRange")
            mr.inputs["To Min"].default_value = 1 - variation
            mr.inputs["To Max"].default_value = 1 + variation
            nt.links.new(info.outputs["Random"], mr.inputs["Value"])
            nt.links.new(mr.outputs["Result"], hsv.inputs["Value"])
            if mix_src is not None:
                nt.links.new(mix_src, hsv.inputs["Color"])
            else:
                hsv.inputs["Color"].default_value = c
            mix_src = hsv.outputs["Color"]
        nt.links.new(mix_src, col_in)
    MATS[name] = m
    return m


def mat_glow_cone(name, color, strength=2.0, opacity=0.12):
    """Fake visible light beam: mostly transparent + faint emission."""
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (*color, 1)
    em.inputs["Strength"].default_value = strength
    mix = nt.nodes.new("ShaderNodeMixShader")
    mix.inputs["Fac"].default_value = opacity
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    MATS[name] = m
    return m


def mat_tiles(name, c1, c2, mortar, scale=2.5):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    p = nt.nodes.get("Principled BSDF")
    p.inputs["Roughness"].default_value = 0.55
    tc = nt.nodes.new("ShaderNodeTexCoord")
    br = nt.nodes.new("ShaderNodeTexBrick")
    br.inputs["Scale"].default_value = scale
    br.inputs["Mortar Size"].default_value = 0.012
    br.inputs["Brick Width"].default_value = 1.0
    br.inputs["Row Height"].default_value = 1.0
    br.offset = 0.0
    lin = lambda c: tuple(v ** 2.2 for v in c)
    br.inputs["Color1"].default_value = (*lin(c1), 1)
    br.inputs["Color2"].default_value = (*lin(c2), 1)
    br.inputs["Mortar"].default_value = (*lin(mortar), 1)
    nt.links.new(tc.outputs["Object"], br.inputs["Vector"])
    nt.links.new(br.outputs["Color"], p.inputs["Base Color"])
    MATS[name] = m
    return m


# ---------------- mesh building ----------------
def _finish(name, bm, m=None, smooth=False):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    if smooth:
        for poly in me.polygons:
            poly.use_smooth = True
    if m is not None:
        me.materials.append(m)
    return me


def place(name, me, loc=(0, 0, 0), rot=(0, 0, 0), parent=None, scale=(1, 1, 1)):
    o = bpy.data.objects.new(name, me)
    link(o)
    o.location = loc
    o.rotation_euler = rot
    o.scale = scale
    if parent is not None:
        o.parent = parent
    return o


def empty(name, loc=(0, 0, 0), rot=(0, 0, 0), parent=None):
    o = bpy.data.objects.new(name, None)
    o.empty_display_size = 0.2
    link(o)
    o.location = tuple(loc) + (0,) * (3 - len(loc))
    o.rotation_euler = rot
    if parent is not None:
        o.parent = parent
    return o


def box(name, size, loc=(0, 0, 0), m=None, parent=None, rot=(0, 0, 0), bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    o = place(name, _finish(name, bm, m), loc, rot, parent)
    if bevel:
        mod = o.modifiers.new("bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = "ANGLE"
    return o


def cyl(name, r, h, loc=(0, 0, 0), m=None, parent=None, rot=(0, 0, 0), r2=None, seg=32, smooth=True, cap=True):
    """Cylinder/cone along local Z, centred at loc."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=cap, cap_tris=False, segments=seg, radius1=r,
                          radius2=r if r2 is None else r2, depth=h)
    me = _finish(name, bm, m, smooth)
    o = place(name, me, loc, rot, parent)
    if smooth:
        mod = o.modifiers.new("ws", "WEIGHTED_NORMAL") if False else None
    return o


def sphere(name, r, loc=(0, 0, 0), m=None, parent=None, scale=(1, 1, 1), seg=24, rings=16):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=r)
    return place(name, _finish(name, bm, m, True), loc, (0, 0, 0), parent, scale)


def lathe(name, profile, seg=48, m=None, loc=(0, 0, 0), parent=None, rot=(0, 0, 0), smooth=True, angle=2 * math.pi):
    """Revolve a list of (radius, z) points around Z."""
    bm = bmesh.new()
    full = abs(angle - 2 * math.pi) < 1e-6
    n = seg if full else seg + 1
    rings = []
    for (r, z) in profile:
        ring = []
        for i in range(n):
            a = angle * i / seg
            ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        A, B = rings[k], rings[k + 1]
        for i in range(seg):
            j = (i + 1) % n
            try:
                bm.faces.new((A[i], A[j], B[j], B[i]))
            except ValueError:
                pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return place(name, _finish(name, bm, m, smooth), loc, rot, parent)


def torus(name, R, r, loc=(0, 0, 0), m=None, parent=None, rot=(0, 0, 0), seg=48, mseg=12, angle=2 * math.pi):
    prof = [(R + r * math.cos(2 * math.pi * i / mseg), r * math.sin(2 * math.pi * i / mseg)) for i in range(mseg + 1)]
    return lathe(name, prof, seg, m, loc, parent, rot, True, angle)


def tube(name, pts, r, m=None, parent=None, loc=(0, 0, 0), rot=(0, 0, 0), smooth_curve=True, res=6, flat=None):
    """Tube along points (curve). flat=(w,h) makes a ribbon instead."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r
    cu.bevel_resolution = 3
    cu.use_fill_caps = True
    cu.resolution_u = res
    if flat:
        cu.bevel_depth = 0
        cu.extrude = flat[1]
        cu.offset = 0
        cu.bevel_depth = flat[0]
        cu.bevel_resolution = 0
    if smooth_curve and len(pts) > 2:
        sp = cu.splines.new("NURBS")
        sp.order_u = 3
        sp.use_endpoint_u = True
    else:
        sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        sp.points[i].co = (p[0], p[1], p[2], 1.0)
    if m is not None:
        cu.materials.append(m)
    o = bpy.data.objects.new(name, cu)
    link(o)
    o.location = loc
    o.rotation_euler = rot
    if parent is not None:
        o.parent = parent
    return o


def text(name, body, size, loc=(0, 0, 0), rot=(math.pi / 2, 0, 0), m=None, parent=None, bold=False,
         align="CENTER", extrude=0.001):
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = body
    cu.font = font(bold)
    cu.size = size
    cu.align_x = align
    cu.align_y = "CENTER"
    cu.extrude = extrude
    if m is not None:
        cu.materials.append(m)
    o = bpy.data.objects.new(name, cu)
    link(o)
    o.location = loc
    o.rotation_euler = rot
    if parent is not None:
        o.parent = parent
    return o


def line_box(name, p1, p2, w, d, m=None, parent=None, bm_target=None):
    """Thin box from p1 to p2 (width w, depth d). If bm_target given, add into that bmesh."""
    p1, p2 = Vector(p1), Vector(p2)
    v = p2 - p1
    L = v.length
    own = bm_target is None
    bm = bmesh.new() if own else bm_target
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    bmesh.ops.scale(bm, vec=Vector((w, d, L)), verts=verts)
    q = Vector((0, 0, 1)).rotation_difference(v.normalized())
    bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=q.to_matrix(), verts=verts)
    bmesh.ops.translate(bm, vec=(p1 + p2) / 2, verts=verts)
    if own:
        return place(name, _finish(name, bm, m), parent=parent)
    return None


def line_cyl_bm(bm, p1, p2, r, seg=8):
    p1, p2 = Vector(p1), Vector(p2)
    v = p2 - p1
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=v.length)
    verts = res["verts"]
    q = Vector((0, 0, 1)).rotation_difference(v.normalized())
    bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=q.to_matrix(), verts=verts)
    bmesh.ops.translate(bm, vec=(p1 + p2) / 2, verts=verts)


def bm_obj(name, bm, m=None, parent=None, loc=(0, 0, 0), rot=(0, 0, 0), smooth=False):
    return place(name, _finish(name, bm, m, smooth), loc, rot, parent)


def array(o, count, offset, relative=False):
    mod = o.modifiers.new("arr", "ARRAY")
    mod.count = count
    mod.use_relative_offset = relative
    mod.use_constant_offset = not relative
    if relative:
        mod.relative_offset_displace = offset
    else:
        mod.constant_offset_displace = offset
    return o


def light(name, kind, loc, energy, color=(1, 1, 1), rot=(0, 0, 0), size=0.5, spot=0.6, blend=0.3, parent=None):
    ld = bpy.data.lights.new(name, kind)
    ld.energy = energy
    ld.color = color
    if kind == "AREA":
        ld.size = size
    if kind in ("POINT", "SPOT"):
        ld.shadow_soft_size = size
    if kind == "SPOT":
        ld.spot_size = spot
        ld.spot_blend = blend
    if kind == "SUN":
        ld.angle = 0.05
    o = bpy.data.objects.new(name, ld)
    link(o)
    o.location = loc
    o.rotation_euler = rot
    if parent is not None:
        o.parent = parent
    return o


def look_at(o, target):
    d = Vector(target) - o.matrix_world.translation if o.parent else Vector(target) - Vector(o.location)
    o.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()


def camera(name, loc, target, lens=24, ortho=None):
    cd = bpy.data.cameras.new(name)
    cd.lens = lens
    cd.clip_end = 200
    if ortho:
        cd.type = "ORTHO"
        cd.ortho_scale = ortho
    o = bpy.data.objects.new(name, cd)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    look_at(o, target)
    return o



# ---------------------------------------------------------------- textured pieces (ornaments)
TEX_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "textures")


def mat_image(name, file, rough=0.8):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    p = nt.nodes.get("Principled BSDF")
    p.inputs["Roughness"].default_value = rough
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(os.path.abspath(os.path.join(TEX_DIR, file)), check_existing=True)
    nt.links.new(t.outputs["Color"], p.inputs["Base Color"])
    MATS[name] = m
    return m


def uv_plane(name, size, loc, m, parent, rot=(0, 0, 0)):
    """XY plane with 0..1 UVs (texture faces +Z)."""
    me = bpy.data.meshes.new(name)
    w, h = size[0] / 2, size[1] / 2
    me.from_pydata([(-w, -h, 0), (w, -h, 0), (w, h, 0), (-w, h, 0)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(name="UVMap")
    for i, c in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))):
        uv.data[i].uv = c
    me.materials.append(m)
    return place(name, me, loc, rot, parent)


def uv_disc(name, r, loc, m, parent, tiles=1.0, seg=64):
    bm = bmesh.new()
    bmesh.ops.create_circle(bm, cap_ends=True, segments=seg, radius=r)
    uvl = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops:
            l[uvl].uv = (l.vert.co.x / (2 * r) * tiles + 0.5, l.vert.co.y / (2 * r) * tiles + 0.5)
    return place(name, _finish(name, bm, m), loc, (0, 0, 0), parent)


def uv_band(name, r, z0, z1, m, parent, start=0.0, angle=2 * math.pi, repeats=4, seg=96):
    """Inward-facing cylindrical strip with U running around (repeats times) and V bottom->top."""
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    lo, hi = [], []
    for i in range(seg + 1):
        a = start + angle * i / seg
        lo.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z0)))
        hi.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z1)))
    for i in range(seg):
        f = bm.faces.new((lo[i + 1], lo[i], hi[i], hi[i + 1]))  # normal points to the centre
        u0, u1 = repeats * i / seg, repeats * (i + 1) / seg
        for l, uv in zip(f.loops, ((u1, 0), (u0, 0), (u0, 1), (u1, 1))):
            l[uvl].uv = uv
    return place(name, _finish(name, bm, m), (0, 0, 0), (0, 0, 0), parent)


# ---------------------------------------------------------------- 3D ornaments from Blender/ornaments/motifs.json
_MOTIFS = {}
_ORN_MESH = {}
ORN_FILE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ornaments", "motifs.json")


def ornament(name, motif, size, depth, m, parent, loc, rot):
    """Extruded ornament (flat motif in local XY, thickness along Z, front at +Z). Same motif+size+depth share one mesh."""
    import json
    if not _MOTIFS:
        with open(ORN_FILE) as f:
            _MOTIFS.update(json.load(f))
    key = (motif, round(size, 4), round(depth, 4), m.name)
    me = _ORN_MESH.get(key)
    if me is None:
        cu = bpy.data.curves.new("orn_tmp", "CURVE")
        cu.dimensions = "2D"
        cu.fill_mode = "BOTH"
        cu.extrude = depth / 2
        for poly in _MOTIFS[motif]:
            sp = cu.splines.new("POLY")
            sp.points.add(len(poly) - 1)
            for i, (x, y) in enumerate(poly):
                sp.points[i].co = (x * size, y * size, 0, 1)
            sp.use_cyclic_u = True
        tmp = bpy.data.objects.new("orn_tmp", cu)
        link(tmp)
        dg = bpy.context.evaluated_depsgraph_get()
        me = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg))
        me.name = f"Orn_{motif}_{int(size * 100)}"
        bpy.data.objects.remove(tmp)
        bpy.data.curves.remove(cu)
        me.materials.clear()
        me.materials.append(m)
        _ORN_MESH[key] = me
    return place(name, me, loc, rot, parent)
