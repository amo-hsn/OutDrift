"""OutDrift - renders the ringed planet used on the Main Menu as a transparent PNG.
A pale lavender-grey gas giant with soft bands and a thin ring, lit from the
upper right so its edge glows like the menu reference.
Run: blender -b --factory-startup -P Tools/Blender/render_planet.py -- <out.png> [size]"""
import bpy
import math
import os
import sys
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from nr_lib import hex_to_rgb, clear_scene, sphere, torus

args = sys.argv[sys.argv.index("--") + 1:]
out = args[0]
size = int(args[1]) if len(args) > 1 else 1024

clear_scene()
sc = bpy.context.scene


def rgba(h):
    return hex_to_rgb(h) + [1]


# Planet with soft bands.
pm = bpy.data.materials.new("Planet")
pm.use_nodes = True
nt = pm.node_tree
bsdf = nt.nodes["Principled BSDF"]
tc = nt.nodes.new("ShaderNodeTexCoord")
wave = nt.nodes.new("ShaderNodeTexWave")
wave.bands_direction = "Z"
wave.inputs["Scale"].default_value = 0.7
wave.inputs["Distortion"].default_value = 2.5
wave.inputs["Detail"].default_value = 4
nt.links.new(tc.outputs["Object"], wave.inputs["Vector"])
ramp = nt.nodes.new("ShaderNodeValToRGB")
e = ramp.color_ramp.elements
e[0].position, e[0].color = 0.0, rgba("8A839E")
e[1].position, e[1].color = 1.0, rgba("BDB6CB")
mid = e.new(0.55)
mid.color = rgba("8E86A3")
nt.links.new(wave.outputs["Fac"], ramp.inputs["Fac"])
nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.85
bsdf.inputs["Coat Weight"].default_value = 0.2
planet = sphere("Planet", 1.0, None, None, (0, 0, 0), segs=128, rings=64)
planet.data.materials.append(pm)

# Ring: soft bands of transparency.
rm = bpy.data.materials.new("Ring")
rm.use_nodes = True
rn = rm.node_tree
rn.nodes.clear()
rtc = rn.nodes.new("ShaderNodeTexCoord")
ln = rn.nodes.new("ShaderNodeVectorMath")
ln.operation = "LENGTH"
rn.links.new(rtc.outputs["Object"], ln.inputs[0])
mr = rn.nodes.new("ShaderNodeMapRange")
mr.inputs["From Min"].default_value = 1.35
mr.inputs["From Max"].default_value = 2.25
rn.links.new(ln.outputs["Value"], mr.inputs["Value"])
rr = rn.nodes.new("ShaderNodeValToRGB")
re_ = rr.color_ramp.elements
re_[0].position, re_[0].color = 0.0, (0, 0, 0, 1)
re_[1].position, re_[1].color = 1.0, (0, 0, 0, 1)
for pos, v in ((0.08, 0.5), (0.3, 0.8), (0.45, 0.15), (0.55, 0.9), (0.8, 0.55), (0.95, 0.05)):
    el = re_.new(pos)
    el.color = (v, v, v, 1)
rn.links.new(mr.outputs["Result"], rr.inputs["Fac"])
sepc = rn.nodes.new("ShaderNodeSeparateColor")
rn.links.new(rr.outputs["Color"], sepc.inputs[0])
diff = rn.nodes.new("ShaderNodeBsdfDiffuse")
diff.inputs["Color"].default_value = rgba("D4CDE0")
tr = rn.nodes.new("ShaderNodeBsdfTransparent")
mix = rn.nodes.new("ShaderNodeMixShader")
rn.links.new(sepc.outputs[0], mix.inputs[0])
rn.links.new(tr.outputs[0], mix.inputs[1])
rn.links.new(diff.outputs[0], mix.inputs[2])
outn = rn.nodes.new("ShaderNodeOutputMaterial")
rn.links.new(mix.outputs[0], outn.inputs["Surface"])
ring = torus("Ring", 1.8, 0.45, None, None, (0, 0, 0), (0, 0, 0), major_segs=160, minor_segs=4, flat=0.01)
ring.data.materials.append(rm)
tilt = (math.radians(13), math.radians(-17), 0)
ring.rotation_euler = tilt
planet.rotation_euler = tilt

# Lighting: key from the upper right, faint violet fill.
def sun(name, d, energy, colour):
    ld = bpy.data.lights.new(name, "SUN")
    ld.energy = energy
    ld.color = hex_to_rgb(colour)
    ob = bpy.data.objects.new(name, ld)
    sc.collection.objects.link(ob)
    ob.rotation_euler = Vector(d).to_track_quat("-Z", "Y").to_euler()

sun("Key", (-0.8, 0.6, -0.4), 4.0, "FFF4EE")
sun("Fill", (0.6, 0.4, 0.3), 0.4, "A58CFF")

world = bpy.data.worlds.new("World")
sc.world = world
world.color = (0.02, 0.02, 0.04)

cd = bpy.data.cameras.new("Cam")
cd.type = "ORTHO"
cd.ortho_scale = 4.9
cam = bpy.data.objects.new("Cam", cd)
sc.collection.objects.link(cam)
cam.location = (0, -10, 0)
cam.rotation_euler = (math.radians(90), 0, 0)
sc.camera = cam

sc.render.engine = "CYCLES"
sc.cycles.samples = 64
sc.cycles.use_denoising = True
sc.render.film_transparent = True
sc.render.resolution_x = size
sc.render.resolution_y = size
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.file_format = "PNG"
sc.render.image_settings.color_mode = "RGBA"
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print("PLANET", out)
