"""12 exhibits, each built at real-world scale around a parent empty.
Convention: object stands on z=0, front faces -Y (towards the visitor)."""
import bpy, bmesh, math
from mathutils import Vector
from lib import *


def M():
    return dict(
        wood_light=mat("wood_light", (0.72, 0.52, 0.30), 0.45, noise=0.25, noise_scale=40),
        wood_mid=mat("wood_mid", (0.45, 0.25, 0.12), 0.4, noise=0.3, noise_scale=30),
        wood_dark=mat("wood_dark", (0.16, 0.08, 0.04), 0.35, noise=0.3, noise_scale=30),
        spruce=mat("spruce_top", (0.85, 0.68, 0.45), 0.4, noise=0.15, noise_scale=60),
        string=mat("string_gut", (0.9, 0.85, 0.7), 0.4),
        metal_string=mat("string_metal", (0.8, 0.8, 0.78), 0.25, metal=1.0),
        horsehair=mat("horsehair", (0.85, 0.80, 0.68), 0.7),
        skin=mat("rawhide", (0.88, 0.80, 0.62), 0.6, noise=0.15, noise_scale=12),
        red_lacquer=mat("red_lacquer", (0.45, 0.05, 0.03), 0.25, coat=0.6, noise=0.1),
        brown_lacquer=mat("janggu_lacquer", (0.38, 0.09, 0.05), 0.25, coat=0.6, noise=0.15, noise_scale=20),
        gold=mat("gold", (0.85, 0.62, 0.25), 0.3, metal=1.0),
        bamboo=mat("bamboo", (0.78, 0.62, 0.32), 0.4, noise=0.2, noise_scale=25),
        bamboo_dark=mat("bamboo_dark", (0.42, 0.30, 0.15), 0.45, noise=0.2),
        dark=mat("hole_dark", (0.02, 0.015, 0.01), 0.8),
        rope_red=mat("rope_red", (0.6, 0.05, 0.05), 0.7),
        rope_blue=mat("rope_blue", (0.05, 0.12, 0.45), 0.7),
        bronze=mat("bronze_bell", (0.22, 0.18, 0.13), 0.45, metal=0.85, noise=0.35, noise_scale=6),
        bronze_green=mat("bronze_patina", (0.22, 0.32, 0.26), 0.55, metal=0.6, noise=0.4, noise_scale=5),
        stone=mat("concrete", (0.62, 0.6, 0.56), 0.8, noise=0.15, noise_scale=10),
        steel=mat("steel", (0.6, 0.6, 0.62), 0.3, metal=1.0),
        rope=mat("rope", (0.55, 0.45, 0.3), 0.9),
        gourd=mat("gourd", (0.55, 0.32, 0.12), 0.35, coat=0.4),
        horn=mat("horn", (0.12, 0.08, 0.06), 0.3, coat=0.3),
        tassel=mat("tassel_red", (0.55, 0.03, 0.05), 0.8),
        silk=mat("silk_string", (0.95, 0.9, 0.75), 0.45),
    )


# ------------------------------------------------------------ KAZAKHSTAN
def _pear_body(name, a, b, c, taper, zc, m_back, m_front, front_cut=None, parent=None):
    """Half ellipsoid (back, +Y) tapered at the top; flat front plate at y=0.
    front_cut: only keep the front plate below this z (kobyz open top)."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=24, radius=1.0)
    for v in bm.verts:
        x, y, z = v.co
        t = max(0.0, z)  # taper top half -> pear
        v.co = Vector((x * a * (1 - taper * t), y * b, z * c + zc))
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0),
                           plane_no=(0, -1, 0), clear_outer=True)
    edges = [e for e in bm.edges if e.is_boundary]
    res = bmesh.ops.edgeloop_fill(bm, edges=edges)
    for f in bm.faces:
        f.smooth = True
    for f in res["faces"]:
        f.material_index = 1
        f.smooth = False
    if front_cut is not None:
        bmesh.ops.bisect_plane(bm, geom=res["faces"] + list({e for f in res["faces"] for e in f.edges}) +
                               list({v for f in res["faces"] for v in f.verts}),
                               plane_co=(0, 0, front_cut), plane_no=(0, 0, 1))
        kill = [f for f in bm.faces if f.material_index == 1 and f.calc_center_median().z > front_cut]
        bmesh.ops.delete(bm, geom=kill, context="FACES")
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(m_back)
    me.materials.append(m_front)
    return place(name, me, parent=parent)


def dombra(root_name="KZ_Dombra", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    _pear_body(root_name + "_Body", 0.165, 0.08, 0.23, 0.55, 0.23, m["wood_mid"], m["spruce"], parent=root)
    box(root_name + "_Neck", (0.04, 0.028, 0.56), (0, 0.004, 0.73), m["wood_mid"], root)
    box(root_name + "_Head", (0.05, 0.03, 0.13), (0, 0.012, 1.05), m["wood_mid"], root, rot=(-0.18, 0, 0))
    for i, z in enumerate((1.01, 1.08)):
        cyl(f"{root_name}_Peg{i}", 0.006, 0.12, (0, 0.016, z), m["wood_dark"], root, rot=(0, math.pi / 2, 0), seg=10)
    for i in range(12):
        z = 0.44 + i * 0.042 * (1 - i * 0.025)
        box(f"{root_name}_Fret{i}", (0.042, 0.004, 0.003), (0, -0.012, z), m["string"], root)
    box(root_name + "_Bridge", (0.05, 0.012, 0.012), (0, -0.006, 0.12), m["wood_dark"], root)
    box(root_name + "_Nut", (0.042, 0.006, 0.005), (0, -0.013, 0.99), m["string"], root)
    torus(root_name + "_Rosette", 0.025, 0.003, (0, -0.002, 0.30), m["wood_dark"], root, rot=(math.pi / 2, 0, 0), seg=24, mseg=6)
    for i, x in enumerate((-0.007, 0.007)):
        tube(f"{root_name}_String{i}", [(x, -0.014, 0.12), (x * 0.8, -0.016, 0.99)], 0.0012, m["string"], root, smooth_curve=False)
    # little stand
    box(root_name + "_Stand", (0.22, 0.14, 0.02), (0, 0.02, 0.01), m["wood_dark"], root)
    return root


def kobyz(root_name="KZ_Kobyz", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    _pear_body(root_name + "_Body", 0.11, 0.085, 0.22, 0.35, 0.22, m["wood_mid"], m["skin"], front_cut=0.20, parent=root)
    # dark interior of the open upper bowl
    box(root_name + "_Inner", (0.12, 0.002, 0.18), (0, 0.04, 0.32), m["dark"], root)
    # curved neck rising and bending back to a head
    tube(root_name + "_Neck", [(0, 0.03, 0.40), (0, 0.03, 0.52), (0, 0.06, 0.62), (0, 0.11, 0.66)], 0.018, m["wood_mid"], root)
    for i in range(2):
        cyl(f"{root_name}_Peg{i}", 0.006, 0.1, (0, 0.04 + i * 0.03, 0.60 + i * 0.03), m["wood_dark"], root, rot=(0, math.pi / 2, 0), seg=10)
    box(root_name + "_Bridge", (0.04, 0.01, 0.025), (0, -0.012, 0.10), m["wood_dark"], root)
    for i, x in enumerate((-0.01, 0.01)):
        tube(f"{root_name}_Hair{i}", [(x, -0.022, 0.02), (x, -0.025, 0.10), (x * 0.6, 0.005, 0.60)], 0.0025, m["horsehair"], root)
    # bow: wooden arc + hair
    pts = [(0.22, -0.05, 0.05), (0.27, -0.05, 0.30), (0.24, -0.05, 0.58)]
    tube(root_name + "_Bow", pts, 0.007, m["wood_dark"], root)
    tube(root_name + "_BowHair", [(0.22, -0.05, 0.07), (0.235, -0.05, 0.56)], 0.003, m["horsehair"], root, smooth_curve=False)
    box(root_name + "_Stand", (0.18, 0.14, 0.02), (0, 0.02, 0.01), m["wood_dark"], root)
    return root


def sybyzgy(root_name="KZ_Sybyzgy", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    cyl(root_name + "_Tube", 0.014, 0.62, (0, 0, 0.12), m["wood_light"], root, rot=(0, math.pi / 2, 0), r2=0.012)
    for i in range(4):
        cyl(f"{root_name}_Hole{i}", 0.0045, 0.004, (-0.12 + i * 0.07, 0, 0.1335), m["dark"], root, seg=12)
    for i, x in enumerate((-0.26, 0.26)):
        torus(f"{root_name}_Wrap{i}", 0.0145, 0.003, (x, 0, 0.12), m["rope_red"], root, rot=(0, math.pi / 2, 0), seg=20, mseg=6)
    for i, x in enumerate((-0.2, 0.2)):  # Y supports
        box(f"{root_name}_Sup{i}", (0.02, 0.02, 0.1), (x, 0, 0.055), m["wood_dark"], root)
        box(f"{root_name}_SupL{i}", (0.02, 0.03, 0.02), (x, -0.02, 0.105), m["wood_dark"], root, rot=(0.6, 0, 0))
        box(f"{root_name}_SupR{i}", (0.02, 0.03, 0.02), (x, 0.02, 0.105), m["wood_dark"], root, rot=(-0.6, 0, 0))
    return root


def korkyt_model(root_name="KZ_KorkytAta", loc=(0, 0, 0), rot=(0, 0, 0)):
    """Scale model (~1:12): four kobyz-shaped stelae back to back + pipe organ, on a stone base."""
    m = M()
    root = empty(root_name, loc, rot)
    box(root_name + "_Base", (1.2, 1.2, 0.45), (0, 0, 0.225), m["stone"], root, bevel=0.01)
    box(root_name + "_Top", (1.3, 1.3, 0.04), (0, 0, 0.47), m["stone"], root)
    box(root_name + "_Ground", (0.9, 0.9, 0.03), (0, 0, 0.505), mat("steppe", (0.72, 0.62, 0.42), 0.9), root)
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        bm = bmesh.new()
        res = bmesh.ops.create_cone(bm, cap_ends=False, segments=32, radius1=0.06, radius2=0.20, depth=1.25)
        # keep the outward half -> half-pipe opening outward
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0), plane_no=(-1, 0, 0), clear_inner=True)
        for v in bm.verts:  # flare: upper part leans outward like a kobyz head
            t = (v.co.z + 0.625) / 1.25
            v.co.x += 0.10 * t * t
        o = bm_obj(f"{root_name}_Stele{k}", bm, m["stone"], root, smooth=True)
        mod = o.modifiers.new("solid", "SOLIDIFY")
        mod.thickness = 0.02
        o.location = (0.12 * math.cos(a), 0.12 * math.sin(a), 0.52 + 0.625)
        o.rotation_euler = (0, 0, a)
    # organ pipes in the centre
    bm = bmesh.new()
    for i in range(40):
        ang = i * 2.39996
        rr = 0.012 * math.sqrt(i)
        h = 0.12 + 0.18 * ((i * 7) % 11) / 10
        line_cyl_bm(bm, (rr * math.cos(ang), rr * math.sin(ang), 1.05), (rr * math.cos(ang), rr * math.sin(ang), 1.05 + h * 1.3), 0.006)
    bm_obj(root_name + "_Pipes", bm, m["steel"], root)
    return root


# ------------------------------------------------------------ KOREA
def janggu(root_name="KR_Janggu", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    cz = 0.27
    prof_l = [(0.0, -0.305), (0.165, -0.305), (0.10, -0.15), (0.05, -0.03), (0.045, 0.0)]
    prof_r = [(0.045, 0.0), (0.05, 0.03), (0.095, 0.15), (0.155, 0.295), (0.0, 0.295)]
    lathe(root_name + "_ShellL", prof_l, 48, m["brown_lacquer"], (0, 0, cz), root, rot=(0, math.pi / 2, 0))
    lathe(root_name + "_ShellR", prof_r, 48, m["brown_lacquer"], (0, 0, cz), root, rot=(0, math.pi / 2, 0))
    for side, x, R in (("L", -0.32, 0.215), ("R", 0.31, 0.205)):
        cyl(f"{root_name}_Head{side}", R, 0.018, (x, 0, cz), m["skin"], root, rot=(0, math.pi / 2, 0), seg=48)
        torus(f"{root_name}_Rim{side}", R, 0.012, (x, 0, cz), m["wood_dark"], root, rot=(0, math.pi / 2, 0), seg=48, mseg=8)
    # V lacing between the two rims
    bm = bmesh.new()
    n = 10
    for i in range(n):
        a1 = 2 * math.pi * i / n
        a2 = 2 * math.pi * (i + 0.5) / n
        p1 = (-0.31, 0.205 * math.cos(a1), cz + 0.205 * math.sin(a1))
        p2 = (0.30, 0.195 * math.cos(a2), cz + 0.195 * math.sin(a2))
        p3 = (-0.31, 0.205 * math.cos(a1 + 2 * math.pi / n), cz + 0.205 * math.sin(a1 + 2 * math.pi / n))
        line_cyl_bm(bm, p1, p2, 0.004, 6)
        line_cyl_bm(bm, p2, p3, 0.004, 6)
    bm_obj(root_name + "_Lacing", bm, m["rope_red"], root)
    bm = bmesh.new()  # blue tension sliders
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        res = bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=(0.05, 0.022, 0.022), verts=res["verts"])
        bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=__import__("mathutils").Matrix.Rotation(a, 3, "X"), verts=res["verts"])
        bmesh.ops.translate(bm, vec=(0.2, 0.185 * math.cos(a), cz + 0.185 * math.sin(a)), verts=res["verts"])
    bm_obj(root_name + "_Sliders", bm, m["rope_blue"], root)
    for i, x in enumerate((-0.18, 0.18)):  # cradle
        box(f"{root_name}_Cradle{i}", (0.04, 0.34, 0.06), (x, 0, 0.03), m["wood_dark"], root)
        box(f"{root_name}_CradleA{i}", (0.035, 0.04, 0.12), (x, -0.13, 0.1), m["wood_dark"], root)
        box(f"{root_name}_CradleB{i}", (0.035, 0.04, 0.12), (x, 0.13, 0.1), m["wood_dark"], root)
    # stick (yeolchae) lying in front
    cyl(root_name + "_Stick", 0.004, 0.38, (0.05, -0.24, 0.006), m["bamboo"], root, rot=(0, math.pi / 2, 0.2), seg=8)
    return root


def _zither(root_name, length, w1, w2, thick, n_strings, m_body, m_str, m_bridge, root, legs=True, m_end=None):
    bm = bmesh.new()
    res = bmesh.ops.create_grid(bm, x_segments=2, y_segments=16, size=0.5)
    for v in bm.verts:  # grid is XY -> length along X
        x, y = v.co.x, v.co.y
        v.co = Vector((y * 2 * length / 2, x * 2 * (w1 + (w2 - w1) * (y + 0.5)) / 2, thick))
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=3, use_grid_fill=True)
    ext = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    vs = [e for e in ext["geom"] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(0, 0, -thick), verts=vs)
    for v in bm.verts:  # arch the top
        if v.co.z > thick * 0.5:
            half = (w1 + (w2 - w1) * (v.co.x / length + 0.5)) / 2
            v.co.z += 0.025 * (1 - (v.co.y / max(half, 1e-3)) ** 2)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    body = bm_obj(root_name + "_Body", bm, m_body, root, smooth=True)
    body.location.z = 0.04 if legs else 0
    z0 = body.location.z + thick + 0.025 + 0.035
    bm_s = bmesh.new()
    bm_b = bmesh.new()
    for i in range(n_strings):
        f = (i + 0.5) / n_strings - 0.5
        y1 = f * w1 * 0.8
        y2 = f * w2 * 0.8
        line_cyl_bm(bm_s, (-length / 2 + 0.06, y1, z0 - 0.005), (length / 2 - 0.08, y2, z0 - 0.005), 0.0011, 5)
        bx = -length * 0.1 + length * 0.42 * (i / n_strings) - 0.12 * (i % 2)
        yy = y1 + (y2 - y1) * (bx / length + 0.5)
        r = bmesh.ops.create_cone(bm_b, cap_ends=True, segments=3, radius1=0.013, radius2=0.002, depth=0.05)
        bmesh.ops.translate(bm_b, vec=(bx, yy, z0 - 0.028), verts=r["verts"])
    bm_obj(root_name + "_Strings", bm_s, m_str, root)
    bm_obj(root_name + "_Bridges", bm_b, m_bridge, root)
    if m_end is not None:
        box(root_name + "_EndA", (0.05, w1 + 0.01, thick + 0.03), (-length / 2 + 0.02, 0, body.location.z + thick / 2 + 0.01), m_end, root)
        box(root_name + "_EndB", (0.05, w2 + 0.01, thick + 0.03), (length / 2 - 0.02, 0, body.location.z + thick / 2 + 0.01), m_end, root)
    if legs:
        for i, x in enumerate((-length / 2 + 0.15, length / 2 - 0.15)):
            box(f"{root_name}_Leg{i}", (0.05, (w1 + w2) / 2, 0.04), (x, 0, 0.02), m_body, root)
    return body


def gayageum(root_name="KR_Gayageum", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    _zither(root_name, 1.60, 0.30, 0.28, 0.07, 12, m["wood_light"], m["silk"], m["wood_dark"], root)
    # string ends hanging over the tail
    bm = bmesh.new()
    for i in range(12):
        y = ((i + 0.5) / 12 - 0.5) * 0.24
        line_cyl_bm(bm, (0.78, y, 0.14), (0.86, y * 1.1, -0.05 + 0.01 * (i % 3)), 0.0025, 5)
    bm_obj(root_name + "_Tail", bm, m["silk"], root)
    return root


def daegeum(root_name="KR_Daegeum", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    z = 0.09
    cyl(root_name + "_Tube", 0.021, 0.82, (0, 0, z), m["bamboo"], root, rot=(0, math.pi / 2, 0), r2=0.019)
    for i in range(6):
        torus(f"{root_name}_Node{i}", 0.0215 - i * 0.0003, 0.003, (-0.36 + i * 0.14, 0, z), m["bamboo_dark"], root, rot=(0, math.pi / 2, 0), seg=24, mseg=6)
    for i in range(6):
        cyl(f"{root_name}_Hole{i}", 0.0055, 0.004, (0.02 + i * 0.045, 0, z + 0.0205), m["dark"], root, seg=12)
    cyl(root_name + "_Mouth", 0.007, 0.004, (-0.30, 0, z + 0.0205), m["dark"], root, seg=12)
    cyl(root_name + "_Membrane", 0.008, 0.004, (-0.20, 0, z + 0.021), m["skin"], root, seg=12)
    cyl(root_name + "_Tassel", 0.012, 0.12, (0.43, 0, z - 0.06), m["tassel"], root, r2=0.004, seg=12)
    for i, x in enumerate((-0.25, 0.25)):
        box(f"{root_name}_Holder{i}", (0.03, 0.05, 0.07), (x, 0, 0.035), m["wood_dark"], root)
    return root


def seongdeok_bell(root_name="KR_Bell", loc=(0, 0, 0), rot=(0, 0, 0)):
    """Reduced-scale replica (~1.8 m bell) in a wooden frame with a striking log."""
    m = M()
    root = empty(root_name, loc, rot)
    lip = 0.35
    outer = [(0.78, 0.0), (0.80, 0.06), (0.78, 0.20), (0.74, 0.55), (0.70, 1.00), (0.66, 1.40), (0.62, 1.68), (0.55, 1.78), (0.0, 1.80)]
    inner = [(0.0, 1.70), (0.50, 1.69), (0.57, 1.45), (0.62, 1.0), (0.66, 0.5), (0.70, 0.1), (0.72, 0.0)]
    prof = outer + inner + [(0.78, 0.0)]
    lathe(root_name + "_Bell", prof, 72, m["bronze"], (0, 0, lip), root)
    for i, (r, z) in enumerate(((0.80, 0.10), (0.75, 0.40), (0.63, 1.62))):
        torus(f"{root_name}_Band{i}", r, 0.025, (0, 0, lip + z), m["bronze"], root, seg=72, mseg=8)
    # 4 nipple panels x 9 knobs
    bm = bmesh.new()
    for k in range(4):
        a0 = k * math.pi / 2 + math.pi / 4
        for row in range(3):
            for col in range(3):
                a = a0 + (col - 1) * 0.12
                z = lip + 1.25 + row * 0.11
                r = 0.67 - (z - lip - 1.25) * 0.1 + 0.015
                res = bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=0.025)
                bmesh.ops.translate(bm, vec=(r * math.cos(a), r * math.sin(a), z), verts=res["verts"])
    bm_obj(root_name + "_Knobs", bm, m["bronze"], root, smooth=True)
    for k in range(2):  # lotus striking seats
        a = math.pi * k
        cyl(f"{root_name}_Seat{k}", 0.12, 0.02, (0.735 * math.cos(a), 0.735 * math.sin(a), lip + 0.55), m["bronze"], root,
            rot=(0, math.pi / 2, a), seg=24)
    cyl(root_name + "_SoundPipe", 0.06, 0.3, (0.18, 0, lip + 1.95), m["bronze"], root, seg=24)
    torus(root_name + "_Loop", 0.14, 0.04, (-0.05, 0, lip + 1.98), m["bronze"], root, rot=(math.pi / 2, 0, 0), seg=32, mseg=10)
    # frame
    for i, x in enumerate((-1.25, 1.25)):
        box(f"{root_name}_Post{i}", (0.22, 0.22, 3.0), (x, 0, 1.5), m["wood_mid"], root, bevel=0.01)
        box(f"{root_name}_Foot{i}", (0.4, 0.9, 0.15), (x, 0, 0.075), m["wood_dark"], root)
    box(root_name + "_Beam", (3.9, 0.26, 0.26), (0.5, 0, 2.62), m["wood_mid"], root, bevel=0.01)
    box(root_name + "_Beam2", (2.7, 0.18, 0.18), (0, 0, 2.95), m["wood_dark"], root)
    cyl(root_name + "_Hook", 0.035, 0.3, (-0.05, 0, 2.38), m["steel"], root, seg=12)
    # striking log hanging from the beam, aimed at the seat
    log_y = 0.0
    cyl(root_name + "_Log", 0.11, 1.1, (1.45, log_y, lip + 0.55), m["wood_light"], root, rot=(0, math.pi / 2, 0), seg=24)
    for i, x in enumerate((1.1, 1.8)):
        tube(f"{root_name}_Rope{i}", [(x, log_y, lip + 0.66), (x, log_y, 2.49)], 0.012, m["rope"], root, smooth_curve=False)
    return root


# ------------------------------------------------------------ KOREA (team list, Dec 2026): geomungo, haegeum, eunggo
# Block-out stand-ins at real size. Replace with the CC-BY Korea Heritage Service models from Sketchfab
# (see Unity/KR_Models_README.md); keep the root names so scripts and colliders still find them.
def geomungo(root_name="KR_Geomungo", loc=(0, 0, 0), rot=(0, 0, 0)):
    """6-string fretted zither, ~1.62 m. 16 raised frets (gwae) under the middle strings, 3 movable bridges,
    leather guard (daemo) where the suldae stick strikes."""
    m = M()
    root = empty(root_name, loc, rot)
    L, w1, w2, th = 1.62, 0.20, 0.19, 0.08
    _zither(root_name, L, w1, w2, th, 6, m["wood_mid"], m["silk"], m["wood_dark"], root)
    z_top = 0.04 + th + 0.02
    z_str = 0.04 + th + 0.025 + 0.035 - 0.005
    bm = bmesh.new()
    for i in range(16):
        x = -0.42 + i * 0.055
        h = (z_str - z_top) - 0.002 - i * 0.0012
        res = bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=(0.012, 0.09, max(h, 0.008)), verts=res["verts"])
        bmesh.ops.translate(bm, vec=(x, 0.005, z_top + max(h, 0.008) / 2), verts=res["verts"])
    bm_obj(root_name + "_Frets", bm, m["wood_light"], root)
    box(root_name + "_Daemo", (0.20, 0.17, 0.004), (-0.62, 0, z_top + 0.004), m["skin"], root)
    cyl(root_name + "_Suldae", 0.005, 0.20, (-0.55, -0.16, 0.06), m["bamboo"], root, rot=(0, math.pi / 2, 0.3), seg=8)
    bm = bmesh.new()  # string ends hanging over the tail
    for i in range(6):
        y = ((i + 0.5) / 6 - 0.5) * 0.15
        line_cyl_bm(bm, (0.79, y, 0.15), (0.86, y * 1.1, -0.04 + 0.01 * (i % 3)), 0.003, 5)
    bm_obj(root_name + "_Tail", bm, m["silk"], root)
    return root


def haegeum(root_name="KR_Haegeum", loc=(0, 0, 0), rot=(0, 0, 0)):
    """2-string vertical fiddle, ~0.7 m. Bow hair runs BETWEEN the two strings.
    Separate parts for scripts: _String0/_String1 (touch to play), _Bow."""
    m = M()
    root = empty(root_name, loc, rot)
    # soundbox (bokpan face toward the visitor, -Y)
    cyl(root_name + "_Soundbox", 0.055, 0.12, (0, 0.0, 0.07), m["wood_dark"], root, rot=(math.pi / 2, 0, 0), seg=24)
    cyl(root_name + "_Face", 0.052, 0.004, (0, -0.061, 0.07), m["wood_light"], root, rot=(math.pi / 2, 0, 0), seg=24)
    # bamboo neck (ipjukdae), slight backward curve
    tube(root_name + "_Neck", [(0, 0.04, 0.09), (0, 0.045, 0.35), (0, 0.06, 0.58), (0, 0.085, 0.70)], 0.011, m["bamboo"], root)
    for i, z in enumerate((0.52, 0.60)):  # tuning pegs
        cyl(f"{root_name}_Peg{i}", 0.007, 0.13, (0, 0.05 + i * 0.008, z), m["wood_dark"], root, rot=(0, math.pi / 2, 0), seg=10)
    cyl(root_name + "_Wonsan", 0.004, 0.025, (0, -0.064, 0.085), m["wood_light"], root, rot=(0, 0, 0), seg=8)
    for i, x in enumerate((-0.006, 0.006)):
        tube(f"{root_name}_String{i}", [(x, -0.066, 0.10), (x, 0.03, 0.44)], 0.0011, m["silk"], root, smooth_curve=False)
    tube(root_name + "_Sanseong", [(0, 0.03, 0.44), (0, 0.04, 0.46)], 0.004, m["rope_red"], root, smooth_curve=False)
    # bow: curved bamboo stick + horsehair, leaning against the instrument
    bow = empty(root_name + "_Bow", (0.0, -0.08, 0.02), (0.0, math.radians(25), 0), parent=root)
    tube(root_name + "_BowStick", [(0, 0, 0), (0.03, 0, 0.3), (0.0, 0, 0.62)], 0.005, m["bamboo_dark"], bow)
    tube(root_name + "_BowHair", [(-0.01, 0, 0.03), (-0.01, 0, 0.60)], 0.002, m["horsehair"], bow, smooth_curve=False)
    box(root_name + "_Stand", (0.16, 0.16, 0.02), (0, 0.0, 0.01), m["wood_dark"], root)
    return root


def eunggo_drum(root_name="KR_Eunggo_Drum", loc=(0, 0, 0), rot=(0, 0, 0)):
    """Just the drum (carry-able part). Axis along X; origin at the drum centre."""
    m = M()
    root = empty(root_name, loc, rot)
    Lh, rh, rb = 0.27, 0.19, 0.23
    prof = [(0.0, -Lh), (rh, -Lh), (rb * 0.97, -Lh * 0.5), (rb, 0.0), (rb * 0.97, Lh * 0.5), (rh, Lh), (0.0, Lh)]
    lathe(root_name + "_Shell", prof, 40, m["red_lacquer"], (0, 0, 0), root, rot=(0, math.pi / 2, 0))
    for side, x in (("L", -Lh - 0.005), ("R", Lh + 0.005)):
        cyl(f"{root_name}_Head{side}", rh + 0.012, 0.012, (x, 0, 0), m["skin"], root, rot=(0, math.pi / 2, 0), seg=40)
        torus(f"{root_name}_Tacks{side}", rh + 0.008, 0.006, (x * 0.96, 0, 0), m["gold"], root, rot=(0, math.pi / 2, 0), seg=40, mseg=6)
    torus(root_name + "_Band", rb + 0.003, 0.01, (0, 0, 0), m["gold"], root, rot=(0, math.pi / 2, 0), seg=40, mseg=6)
    for i, x in enumerate((-0.12, 0.12)):  # hanging rings
        torus(f"{root_name}_Ring{i}", 0.03, 0.006, (x, 0, rb + 0.03), m["gold"], root, rot=(math.pi / 2, 0, 0), seg=16, mseg=6)
    return root


def eunggo(root_name="KR_Eunggo", loc=(0, 0, 0), rot=(0, 0, 0)):
    """Court drum hung in a frame with phoenix-head finials, frame standing on four (block-out) tigers.
    Children: KR_Eunggo_Drum (grab -> carry to the red pad), KR_Eunggo_Mallet."""
    m = M()
    root = empty(root_name, loc, rot)
    drum_z, post_x, top_z = 1.05, 0.55, 1.75
    tiger = mat("tiger_ochre", (0.80, 0.55, 0.20), 0.6, noise=0.25, noise_scale=12)
    for i, (x, y) in enumerate(((-post_x, -0.25), (-post_x, 0.25), (post_x, -0.25), (post_x, 0.25))):
        sphere(f"{root_name}_Tiger{i}", 0.12, (x, y, 0.12), tiger, root, scale=(0.9, 1.4, 1.0), seg=16, rings=10)
        sphere(f"{root_name}_TigerHead{i}", 0.07, (x, y - 0.16 * (1 if y < 0 else -1), 0.2), tiger, root, seg=12, rings=8)
    for sx in (-1, 1):
        box(f"{root_name}_Base{sx}", (0.12, 0.62, 0.08), (sx * post_x, 0, 0.24), m["wood_dark"], root)
        cyl(f"{root_name}_Post{sx}", 0.04, top_z - 0.28, (sx * post_x, 0, 0.28 + (top_z - 0.28) / 2), m["red_lacquer"], root, seg=16)
        # phoenix head finial (block-out: curved neck + head + beak)
        tube(f"{root_name}_PhoenixNeck{sx}", [(sx * post_x, 0, top_z), (sx * (post_x + 0.10), -0.02, top_z + 0.14),
                                               (sx * (post_x + 0.17), -0.08, top_z + 0.20)], 0.025, m["gold"], root)
        sphere(f"{root_name}_PhoenixHead{sx}", 0.04, (sx * (post_x + 0.18), -0.10, top_z + 0.21), m["gold"], root, seg=12, rings=8)
        cyl(f"{root_name}_PhoenixBeak{sx}", 0.015, 0.06, (sx * (post_x + 0.18), -0.15, top_z + 0.21), m["gold"], root,
            rot=(math.pi / 2, 0, 0), r2=0.002, seg=8)
        tube(f"{root_name}_Tassel{sx}", [(sx * (post_x + 0.17), -0.10, top_z + 0.17), (sx * (post_x + 0.17), -0.10, top_z - 0.35)],
             0.012, m["tassel"], root, smooth_curve=False)
    box(root_name + "_TopBar", (2 * post_x + 0.12, 0.07, 0.07), (0, 0, top_z - 0.05), m["red_lacquer"], root)
    for i, x in enumerate((-0.12, 0.12)):
        tube(f"{root_name}_Cord{i}", [(x, 0, top_z - 0.08), (x, 0, drum_z + 0.26)], 0.006, m["rope_red"], root, smooth_curve=False)
    d = eunggo_drum(root_name + "_Drum", (0, 0, drum_z))
    d.parent = root
    mallet = empty(root_name + "_Mallet", (0.25, -0.32, 0.30), (0, math.radians(80), math.radians(20)), parent=root)
    cyl(root_name + "_MalletStick", 0.008, 0.32, (0, 0, 0), m["wood_mid"], mallet, seg=10)
    sphere(root_name + "_MalletHead", 0.025, (0, 0, 0.17), m["skin"], mallet, seg=12, rings=8)
    return root


def slot(root_name):
    """Empty exhibit root for instruments that only exist as downloaded models (filled by real_models.py)."""
    def build(loc=(0, 0, 0), rot=(0, 0, 0)):
        return empty(root_name, loc, rot)
    return build


# ------------------------------------------------------------ VIETNAM
def dan_bau(root_name="VN_DanBau", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    L = 1.1
    bm = bmesh.new()
    res = bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        x = v.co.x
        sc = 0.11 if x < 0 else 0.15  # tapered box: narrower at the rod end
        v.co = Vector((x * L, v.co.y * sc, v.co.z * sc * 0.9 + sc * 0.45))
    body = bm_obj(root_name + "_Box", bm, m["red_lacquer"], root)
    mod = body.modifiers.new("bev", "BEVEL")
    mod.width = 0.006
    mod.segments = 2
    for i, x in enumerate((-0.35, 0.0, 0.35)):  # gold ornament bands on the side
        box(f"{root_name}_Orn{i}", (0.18, 0.002, 0.03), (x, -0.066, 0.065), m["gold"], root)
    box(root_name + "_TopStrip", (L - 0.05, 0.08, 0.004), (0, 0, 0.13), m["wood_mid"], root)
    # flexible rod (horn) at the left end, gourd on it
    tube(root_name + "_Rod", [(-0.50, 0, 0.12), (-0.50, 0, 0.30), (-0.47, 0, 0.48), (-0.41, 0, 0.60)], 0.007, m["horn"], root)
    sphere(root_name + "_Gourd", 0.045, (-0.495, 0, 0.30), m["gourd"], root, scale=(1, 1, 1.25))
    # tuning peg at the right end
    cyl(root_name + "_Peg", 0.008, 0.16, (0.50, 0, 0.13), m["wood_dark"], root, rot=(math.pi / 2, 0, 0), seg=12)
    cyl(root_name + "_PegKnob", 0.018, 0.03, (0.50, -0.09, 0.13), m["wood_dark"], root, rot=(math.pi / 2, 0, 0), seg=16)
    tube(root_name + "_String", [(0.50, 0, 0.14), (-0.49, 0, 0.40)], 0.0012, m["metal_string"], root, smooth_curve=False)
    return root


def dan_tranh(root_name="VN_DanTranh", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    _zither(root_name, 1.10, 0.24, 0.16, 0.06, 16, m["wood_mid"], m["metal_string"], m["wood_light"], root,
            legs=False, m_end=m["red_lacquer"])
    return root


def sao_truc(root_name="VN_SaoTruc", loc=(0, 0, 0), rot=(0, 0, 0)):
    """Three bamboo flutes standing upright in holders."""
    m = M()
    root = empty(root_name, loc, rot)
    box(root_name + "_Block", (0.36, 0.1, 0.06), (0, 0, 0.03), m["wood_dark"], root)
    for k, (x, Lf, r) in enumerate(((-0.11, 0.42, 0.011), (0.0, 0.55, 0.013), (0.11, 0.66, 0.015))):
        cyl(f"{root_name}_Flute{k}", r, Lf, (x, 0, 0.06 + Lf / 2), m["bamboo"], root, seg=20)
        for i in range(6):
            cyl(f"{root_name}_Hole{k}_{i}", r * 0.33, 0.004, (x, -r + 0.0005, 0.06 + Lf * (0.2 + i * 0.07)), m["dark"], root,
                rot=(math.pi / 2, 0, 0), seg=10)
        cyl(f"{root_name}_Blow{k}", r * 0.38, 0.004, (x, -r + 0.0005, 0.06 + Lf * 0.86), m["dark"], root, rot=(math.pi / 2, 0, 0), seg=10)
        torus(f"{root_name}_Ring{k}", r + 0.0005, 0.0025, (x, 0, 0.06 + Lf * 0.97), m["bamboo_dark"], root, seg=20, mseg=6)
    return root


def dong_son_drum(root_name="VN_DongSonDrum", loc=(0, 0, 0), rot=(0, 0, 0)):
    m = M()
    root = empty(root_name, loc, rot)
    outer = [(0.40, 0.0), (0.39, 0.05), (0.35, 0.18), (0.33, 0.30), (0.36, 0.40), (0.41, 0.50), (0.43, 0.57), (0.44, 0.63),
             (0.45, 0.65), (0.0, 0.65)]
    inner = [(0.0, 0.63), (0.41, 0.62), (0.40, 0.55), (0.34, 0.40), (0.31, 0.30), (0.33, 0.18), (0.37, 0.04), (0.38, 0.0)]
    lathe(root_name + "_Body", outer + inner + [(0.40, 0.0)], 72, m["bronze_green"], (0, 0, 0), root)
    # top face decoration: star + concentric rings + birds
    bm = bmesh.new()
    n = 14
    pts = []
    for i in range(2 * n):
        r = 0.095 if i % 2 == 0 else 0.03
        a = math.pi * i / n
        pts.append(bm.verts.new((r * math.cos(a), r * math.sin(a), 0.652)))
    c = bm.verts.new((0, 0, 0.652))
    for i in range(2 * n):
        bm.faces.new((c, pts[i], pts[(i + 1) % (2 * n)]))
    ext = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    bmesh.ops.translate(bm, vec=(0, 0, 0.006), verts=[v for v in ext["geom"] if isinstance(v, bmesh.types.BMVert)])
    bm_obj(root_name + "_Star", bm, m["gold"], root)
    for i, r in enumerate((0.12, 0.16, 0.24, 0.29, 0.37, 0.42)):
        torus(f"{root_name}_Ring{i}", r, 0.004, (0, 0, 0.652), m["bronze_green"], root, seg=72, mseg=6)
    bm = bmesh.new()  # flying birds (simple chevrons) between rings
    for i in range(10):
        a = 2 * math.pi * i / 10
        cx, cy = 0.33 * math.cos(a), 0.33 * math.sin(a)
        tx, ty = -math.sin(a), math.cos(a)
        nx, ny = math.cos(a), math.sin(a)
        p0 = Vector((cx + tx * 0.04, cy + ty * 0.04, 0.653))
        p1 = Vector((cx - tx * 0.03 + nx * 0.02, cy - ty * 0.03 + ny * 0.02, 0.653))
        p2 = Vector((cx - tx * 0.03 - nx * 0.02, cy - ty * 0.03 - ny * 0.02, 0.653))
        f = bm.faces.new((bm.verts.new(p0), bm.verts.new(p1), bm.verts.new(p2)))
    ext = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    bmesh.ops.translate(bm, vec=(0, 0, 0.005), verts=[v for v in ext["geom"] if isinstance(v, bmesh.types.BMVert)])
    bm_obj(root_name + "_Birds", bm, m["gold"], root)
    for k in range(4):  # handles
        a = k * math.pi / 2 + math.pi / 4
        torus(f"{root_name}_Handle{k}", 0.045, 0.01, (0.40 * math.cos(a), 0.40 * math.sin(a), 0.42), m["bronze_green"], root,
              rot=(0, math.pi / 2, a), seg=16, mseg=6, angle=math.pi)
    for i, z in enumerate((0.08, 0.22, 0.47)):
        torus(f"{root_name}_Band{i}", [0.385, 0.335, 0.405][i], 0.006, (0, 0, z), m["gold"], root, seg=72, mseg=6)
    return root


BUILDERS = {
    "dombra": dombra, "kobyz": kobyz, "sybyzgy": sybyzgy, "korkyt": korkyt_model,
    "eunggo": eunggo, "geomungo": geomungo, "haegeum": haegeum, "bell": seongdeok_bell,
    "janggu": janggu, "gayageum": gayageum, "daegeum": daegeum,
    "danbau": dan_bau, "dantranh": dan_tranh, "sao": sao_truc, "drum": dong_son_drum,
}
