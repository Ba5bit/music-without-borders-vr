"""Render a 3/4 studio thumbnail of every exhibit. Usage: python3 thumbs.py -- <outdir> <size> <samples> [names...]"""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy
from mathutils import Vector
import lib
from lib import *
import instruments as I

args = sys.argv[sys.argv.index("--") + 1:]
out, size, spp = args[0], int(args[1]), int(args[2])
names = args[3:] or list(I.BUILDERS)
os.makedirs(out, exist_ok=True)


def setup_render(scene):
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = spp
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 6
    scene.cycles.glossy_bounces = 3
    scene.cycles.transmission_bounces = 6
    scene.cycles.caustics_reflective = False
    scene.cycles.caustics_refractive = False
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"


def bbox_of(root):
    dg = bpy.context.evaluated_depsgraph_get()
    mn = Vector((1e9,) * 3)
    mx = Vector((-1e9,) * 3)
    objs = [root] + list(root.children_recursive)
    for o in objs:
        if o.type in ("MESH", "CURVE", "FONT"):
            ev = o.evaluated_get(dg)
            me = ev.to_mesh()
            for v in me.vertices:
                w = ev.matrix_world @ v.co
                mn = Vector(map(min, mn, w))
                mx = Vector(map(max, mx, w))
            ev.to_mesh_clear()
    return mn, mx


for name in names:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    lib.MATS.clear(); lib._fonts.clear()
    scene = bpy.context.scene
    setup_render(scene)
    scene.render.resolution_x = size
    scene.render.resolution_y = size
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("w"); scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.82, 0.82, 0.84, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    use_col("Asset")
    root = I.BUILDERS[name]()
    bpy.context.view_layer.update()
    mn, mx = bbox_of(root)
    c = (mn + mx) / 2
    ext = (mx - mn)
    rad = ext.length / 2
    use_col("Studio")
    box("floor", (40, 40, 0.01), (0, 0, mn.z - 0.006), mat("floor", (0.8, 0.8, 0.82), 0.7))
    d = rad * 2.6
    cam = camera("cam", (c.x + d * 0.55, c.y - d * 0.83, c.z + d * 0.42), c, lens=50)
    scene.camera = cam
    light("key", "AREA", (c.x - d * 0.6, c.y - d * 0.6, c.z + d * 0.9), 120 * rad * rad + 30, size=d * 0.6)
    look_at(bpy.data.objects["key"], c)
    light("rim", "AREA", (c.x + d * 0.5, c.y + d * 0.8, c.z + d * 0.6), 80 * rad * rad + 20, size=d * 0.5)
    look_at(bpy.data.objects["rim"], c)
    scene.render.filepath = os.path.join(out, f"{name}.png")
    bpy.ops.render.render(write_still=True)
    print("DONE", name, tuple(round(v, 2) for v in ext))
