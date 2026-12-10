"""Render one shot from museum.blend. Usage: python3 render.py -- <blend> <shot> <out.png> <width> <height> <samples>"""
import sys, bpy

a = sys.argv[sys.argv.index("--") + 1:]
blend, shot, out, w, h, spp = a[0], a[1], a[2], int(a[3]), int(a[4]), int(a[5])
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
sc.cycles.samples = spp
sc.cycles.use_adaptive_sampling = True
sc.cycles.adaptive_threshold = 0.02
sc.cycles.use_denoising = True
sc.cycles.max_bounces = 5
sc.cycles.diffuse_bounces = 3
sc.cycles.glossy_bounces = 2
sc.cycles.transmission_bounces = 6
sc.cycles.transparent_max_bounces = 8
sc.cycles.caustics_reflective = False
sc.cycles.caustics_refractive = False
sc.cycles.blur_glossy = 1.0
sc.view_settings.view_transform = "AgX"
sc.view_settings.look = "AgX - Medium High Contrast"
sc.render.resolution_x, sc.render.resolution_y = w, h
sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = "PNG"

overview = shot == "Overview"
vl = bpy.context.view_layer


def set_excl(name, excl):
    def walk(lc):
        if lc.name == name:
            lc.exclude = excl
        for c in lc.children:
            walk(c)
    walk(vl.layer_collection)


for c in bpy.data.collections:
    if c.name.startswith("Roof_"):
        set_excl(c.name, overview)
set_excl("OverviewLights", not overview)
if overview:
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.6, 0.68, 1)
    sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0.8
    sc.view_settings.exposure = 0.0
else:
    sc.view_settings.exposure = float(a[6]) if len(a) > 6 else 0.0
sc.camera = bpy.data.objects["CAM_" + shot]
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print("RENDERED", shot, out)
