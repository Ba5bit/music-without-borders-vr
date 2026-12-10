"""Assemble the whole museum and save museum.blend. Usage: python3 build.py -- <out.blend>"""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy
from mathutils import Vector
import lib
from lib import *
import rooms as RM

out = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"

world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.055, 0.065, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 1.0

rooms_col = use_col("Rooms")

HALL_R, COR, ROOM_HALF = 7.0, 2.2, 4.5
OFF = HALL_R + COR + ROOM_HALF  # 13.7

hall_root = empty("Hall")
RM.hall(hall_root)

kz = empty("Room_Kazakhstan", (-OFF, 0, 0), (0, 0, math.pi / 2))
RM.yurt_room(kz)
kr = empty("Room_Korea", (0, OFF, 0), (0, 0, 0))
RM.hanok_room(kr)
vn = empty("Room_Vietnam", (OFF, 0, 0), (0, 0, -math.pi / 2))
RM.viet_room(vn)
fy = empty("Foyer", (0, -(HALL_R + COR + 2.5), 0))
RM.foyer(fy)
mid = HALL_R + COR / 2
RM.corridor("Corridor_N", (0, mid, 0), 0)
RM.corridor("Corridor_S", (0, -mid, 0), 0)
RM.corridor("Corridor_W", (-mid, 0, 0), math.pi / 2)
RM.corridor("Corridor_E", (mid, 0, 0), math.pi / 2)

# team's downloaded instrument models replace the block-outs (skipped if Blender/models is empty)
import real_models
real_models.install_all()

# overview-only lighting
ov = use_col("OverviewLights")
s = light("Overview_Sun", "SUN", (0, 0, 30), 3.0, (1.0, 0.95, 0.88), rot=(math.radians(40), 0, math.radians(35)))
s.data.angle = math.radians(8)
use_col("Rooms")

bpy.context.view_layer.update()


def W(root, p):
    return tuple(root.matrix_world @ Vector(p))


# cameras (scene collection)
camera("CAM_Overview", (15, -21, 27), (0, 1.0, -1.5), lens=29)
camera("CAM_Kazakhstan", W(kz, (0.3, -3.0, 1.6)), W(kz, (0, 1.4, 1.05)), lens=18)
camera("CAM_Korea", W(kr, (0.2, -3.4, 1.65)), W(kr, (0, 1.5, 1.1)), lens=18)
camera("CAM_Vietnam", W(vn, (0.2, -3.4, 1.65)), W(vn, (0, 1.5, 1.0)), lens=18)
camera("CAM_Stage", (0, -3.3, 2.05), (0, 0.55, 0.85), lens=24)

for _f in bpy.data.fonts:
    if _f.filepath and _f.filepath != "<builtin>" and not _f.packed_file:
        try:
            _f.filepath = bpy.path.abspath(_f.filepath)
            _f.pack()
        except RuntimeError as e:
            print("font not packed:", _f.name, e)  # keep panel text when the .blend is moved to another computer
bpy.ops.wm.save_as_mainfile(filepath=out)
print("SAVED", out, len(bpy.data.objects), "objects")
