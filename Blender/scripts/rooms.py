"""Rooms, hall, stage and shared display furniture. Each room is built in local
coordinates (centre at 0,0, entrance on -Y, back wall on +Y) under a root empty."""
import bpy, bmesh, math, random
from mathutils import Vector
from lib import *
import instruments as I

PAD_COLORS = {"KR": (1.0, 0.18, 0.12), "KZ": (0.1, 0.95, 0.75), "VN": (0.62, 0.25, 1.0)}


def FM():
    return dict(
        plinth=mat("plinth", (0.16, 0.15, 0.15), 0.6),
        plinth_top=mat("plinth_top", (0.30, 0.29, 0.28), 0.5),
        glass=mat("glass", (0.95, 0.97, 0.98), 0.02, transmission=1.0, ior=1.45),
        frame=mat("vitrine_frame", (0.08, 0.08, 0.08), 0.4, metal=0.6),
        panel=mat("panel", (0.06, 0.07, 0.08), 0.5),
        panel_text=mat("panel_text", (1, 1, 1), 0.5, emit=(1, 0.97, 0.9), emit_strength=1.5),
        panel_line=mat("panel_line", (0.6, 0.6, 0.6), 0.5, emit=(0.55, 0.55, 0.55), emit_strength=0.6),
        glow_warm=mat("glow_warm", (1, 0.8, 0.5), 0.5, emit=(1.0, 0.72, 0.4), emit_strength=6),
    )


# ---------------------------------------------------------------- furniture
def plinth_round(name, r, h, parent, loc):
    f = FM()
    root = empty(name, loc, parent=parent)
    cyl(name + "_Body", r, h, (0, 0, h / 2), f["plinth"], root, seg=64)
    cyl(name + "_Top", r + 0.02, 0.03, (0, 0, h + 0.015), f["plinth_top"], root, seg=64)
    torus(name + "_Glow", r + 0.005, 0.008, (0, 0, 0.03), f["glow_warm"], root, seg=64, mseg=6)
    return root, h + 0.03


def plinth_box(name, size, parent, loc, rot=(0, 0, 0)):
    f = FM()
    root = empty(name, loc, rot, parent=parent)
    box(name + "_Body", size, (0, 0, size[2] / 2), f["plinth"], root, bevel=0.01)
    box(name + "_Top", (size[0] + 0.03, size[1] + 0.03, 0.03), (0, 0, size[2] + 0.015), f["plinth_top"], root)
    return root, size[2] + 0.03


def vitrine(name, w, d, base_h, glass_h, parent, loc, rot=(0, 0, 0)):
    f = FM()
    root = empty(name, loc, rot, parent=parent)
    box(name + "_Base", (w, d, base_h), (0, 0, base_h / 2), f["plinth"], root, bevel=0.01)
    box(name + "_Glass", (w - 0.01, d - 0.01, glass_h), (0, 0, base_h + glass_h / 2), f["glass"], root)
    bm = bmesh.new()
    z0, z1 = base_h, base_h + glass_h
    for sx in (-1, 1):
        for sy in (-1, 1):
            line_box(None, (sx * w / 2, sy * d / 2, z0), (sx * w / 2, sy * d / 2, z1), 0.012, 0.012, bm_target=bm)
    bm_obj(name + "_Frame", bm, f["frame"], root)
    light(name + "_Light", "POINT", (0, 0, z1 - 0.05), 8, (1, 0.9, 0.75), size=0.05, parent=root)
    return root, base_h + 0.005


def info_panel(name, title, subtitle, parent, loc, rot=(0, 0, 0)):
    """Standing panel: post + tilted dark board with title, subtitle and placeholder text lines + buttons."""
    f = FM()
    root = empty(name, loc, rot, parent=parent)
    box(name + "_Post", (0.05, 0.05, 1.15), (0, 0.04, 0.575), f["frame"], root)
    board = empty(name + "_Board", (0, 0, 1.28), (-0.45, 0, 0), parent=root)
    box(name + "_Plate", (0.56, 0.015, 0.36), (0, 0, 0), f["panel"], board, bevel=0.004)
    text(name + "_Title", title, 0.045, (0, -0.009, 0.12), (math.pi / 2, 0, 0), f["panel_text"], board, bold=True)
    text(name + "_Sub", subtitle, 0.024, (0, -0.009, 0.07), (math.pi / 2, 0, 0), f["panel_line"], board)
    for i, w in enumerate((0.44, 0.40, 0.44, 0.30)):
        box(f"{name}_Line{i}", (w, 0.004, 0.008), (-0.22 + w / 2, -0.009, 0.02 - i * 0.03), f["panel_line"], board)
    for i, x in enumerate((-0.17, 0.0, 0.17)):
        box(f"{name}_Btn{i}", (0.13, 0.006, 0.04), (x, -0.01, -0.13), f["glow_warm"] if i == 0 else f["panel_line"], board, bevel=0.004)
    return root


def exhibit_set(prefix, parent, spec):
    """spec: list of dicts {kind, at, rot, builder, title, sub, panel_at, panel_rot, scale}"""
    for s in spec:
        kind = s["kind"]
        x, y = s["at"]
        zrot = s.get("rot", 0.0)
        if kind == "round":
            p, top = plinth_round(f"{prefix}_{s['id']}_Plinth", s.get("r", 0.45), s.get("h", 0.6), parent, (x, y, 0))
        elif kind == "box":
            p, top = plinth_box(f"{prefix}_{s['id']}_Plinth", s["size"], parent, (x, y, 0), (0, 0, zrot))
        elif kind == "vitrine":
            p, top = vitrine(f"{prefix}_{s['id']}_Vitrine", s["size"][0], s["size"][1], s.get("base", 0.85), s.get("glass", 0.8),
                             parent, (x, y, 0), (0, 0, zrot))
        else:
            p, top = parent, 0.0
        obj = s["builder"](loc=(0, 0, top), rot=(0, 0, s.get("obj_rot", 0.0)))
        obj.parent = p if kind not in ("floor",) else parent
        if kind == "floor":
            obj.location = (x, y, s.get("z", 0.0))
            obj.rotation_euler = (0, 0, zrot)
        if s.get("scale"):
            obj.scale = (s["scale"],) * 3
        if s.get("title"):
            px, py = s["panel_at"]
            info_panel(f"{prefix}_{s['id']}_Panel", s["title"], s["sub"], parent, (px, py, 0), (0, 0, s.get("panel_rot", 0.0)))
        if s.get("spot"):
            sx, sy, sz = s["spot"]
            sp = light(f"{prefix}_{s['id']}_Spot", "SPOT", (x + sx, y + sy, sz), s.get("spot_w", 250), (1, 0.88, 0.7),
                       spot=0.5, blend=0.5, size=0.08, parent=parent)
            look_at(sp, (x, y, top + 0.4))


# ---------------------------------------------------------------- KAZAKHSTAN yurt
def yurt_room(root):
    R, wall_h, crown_z, crown_r = 4.5, 1.9, 4.6, 0.85
    felt = mat("felt_white", (0.90, 0.86, 0.76), 0.95, noise=0.08, noise_scale=6)
    pole = mat("uyk_red", (0.70, 0.22, 0.10), 0.5, noise=0.15, noise_scale=30)
    lattice = mat("kerege", (0.74, 0.48, 0.26), 0.5, noise=0.2, noise_scale=30)
    floor = mat("yurt_floor", (0.30, 0.20, 0.12), 0.7, noise=0.2)
    red = mat("syrmak_red", (0.62, 0.08, 0.07), 0.9, noise=0.12, noise_scale=20)
    ochre = mat("syrmak_ochre", (0.86, 0.60, 0.20), 0.9)
    cream = mat("syrmak_cream", (0.92, 0.86, 0.72), 0.9)
    dark = mat("syrmak_dark", (0.20, 0.08, 0.05), 0.9)
    door_gap = 0.42  # radians each side of the entrance

    cyl("KZ_Floor", R + 0.05, 0.06, (0, 0, -0.03), floor, root, seg=96)
    # syrmak carpet: concentric rings + ram-horn motifs
    cyl("KZ_Carpet0", 3.6, 0.012, (0, 0, 0.006), red, root, seg=96)
    torus("KZ_Carpet1", 3.45, 0.06, (0, 0, 0.012), cream, root, rot=(0, 0, 0), seg=96, mseg=4)
    cyl("KZ_Carpet2", 2.1, 0.014, (0, 0, 0.008), dark, root, seg=96)
    cyl("KZ_Carpet3", 1.9, 0.016, (0, 0, 0.009), red, root, seg=96)
    torus("KZ_Carpet4", 1.2, 0.05, (0, 0, 0.016), ochre, root, seg=96, mseg=4)
    # felt wall behind lattice (with door gap)
    lathe("KZ_FeltWall", [(R + 0.12, 0.0), (R + 0.12, wall_h)], 96, felt, (0, 0, 0), root, smooth=True,
          angle=2 * math.pi - 2 * door_gap, rot=(0, 0, -math.pi / 2 + door_gap))
    # kerege lattice: two families of diagonal slats
    bm = bmesh.new()
    n = 110
    for i in range(n):
        a = 2 * math.pi * i / n
        da = 0.42
        for sgn in (1, -1):
            a2 = a + sgn * da
            mid = (a + a2) / 2 + math.pi / 2
            if min(abs(((mid - 0) % (2 * math.pi)) - math.pi / 2 - math.pi), 9) < door_gap + 0.1:
                pass
            p1 = (R * math.cos(a), R * math.sin(a), 0.05)
            p2 = (R * math.cos(a2), R * math.sin(a2), wall_h)
            # skip slats crossing the door (door centred at angle -pi/2)
            def near_door(ang):
                d = (ang + math.pi / 2 + math.pi) % (2 * math.pi) - math.pi
                return abs(d) < door_gap
            if near_door(a) or near_door(a2) or near_door((a + a2) / 2):
                continue
            line_box(None, p1, p2, 0.035, 0.02, bm_target=bm)
    bm_obj("KZ_Kerege", bm, lattice, root)
    # door frame (carved, painted)
    door = mat("door_orange", (0.78, 0.38, 0.12), 0.5, noise=0.1)
    for sx in (-1, 1):
        a = -math.pi / 2 + sx * door_gap
        box(f"KZ_DoorPost{sx}", (0.14, 0.16, 2.05), (R * math.cos(a), R * math.sin(a), 1.02), door, root, rot=(0, 0, a + math.pi / 2))
    box("KZ_DoorLintel", (2 * R * math.sin(door_gap) + 0.15, 0.16, 0.16), (0, -R * math.cos(door_gap), 2.1), door, root)

    roof = use_col("Roof_KZ", bpy.data.collections["Rooms"])
    rroot = empty("KZ_RoofRoot", parent=root)
    bm = bmesh.new()
    n_poles = 72
    for i in range(n_poles):
        a = 2 * math.pi * i / n_poles
        p1 = Vector((R * math.cos(a), R * math.sin(a), wall_h))
        p2 = Vector((crown_r * math.cos(a), crown_r * math.sin(a), crown_z))
        line_cyl_bm(bm, p1, p2, 0.025, 6)
    bm_obj("KZ_Uyk", bm, pole, rroot)
    lathe("KZ_Dome", [(R + 0.12, wall_h - 0.02), (crown_r + 0.05, crown_z + 0.06)], 96, felt, (0, 0, 0.06), rroot)
    torus("KZ_Shanyrak", crown_r, 0.09, (0, 0, crown_z + 0.05), pole, rroot, seg=64, mseg=10)
    for i in range(3):  # crossed arched bars (kulduresh)
        for j, axis in enumerate((0, math.pi / 2)):
            off = (i - 1) * 0.28
            pts = []
            for k in range(9):
                t = k / 8 * 2 - 1
                L = math.sqrt(max(crown_r ** 2 - off ** 2, 0.01))
                x, y = t * L, off
                if j:
                    x, y = y, x
                pts.append((x, y, crown_z + 0.05 + 0.25 * (1 - t * t)))
            tube(f"KZ_Crossbar{i}{j}", pts, 0.035, pole, rroot)
    use_col("Rooms")
    # tus kiiz wall hangings
    tk = mat("tuskiiz", (0.55, 0.07, 0.06), 0.9, noise=0.1)
    tk_or = mat("tuskiiz_orn", (0.90, 0.75, 0.40), 0.8)
    for k, a in enumerate((math.radians(150), math.radians(30), math.radians(115), math.radians(65))):
        rr = R - 0.12
        hang = empty(f"KZ_TusKiiz{k}", (rr * math.cos(a), rr * math.sin(a), 1.05), (math.pi / 2, 0, a + math.pi / 2), parent=root)
        box(f"KZ_TK{k}_Cloth", (1.1, 1.2, 0.02), (0, 0, 0), tk, hang)
        box(f"KZ_TK{k}_Border", (1.15, 1.25, 0.012), (0, 0, 0.008), tk_or, hang)
        box(f"KZ_TK{k}_Inner", (1.0, 1.1, 0.012), (0, 0, -0.013), tk, hang)
        torus(f"KZ_TK{k}_Rosette", 0.25, 0.03, (0, 0, -0.025), tk_or, hang, rot=(0, 0, 0), seg=32, mseg=4)
        for j in range(4):
            aa = j * math.pi / 2 + math.pi / 4
            torus(f"KZ_TK{k}_Horn{j}", 0.1, 0.022, (0.33 * math.cos(aa), 0.38 * math.sin(aa), -0.025), tk_or, hang, seg=20, mseg=4,
                  angle=math.pi * 1.3, rot=(0, 0, aa))
    # chests (sandyk) along the wall
    chest = mat("sandyk", (0.45, 0.16, 0.06), 0.4, noise=0.15)
    metal = mat("sandyk_metal", (0.78, 0.7, 0.5), 0.35, metal=1.0)
    for k, a in enumerate((math.radians(195), math.radians(-15))):
        rr = R - 0.55
        c = empty(f"KZ_Chest{k}", (rr * math.cos(a), rr * math.sin(a), 0), (0, 0, a + math.pi / 2), parent=root)
        box(f"KZ_Chest{k}_Box", (1.0, 0.5, 0.55), (0, 0, 0.275), chest, c, bevel=0.01)
        box(f"KZ_Chest{k}_Band", (1.02, 0.52, 0.05), (0, 0, 0.42), metal, c)
        box(f"KZ_Chest{k}_Felt", (1.0, 0.5, 0.18), (0, 0, 0.64), red, c, bevel=0.04)

    exhibit_set("KZ", root, [
        dict(id="Dombra", kind="round", at=(0, 0.2), r=0.42, h=0.62, builder=I.dombra, title="DOMBRA", sub="Kazakhstan · 2-string lute",
             panel_at=(0.85, 0.5), panel_rot=0.25),
        dict(id="Kobyz", kind="vitrine", at=(-2.45, 0.9), size=(0.65, 0.55), base=0.75, glass=0.95, rot=math.radians(-40),
             builder=I.kobyz, title="KOBYZ", sub="bowed · 2 horsehair strings", panel_at=(-3.25, 0.15), panel_rot=-0.6),
        dict(id="Sybyzgy", kind="box", at=(2.45, 0.9), size=(0.85, 0.4, 0.9), rot=math.radians(40), builder=I.sybyzgy,
             title="SYBYZGY", sub="herder's flute", panel_at=(3.25, 0.15), panel_rot=0.6),
        dict(id="Korkyt", kind="floor", at=(0, 2.85), builder=I.korkyt_model, title="KORKYT ATA MEMORIAL", sub="model · singing pipes, 1980",
             panel_at=(1.35, 2.55), panel_rot=0.2),
    ])
    # light through the shanyrak
    sun = light("KZ_ShanyrakSun", "SPOT", (0.3, -0.3, 7.0), 2500, (1.0, 0.93, 0.8), spot=0.5, blend=0.2, size=0.3, parent=root)
    look_at(sun, (0, 0.2, 0.5))
    light("KZ_Fill", "POINT", (0, -1.0, 3.2), 300, (1.0, 0.8, 0.6), size=1.0, parent=root)
    light("KZ_FillBack", "POINT", (0, 2.2, 2.8), 150, (1.0, 0.8, 0.6), size=1.0, parent=root)
    glow = mat_glow_cone("beam_sun", (1.0, 0.92, 0.75), 1.0, 0.025)
    cyl("KZ_SunBeam", 0.85, 3.9, (0, 0.1, 2.75), glow, root, r2=0.8, seg=48, smooth=True, cap=False)
    kazakh_ornaments(root, R, wall_h, crown_z, crown_r, door_gap)


def kazakh_ornaments(root, R, wall_h, crown_z, crown_r, door_gap):
    """3D carved / cast ornaments made from the team's Kazakh ornament sheet (Blender/ornaments/motifs.json).
    Real decorations on the yurt's furniture and structure, no flat pictures."""
    gold = mat("orn_gold", (0.88, 0.66, 0.28), 0.3, metal=1.0)
    carved = mat("orn_carved", (0.62, 0.20, 0.08), 0.45, noise=0.1)
    felt_red = mat("orn_felt_red", (0.62, 0.08, 0.07), 0.9)
    g = empty("KZ_Ornaments", parent=root)
    # carved door: big motif on the lintel (both faces), stacked motifs on the posts
    y_door = -R * math.cos(door_gap)
    for side, yy, rz in (("In", y_door + 0.085, math.pi), ("Out", y_door - 0.085, 0.0)):
        ornament(f"KZ_Orn_DoorTop{side}", "Muiz_Square_A", 0.34, 0.015, gold, g, (0, yy, 2.1), (math.pi / 2, 0, rz))
        for sx in (-1, 1):
            a = -math.pi / 2 + sx * door_gap
            px, py = R * math.cos(a), R * math.sin(a) + (0.095 if side == "In" else -0.095)
            for k, z in enumerate((0.5, 1.0, 1.5)):
                ornament(f"KZ_Orn_Door{side}{sx}_{k}", "Endless_Knot", 0.14, 0.012, gold, g, (px, py, z), (math.pi / 2, 0, rz))
    # chests (sandyk): cast metal rosette on the front
    for k, a in enumerate((math.radians(195), math.radians(-15))):
        rr = R - 0.55 - 0.26
        ornament(f"KZ_Orn_Chest{k}", "Koshkar_Muiz_Rosette", 0.30, 0.012, gold, g,
                 (rr * math.cos(a), rr * math.sin(a), 0.24), (math.pi / 2, 0, a + math.pi / 2 + math.pi))
    # dombra plinth: four motifs around the drum-shaped base
    for k in range(4):
        a = k * math.pi / 2 - math.pi / 2
        ornament(f"KZ_Orn_Plinth{k}", "Muiz_Square_B", 0.22, 0.012, gold, g,
                 (0.43 * math.cos(a), 0.2 + 0.43 * math.sin(a), 0.33), (math.pi / 2, 0, a + math.pi / 2))
    # carved band where the roof poles meet the lattice (bel bau): shenber knots facing the centre
    n = 16
    for k in range(n):
        a = -math.pi / 2 + door_gap + 0.18 + (2 * math.pi - 2 * door_gap - 0.36) * k / (n - 1)
        rr = R - 0.06
        ornament(f"KZ_Orn_Band{k}", "Shenber_Knot", 0.32, 0.015, gold, g,
                 (rr * math.cos(a), rr * math.sin(a), wall_h - 0.05), (math.pi / 2, 0, a - math.pi / 2))
    # shanyrak: four cast pendants hanging on red cords + tassels
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        x, y = (crown_r - 0.12) * math.cos(a), (crown_r - 0.12) * math.sin(a)
        tube(f"KZ_Orn_Cord{k}", [(x, y, crown_z), (x, y, crown_z - 0.75)], 0.006, felt_red, g, smooth_curve=False)
        ornament(f"KZ_Orn_Pendant{k}", "Tumar_Rosette_Large", 0.24, 0.012, gold, g, (x, y, crown_z - 0.9), (math.pi / 2, 0, a + math.pi / 2))
        cyl(f"KZ_Orn_Tassel{k}", 0.03, 0.22, (x, y, crown_z - 1.13), felt_red, g, r2=0.008, seg=10)


# ---------------------------------------------------------------- KOREA hanok
def hanok_room(root):
    W, D, H = 9.0, 9.0, 4.2
    wood = mat("hanok_wood", (0.46, 0.27, 0.13), 0.55, noise=0.25, noise_scale=25)
    maru = mat("maru", (0.72, 0.50, 0.30), 0.35, noise=0.2, noise_scale=30, variation=0.12)
    plaster = mat("plaster", (0.92, 0.90, 0.84), 0.9)
    hanji = mat("hanji", (1.0, 0.96, 0.86), 0.9, emit=(1.0, 0.92, 0.78), emit_strength=0.9)
    green = mat("dancheong_green", (0.12, 0.45, 0.36), 0.6)
    dred = mat("dancheong_red", (0.66, 0.12, 0.08), 0.6)
    dblue = mat("dancheong_blue", (0.12, 0.25, 0.55), 0.6)
    dyel = mat("dancheong_yellow", (0.92, 0.72, 0.22), 0.6)
    stone = mat("hanok_stone", (0.55, 0.53, 0.5), 0.8, noise=0.2)

    # floor planks
    p = box("KR_Plank", (W, 0.25, 0.04), (0, -D / 2 + 0.125, -0.02), maru, root)
    array(p, 36, (0, 0.25, 0))
    # walls: columns + changsal doors with glowing hanji
    def wall(side, length, center, yaw, door_opening=False):
        g = empty(f"KR_Wall_{side}", center, (0, 0, yaw), parent=root)
        bays = 3
        bw = length / bays
        for i in range(bays + 1):
            x = -length / 2 + i * bw
            cyl(f"KR_{side}_Col{i}", 0.16, H, (x, 0, H / 2), wood, g, seg=24)
            cyl(f"KR_{side}_ColBase{i}", 0.26, 0.2, (x, 0, 0.1), stone, g, seg=8, smooth=False)
        for i in range(bays):
            x = -length / 2 + (i + 0.5) * bw
            if door_opening and i == 1:
                continue
            box(f"KR_{side}_Sill{i}", (bw - 0.3, 0.14, 0.35), (x, 0, 0.175), wood, g)
            box(f"KR_{side}_Hanji{i}", (bw - 0.32, 0.02, 2.2), (x, 0.03, 1.45), hanji, g)
            box(f"KR_{side}_DoorTop{i}", (bw - 0.3, 0.12, 0.1), (x, 0, 2.58), wood, g)
            # lattice over the paper
            v = box(f"KR_{side}_LatV{i}", (0.025, 0.04, 2.2), (x - (bw - 0.32) / 2 + 0.06, -0.005, 1.45), wood, g)
            array(v, int((bw - 0.32) / 0.12), (0.12, 0, 0))
            hz = box(f"KR_{side}_LatH{i}", (bw - 0.32, 0.04, 0.025), (x, -0.005, 0.40), wood, g)
            array(hz, 18, (0, 0, 0.12))
            box(f"KR_{side}_Mid{i}", (0.05, 0.08, 2.2), (x, -0.01, 1.45), wood, g)
            box(f"KR_{side}_Plaster{i}", (bw - 0.3, 0.1, 0.9), (x, 0.03, 3.1), plaster, g)
        # beam + dancheong band
        box(f"KR_{side}_Beam", (length + 0.4, 0.3, 0.35), (0, 0, H - 0.6), green, g)
        b = box(f"KR_{side}_DanRed", (0.12, 0.31, 0.25), (-length / 2 + 0.2, 0, H - 0.6), dred, g)
        array(b, int(length / 0.45), (0.45, 0, 0))
        b2 = box(f"KR_{side}_DanBlue", (0.06, 0.315, 0.12), (-length / 2 + 0.36, 0, H - 0.6), dblue, g)
        array(b2, int(length / 0.45), (0.45, 0, 0))
        b3 = box(f"KR_{side}_DanYel", (0.03, 0.32, 0.30), (-length / 2 + 0.29, 0, H - 0.6), dyel, g)
        array(b3, int(length / 0.45), (0.45, 0, 0))
        box(f"KR_{side}_TopBeam", (length + 0.4, 0.34, 0.25), (0, 0, H - 0.25), wood, g)
    wall("Back", W, (0, D / 2, 0), math.pi)
    wall("Left", D, (-W / 2, 0, 0), -math.pi / 2)
    wall("Right", D, (W / 2, 0, 0), math.pi / 2)
    wall("Front", W, (0, -D / 2, 0), 0, door_opening=True)

    use_col("Roof_KR", bpy.data.collections["Rooms"])
    rroot = empty("KR_RoofRoot", parent=root)
    box("KR_Ceiling", (W + 0.4, D + 0.4, 0.1), (0, 0, H + 0.3), green, rroot)
    r = cyl("KR_Rafter", 0.08, D + 0.4, (-W / 2 + 0.3, 0, H + 0.15), wood, rroot, rot=(math.pi / 2, 0, 0), seg=12)
    array(r, 15, (0.6, 0, 0)) if False else None
    for i in range(15):
        cyl(f"KR_Rafter{i}", 0.08, D + 0.4, (-W / 2 + 0.3 + i * 0.6, 0, H + 0.15), wood, rroot, rot=(math.pi / 2, 0, 0), seg=12)
    bpy.data.objects.remove(r)
    use_col("Rooms")

    exhibit_set("KR", root, [
        # Korea exhibit list from the team's Notion (Dec 2026): eunggo = hero (rhythm), geomungo + haegeum = exhibits
        dict(id="Eunggo", kind="floor", at=(0, -0.3), builder=I.eunggo, title="EUNGGO",
             sub="Korea · court drum, 1116", panel_at=(1.25, -0.6), panel_rot=0.25),
        dict(id="Geomungo", kind="box", at=(-2.75, 0.6), size=(1.9, 0.6, 0.45), rot=math.radians(-75), builder=I.geomungo,
             title="GEOMUNGO", sub="6-string fretted zither", panel_at=(-3.45, -0.6), panel_rot=-0.5),
        dict(id="Haegeum", kind="vitrine", at=(2.75, 0.6), size=(0.6, 0.5), base=0.75, glass=0.85, rot=math.radians(75),
             builder=I.haegeum, title="HAEGEUM", sub="2-string fiddle", panel_at=(3.45, -0.6), panel_rot=0.5, obj_rot=math.radians(-75)),
        dict(id="Bell", kind="floor", at=(0, 2.7), builder=I.seongdeok_bell, title="DIVINE BELL OF KING SEONGDEOK",
             sub="replica · cast 771 CE", panel_at=(-2.0, 2.35), panel_rot=-0.25),
    ])
    for i, (x, y) in enumerate(((-2.2, -2), (2.2, -2), (-2.2, 2), (2.2, 2))):
        light(f"KR_Ceil{i}", "AREA", (x, y, H - 0.1), 100, (1.0, 0.88, 0.72), rot=(0, 0, 0), size=1.6, parent=root)
    sp = light("KR_Spot", "SPOT", (0.0, -1.6, H - 0.2), 400, (1, 0.88, 0.7), spot=0.45, blend=0.5, size=0.1, parent=root)
    look_at(sp, (0, -0.3, 1.05))
    sp2 = light("KR_SpotBell", "SPOT", (0.0, 0.9, H - 0.2), 500, (1, 0.88, 0.7), spot=0.7, blend=0.5, size=0.1, parent=root)
    look_at(sp2, (0, 2.7, 1.3))


# ---------------------------------------------------------------- VIETNAM communal house
def viet_room(root):
    W, D, H = 9.0, 9.0, 4.4
    lacquer = mat("viet_lacquer", (0.42, 0.05, 0.04), 0.3, coat=0.5, noise=0.08)
    col_mat = mat("viet_column", (0.14, 0.06, 0.035), 0.35, coat=0.3, noise=0.15)
    gold = mat("gold", (0.85, 0.62, 0.25), 0.3, metal=1.0)
    tiles = mat_tiles("terracotta", (0.66, 0.30, 0.17), (0.58, 0.25, 0.14), (0.35, 0.22, 0.15), scale=1.25)
    bamboo = mat("blind", (0.80, 0.62, 0.35), 0.6, variation=0.1)
    water = mat("water", (0.06, 0.16, 0.14), 0.05)
    pad = mat("lilypad", (0.18, 0.42, 0.16), 0.6)
    pink = mat("lotus", (0.95, 0.55, 0.65), 0.6)
    stone = mat("viet_stone", (0.45, 0.43, 0.40), 0.8, noise=0.2)
    lantern = mat("lantern", (0.75, 0.10, 0.06), 0.6, emit=(1.0, 0.45, 0.2), emit_strength=0.5)

    f = box("VN_Floor", (W, D, 0.04), (0, 0, -0.02), tiles, root)
    # walls
    for side, (cx, cy, yaw, Lw) in {"Back": (0, D / 2, 0, W), "Left": (-W / 2, 0, math.pi / 2, D), "Right": (W / 2, 0, math.pi / 2, D)}.items():
        g = empty(f"VN_Wall_{side}", (cx, cy, 0), (0, 0, yaw), parent=root)
        box(f"VN_{side}_Wall", (Lw, 0.15, H), (0, 0.075 * (1 if side != "Left" else -1) * (1 if side != "Right" else -1), H / 2), lacquer, g)
        for j, z in enumerate((0.15, 2.9, 3.1)):
            box(f"VN_{side}_Trim{j}", (Lw, 0.17, 0.04 if j else 0.3), (0, 0, z), gold if j else col_mat, g)
    # front wall with central opening
    for sx in (-1, 1):
        box(f"VN_Front{sx}", (3.0, 0.15, H), (sx * 3.0, -D / 2, H / 2), lacquer, root)
    box("VN_FrontTop", (3.0, 0.15, H - 2.8), (0, -D / 2, 2.8 + (H - 2.8) / 2), lacquer, root)
    # columns
    for i, (x, y) in enumerate(((-3.3, -2.8), (3.3, -2.8), (-3.3, 1.2), (3.3, 1.2), (-1.6, 3.0), (1.6, 3.0))):
        cyl(f"VN_Col{i}", 0.17, H, (x, y, H / 2), col_mat, root, seg=24)
        cyl(f"VN_ColBase{i}", 0.27, 0.18, (x, y, 0.09), stone, root, seg=12)
        torus(f"VN_ColRing{i}", 0.175, 0.02, (x, y, 2.2), gold, root, seg=32, mseg=6)
    # bamboo blinds on side walls
    for k, x in enumerate((-W / 2 + 0.1, W / 2 - 0.1)):
        for j, y0 in enumerate((-2.5, 0.0)):
            b = cyl(f"VN_Blind{k}{j}", 0.008, 2.0, (x, y0, 1.85), bamboo, root, seg=6)
            array(b, 110, (0, 0.019, 0))
            box(f"VN_BlindTop{k}{j}", (0.06, 2.15, 0.06), (x, y0 + 1.04, 2.88), col_mat, root)
    # back backdrop for the drum
    box("VN_Backdrop", (3.0, 0.05, 2.8), (0, D / 2 - 0.12, 1.9), mat("backdrop_red", (0.55, 0.06, 0.05), 0.5), root)
    box("VN_BackdropFrame", (3.15, 0.04, 2.95), (0, D / 2 - 0.1, 1.9), gold, root)
    # lotus pond strip along the right wall
    box("VN_PondEdge", (0.9, 5.0, 0.3), (W / 2 - 0.6, 0.2, 0.15), stone, root)
    box("VN_Water", (0.75, 4.85, 0.02), (W / 2 - 0.6, 0.2, 0.29), water, root)
    random.seed(4)
    for i in range(12):
        y = -2.0 + i * 0.38 + random.uniform(-0.1, 0.1)
        x = W / 2 - 0.6 + random.uniform(-0.2, 0.2)
        cyl(f"VN_Pad{i}", random.uniform(0.09, 0.15), 0.01, (x, y, 0.305), pad, root, seg=20)
        if i % 3 == 0:
            for pk in range(6):
                a = pk * math.pi / 3
                cyl(f"VN_Lotus{i}_{pk}", 0.035, 0.12, (x + 0.03 * math.cos(a), y + 0.03 * math.sin(a), 0.38), pink, root,
                    rot=(0.5 * math.sin(a), -0.5 * math.cos(a), 0), r2=0.005, seg=8)
    # ceiling (roof collection)
    use_col("Roof_VN", bpy.data.collections["Rooms"])
    rroot = empty("VN_RoofRoot", parent=root)
    box("VN_Ceiling", (W, D, 0.1), (0, 0, H + 0.05), col_mat, rroot)
    for i in range(5):
        box(f"VN_Beam{i}", (W, 0.22, 0.3), (0, -3.6 + i * 1.8, H - 0.15), col_mat, rroot)
    use_col("Rooms")
    for i, (x, y) in enumerate(((-2.2, -1.5), (2.2, -1.5), (-1.2, 1.8), (1.2, 1.8))):
        cyl(f"VN_Lantern{i}", 0.17, 0.45, (x, y, 3.2), lantern, root, seg=12)
        cyl(f"VN_LanternCord{i}", 0.006, 1.0, (x, y, 3.92), col_mat, root, seg=6)
        light(f"VN_LanternLight{i}", "POINT", (x, y, 3.0), 90, (1.0, 0.55, 0.3), size=0.2, parent=root)

    def stand(name, parent, loc, rot):
        g = empty(name, loc, (0, 0, rot), parent=parent)
        box(name + "_Top", (1.25, 0.42, 0.06), (0, 0, 0.72), col_mat, g, bevel=0.01)
        box(name + "_Apron", (1.15, 0.36, 0.12), (0, 0, 0.63), col_mat, g)
        box(name + "_Gold", (1.0, 0.37, 0.03), (0, 0, 0.62), gold, g)
        for sx in (-1, 1):
            for sy in (-1, 1):
                box(f"{name}_Leg{sx}{sy}", (0.06, 0.06, 0.62), (sx * 0.52, sy * 0.15, 0.31), col_mat, g)
        return g

    exhibit_set("VN", root, [
        dict(id="DanBau", kind="box", at=(0, -0.6), size=(1.35, 0.55, 0.65), builder=I.dan_bau, title="ĐÀN BẦU",
             sub="Vietnam · monochord", panel_at=(1.15, -0.25), panel_rot=0.25),
        # Vietnam list from the team's Notion: dan bau, dan tranh, dan nguyet, dan nhi, Dong Son drum
        dict(id="DanNguyet", kind="box", at=(2.6, 0.6), size=(0.6, 0.45, 0.4), rot=math.radians(50),
             builder=I.slot("VN_DanNguyet"), title="ĐÀN NGUYỆT", sub="moon lute", panel_at=(3.3, -0.45), panel_rot=0.5),
        dict(id="DanNhi", kind="box", at=(-2.7, 2.3), size=(0.55, 0.45, 0.4), rot=math.radians(-40),
             builder=I.slot("VN_DanNhi"), title="ĐÀN NHỊ", sub="two-string fiddle", panel_at=(-3.35, 1.45), panel_rot=-0.6),
        dict(id="Drum", kind="box", at=(0, 3.0), size=(1.5, 1.5, 0.75), builder=I.dong_son_drum, title="ĐÔNG SƠN BRONZE DRUM",
             sub="Bronze Age · c. 2,000+ years old", panel_at=(-1.45, 2.6), panel_rot=-0.3),
    ])
    st = stand("VN_TranhStand", root, (-2.6, 0.7, 0), math.radians(-25))
    dt = I.dan_tranh(loc=(0, 0, 0.75))
    dt.parent = st
    info_panel("VN_DanTranh_Panel", "ĐÀN TRANH", "16-string zither", root, (-3.3, -0.45), (0, 0, -0.5))
    for i, (x, y) in enumerate(((-2, -2), (2, -2), (-2, 2), (2, 2))):
        light(f"VN_Ceil{i}", "AREA", (x, y, H - 0.4), 110, (1.0, 0.85, 0.65), size=1.5, parent=root)
    sp = light("VN_Spot", "SPOT", (0, -2.0, H - 0.3), 400, (1, 0.88, 0.7), spot=0.45, blend=0.5, size=0.1, parent=root)
    look_at(sp, (0, -0.6, 0.7))
    sp2 = light("VN_SpotDrum", "SPOT", (0, 1.0, H - 0.3), 500, (1, 0.85, 0.65), spot=0.5, blend=0.5, size=0.1, parent=root)
    look_at(sp2, (0, 3.0, 1.1))


# ---------------------------------------------------------------- HALL, STAGE, FOYER, CORRIDORS
def hall(root, with_instruments=True):
    R, H = 7.0, 5.0
    floor = mat("hall_floor", (0.16, 0.15, 0.15), 0.18, noise=0.1, noise_scale=3)
    inlay = mat("hall_inlay", (0.7, 0.55, 0.3), 0.3, metal=0.8)
    wallm = mat("hall_wall", (0.52, 0.48, 0.44), 0.8, noise=0.05)
    stage_wood = mat("stage_wood", (0.28, 0.16, 0.09), 0.35, noise=0.2, noise_scale=20)
    edge_glow = mat("stage_glow", (1, 0.7, 0.35), 0.5, emit=(1.0, 0.62, 0.3), emit_strength=8)
    bench = mat("bench", (0.42, 0.26, 0.14), 0.5, noise=0.2)
    cyl("Hall_Floor", R + 0.2, 0.06, (0, 0, -0.03), floor, root, seg=128)
    for i, r in enumerate((3.4, 5.5)):
        torus(f"Hall_Inlay{i}", r, 0.03, (0, 0, 0.0), inlay, root, seg=128, mseg=4)
    # wall arcs with 4 openings (N, E, S, W) of 3 m
    gap = math.asin(1.6 / R)
    for k in range(4):
        start = k * math.pi / 2 + gap
        lathe(f"Hall_Wall{k}", [(R, 0), (R, H), (R + 0.3, H), (R + 0.3, 0), (R, 0)], 40, wallm, (0, 0, 0), root, smooth=False,
              angle=math.pi / 2 - 2 * gap, rot=(0, 0, start))
    # archway frames with room colours
    arch_cols = {"N": PAD_COLORS["KR"], "W": PAD_COLORS["KZ"], "E": PAD_COLORS["VN"], "S": (1, 0.85, 0.6)}
    for key, ang in (("E", 0), ("N", math.pi / 2), ("W", math.pi), ("S", -math.pi / 2)):
        cm = mat(f"arch_{key}", (0.2, 0.2, 0.2), 0.5, emit=arch_cols[key], emit_strength=5)
        g = empty(f"Hall_Arch_{key}", (R * math.cos(ang), R * math.sin(ang), 0), (0, 0, ang + math.pi / 2), parent=root)
        for sx in (-1, 1):
            box(f"Hall_Arch_{key}_Post{sx}", (0.25, 0.45, 3.4), (sx * 1.65, 0, 1.7), wallm, g)
            box(f"Hall_Arch_{key}_Strip{sx}", (0.04, 0.47, 3.2), (sx * 1.52, 0, 1.7), cm, g)
        box(f"Hall_Arch_{key}_Top", (3.55, 0.45, 0.35), (0, 0, 3.5), wallm, g)
        box(f"Hall_Arch_{key}_TopStrip", (3.0, 0.47, 0.04), (0, 0, 3.32), cm, g)
    # stage + pads
    cyl("Stage_Base", 2.6, 0.32, (0, 0, 0.16), stage_wood, root, seg=96)
    torus("Stage_Edge", 2.6, 0.02, (0, 0, 0.05), edge_glow, root, seg=96, mseg=6)
    cyl("Stage_Step", 2.8, 0.12, (0, 0, 0.06), stage_wood, root, seg=96)
    pads = {"KR": (-1.35, 0.35), "KZ": (0.0, 0.75), "VN": (1.35, 0.35)}
    for key, (x, y) in pads.items():
        c = PAD_COLORS[key]
        pm = mat(f"pad_{key}", (0.12, 0.12, 0.12), 0.4)
        gm = mat(f"padglow_{key}", c, 0.5, emit=c, emit_strength=10)
        cyl(f"Pad_{key}", 0.55, 0.12, (x, y, 0.38), pm, root, seg=64)
        torus(f"Pad_{key}_Ring", 0.55, 0.018, (x, y, 0.44), gm, root, seg=64, mseg=6)
        sp = light(f"Pad_{key}_Spot", "SPOT", (x, y - 0.3, 6.0), 900, c, spot=0.32, blend=0.4, size=0.08, parent=root)
        look_at(sp, (x, y, 0.4))
        cyl(f"Pad_{key}_Beam", 0.62, 5.5, (x, y, 3.2), mat_glow_cone(f"beam_{key}", c, 1.5, 0.03), root, r2=0.06, seg=48, cap=False)
    if with_instruments:
        d = I.dombra("Stage_Dombra", (0.0, 0.75, 0.44))
        j = I.eunggo_drum("Stage_Eunggo", (-1.35, 0.35, 0.44 + 0.24), (0, 0, 0.35))
        b = I.dan_bau("Stage_DanBau", (1.35, 0.35, 0.44), (0, 0, -0.35))
        prev = empty("Stage_FinalePreview", parent=root)  # finale-state copies; hidden in Unity, the real heroes get carried here
        for o in (d, j, b):
            o.parent = prev
    for k, (x, y, a) in enumerate(((-3.6, -3.2, 0.7), (3.6, -3.2, -0.7))):
        g = empty(f"Hall_Bench{k}", (x, y, 0), (0, 0, a), parent=root)
        box(f"Hall_Bench{k}_Seat", (1.8, 0.45, 0.08), (0, 0, 0.45), bench, g, bevel=0.01)
        for sx in (-1, 1):
            box(f"Hall_Bench{k}_Leg{sx}", (0.08, 0.4, 0.42), (sx * 0.75, 0, 0.21), bench, g)
    use_col("Roof_Hall", bpy.data.collections["Rooms"])
    rroot = empty("Hall_RoofRoot", parent=root)
    cyl("Hall_Ceiling", R + 0.3, 0.15, (0, 0, H + 0.075), mat("hall_ceiling", (0.08, 0.08, 0.09), 0.8), rroot, seg=96)
    use_col("Rooms")
    light("Hall_Ambient", "AREA", (0, -3.5, H - 0.2), 600, (1.0, 0.85, 0.7), size=4, parent=root)


def corridor(name, root_loc, yaw, length=2.2, width=3.0, H=3.4):
    root = empty(name, root_loc, (0, 0, yaw))
    fl = mat("hall_floor", (0.16, 0.15, 0.15), 0.18)
    wl = mat("hall_wall", (0.30, 0.27, 0.25), 0.8)
    box(name + "_Floor", (width + 0.4, length, 0.06), (0, 0, -0.03), fl, root)
    for sx in (-1, 1):
        box(name + f"_Wall{sx}", (0.2, length, H), (sx * (width / 2 + 0.1), 0, H / 2), wl, root)
    use_col("Roof_Hall", bpy.data.collections["Rooms"])
    box(name + "_Ceil", (width + 0.4, length, 0.1), (0, 0, H + 0.05), wl, root)
    use_col("Rooms")
    return root


def foyer(root):
    W, D, H = 6.0, 5.0, 3.6
    wl = mat("foyer_wall", (0.88, 0.86, 0.82), 0.85)
    fl = mat("hall_floor", (0.16, 0.15, 0.15), 0.18)
    tm = mat("title_text", (0.1, 0.1, 0.1), 0.5)
    box("Foyer_Floor", (W, D, 0.06), (0, 0, -0.03), fl, root)
    box("Foyer_Back", (W, 0.2, H), (0, -D / 2, H / 2), wl, root)
    for sx in (-1, 1):
        box(f"Foyer_Side{sx}", (0.2, D, H), (sx * W / 2, 0, H / 2), wl, root)
        box(f"Foyer_Front{sx}", (1.4, 0.2, H), (sx * 2.3, D / 2, H / 2), wl, root)
    # title on the left side wall, facing +X
    text("Foyer_Title", "MUSIC WITHOUT BORDERS", 0.32, (-W / 2 + 0.12, 0.0, 2.3), (math.pi / 2, 0, -math.pi / 2), tm, root, bold=True)
    text("Foyer_Sub", "Explore different cultures. Bring their sounds together.", 0.12, (-W / 2 + 0.12, 0.0, 1.85),
         (math.pi / 2, 0, -math.pi / 2), tm, root)
    for i, key in enumerate(("KZ", "KR", "VN")):
        c = PAD_COLORS[key]
        cyl(f"Foyer_Dot{key}", 0.12, 0.03, (-W / 2 + 0.12, -0.6 + i * 0.6, 1.3), mat(f"dot_{key}", c, 0.5, emit=c, emit_strength=4), root,
            rot=(0, math.pi / 2, 0), seg=32)
    use_col("Roof_Hall", bpy.data.collections["Rooms"])
    box("Foyer_Ceil", (W, D, 0.1), (0, 0, H + 0.05), wl, root)
    use_col("Rooms")
    light("Foyer_Light", "AREA", (0, 0, H - 0.1), 250, (1, 0.95, 0.88), size=3, parent=root)
