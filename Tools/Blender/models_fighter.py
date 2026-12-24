"""The player fighter, rebuilt from the turnaround sheets in Tools/Blender/Concepts:
  ship-pink.jpg   -> Player Ship (Endless Run and main menu)
  ship-green.jpg  -> Duel Ship Green (Versus Player 1)
  ship-orange.jpg -> Duel Ship Orange (Versus Player 2, with landing skids and two pods per wing)

One hull for all three (same features on every sheet); each variant changes the accent colour,
canopy tint, small lights, pod count and landing gear. Parts carry procedural "real metal"
materials (painted gunmetal with panel seams, worn edges, scratches and grime) that
build_fighter.py bakes into 2K textures.

Front = Blender -Y (Unity +Z). Size ~6.6 m long, ~6.2 m span, like the old ship, so the
shield bubble and hit sphere still fit. Markers keep the names OutDriftBuilder looks up:
Muzzle Nose, Muzzle Left, Muzzle Right and the "... Flame" engine points."""
import math
import bpy
from mathutils import Vector
from nr_lib import root, marker, loft, slab, box, cyl, sphere, torus, place, mirror_x, pair, _finish

VARIANTS = {
    "Player Ship":      dict(accent="F472B6", canopy="1E3C5C", light="7FD3FF", pods=1, gear=False),
    "Duel Ship Green":  dict(accent="3DDC6A", canopy="1F4A34", light="3DDC6A", pods=1, gear=False),
    "Duel Ship Orange": dict(accent="FF8A3D", canopy="5A3414", light="7FD3FF", pods=2, gear=True),
}


# ------------------------------------------------------------------ materials (procedural metal)
def _lin(h):
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return out + [1.0]


class Mat:
    """A material whose base colour, metallic, roughness, emission and normal are exposed as sockets,
    so the baker can route each one to the output in turn."""

    def __init__(self, name, base, metal, rough, seams=0.0, wear=0.0, emit=None, emit_strength=0.0, bevel=0.012):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        nt = m.node_tree
        for n in list(nt.nodes):
            nt.nodes.remove(n)
        N, L = nt.nodes.new, nt.links.new
        self.mat, self.nt = m, nt
        out = N("ShaderNodeOutputMaterial")
        bsdf = N("ShaderNodeBsdfPrincipled")
        tc = N("ShaderNodeTexCoord")

        # Panel seams: brick patterns projected on three axes, blended by the surface normal.
        sep = N("ShaderNodeSeparateXYZ"); L(tc.outputs["Object"], sep.inputs[0])
        geo = N("ShaderNodeNewGeometry")
        absn = N("ShaderNodeVectorMath"); absn.operation = "ABSOLUTE"; L(geo.outputs["Normal"], absn.inputs[0])
        nsep = N("ShaderNodeSeparateXYZ"); L(absn.outputs[0], nsep.inputs[0])

        def brick(a, b, w, h):
            comb = N("ShaderNodeCombineXYZ")
            L(sep.outputs[a], comb.inputs[0]); L(sep.outputs[b], comb.inputs[1])
            br = N("ShaderNodeTexBrick")
            br.inputs["Color1"].default_value = (0, 0, 0, 1)
            br.inputs["Color2"].default_value = (0, 0, 0, 1)
            br.inputs["Mortar"].default_value = (1, 1, 1, 1)
            br.inputs["Scale"].default_value = 1.0
            br.inputs["Mortar Size"].default_value = 0.009
            br.inputs["Brick Width"].default_value = w
            br.inputs["Row Height"].default_value = h
            L(comb.outputs[0], br.inputs["Vector"])
            return br.outputs["Color"]

        top = brick("X", "Y", 0.42, 0.9)     # faces pointing up/down: panels run along the ship
        side = brick("Y", "Z", 0.9, 0.28)    # faces pointing left/right
        front = brick("X", "Z", 0.42, 0.28)  # faces pointing forward/back

        def mul(a, b):
            v = N("ShaderNodeMath"); v.operation = "MULTIPLY"
            L(a, v.inputs[0]); L(b, v.inputs[1]); return v.outputs[0]

        def add(a, b):
            v = N("ShaderNodeMath"); v.operation = "ADD"
            L(a, v.inputs[0]); L(b, v.inputs[1]); return v.outputs[0]

        def mulc(a, k):
            v = N("ShaderNodeMath"); v.operation = "MULTIPLY"
            L(a, v.inputs[0]); v.inputs[1].default_value = k; return v.outputs[0]

        def bw(col):
            v = N("ShaderNodeRGBToBW"); L(col, v.inputs[0]); return v.outputs[0]

        def powf(a, e):
            v = N("ShaderNodeMath"); v.operation = "POWER"
            L(a, v.inputs[0]); v.inputs[1].default_value = e; return v.outputs[0]

        wz, wx, wy = powf(nsep.outputs["Z"], 4), powf(nsep.outputs["X"], 4), powf(nsep.outputs["Y"], 4)
        wsum = add(add(wz, wx), wy)
        seam_raw = add(add(mul(bw(top), wz), mul(bw(side), wx)), mul(bw(front), wy))
        div = N("ShaderNodeMath"); div.operation = "DIVIDE"; L(seam_raw, div.inputs[0]); L(wsum, div.inputs[1])
        seam = mulc(div.outputs[0], seams)

        # Edge wear: where the bevelled normal leans away from the true normal (sharp edges).
        bev = N("ShaderNodeBevel"); bev.samples = 8; bev.inputs["Radius"].default_value = bevel
        dot = N("ShaderNodeVectorMath"); dot.operation = "DOT_PRODUCT"
        L(bev.outputs[0], dot.inputs[0]); L(geo.outputs["Normal"], dot.inputs[1])
        edge = N("ShaderNodeMapRange"); L(dot.outputs["Value"], edge.inputs["Value"])
        edge.inputs["From Min"].default_value = 0.995; edge.inputs["From Max"].default_value = 0.94
        noise = N("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value = 9.0; noise.inputs["Detail"].default_value = 8.0
        L(tc.outputs["Object"], noise.inputs["Vector"])
        brk = N("ShaderNodeMapRange"); L(noise.outputs["Fac"], brk.inputs["Value"])
        brk.inputs["From Min"].default_value = 0.42; brk.inputs["From Max"].default_value = 0.62
        wearm = mulc(mul(edge.outputs[0], brk.outputs[0]), wear)

        # Grime and colour variation (large soft noise) and fine scratches (stretched noise).
        grime = N("ShaderNodeTexNoise"); grime.inputs["Scale"].default_value = 2.2; grime.inputs["Detail"].default_value = 6.0
        L(tc.outputs["Object"], grime.inputs["Vector"])
        mapc = N("ShaderNodeMapping"); mapc.inputs["Scale"].default_value = (60.0, 3.0, 60.0)
        L(tc.outputs["Object"], mapc.inputs["Vector"])
        scr = N("ShaderNodeTexNoise"); scr.inputs["Scale"].default_value = 1.0; scr.inputs["Detail"].default_value = 2.0
        L(mapc.outputs[0], scr.inputs["Vector"])
        scrm = N("ShaderNodeMapRange"); L(scr.outputs["Fac"], scrm.inputs["Value"])
        scrm.inputs["From Min"].default_value = 0.70; scrm.inputs["From Max"].default_value = 0.76

        # Base colour: paint, darkened in seams and by grime, bare metal on worn edges and scratches.
        c0 = N("ShaderNodeRGB"); c0.outputs[0].default_value = _lin(base)
        gr = N("ShaderNodeMapRange"); L(grime.outputs["Fac"], gr.inputs["Value"])
        gr.inputs["To Min"].default_value = 0.82; gr.inputs["To Max"].default_value = 1.08
        grc = N("ShaderNodeCombineColor"); L(gr.outputs[0], grc.inputs[0]); L(gr.outputs[0], grc.inputs[1]); L(gr.outputs[0], grc.inputs[2])
        v1 = N("ShaderNodeMix"); v1.data_type = "RGBA"; v1.blend_type = "MULTIPLY"; v1.inputs["Factor"].default_value = 1.0
        L(c0.outputs[0], v1.inputs["A"]); L(grc.outputs[0], v1.inputs["B"])
        seamc = N("ShaderNodeMix"); seamc.data_type = "RGBA"
        L(seam, seamc.inputs["Factor"]); L(v1.outputs["Result"], seamc.inputs["A"])
        seamc.inputs["B"].default_value = _lin("15171B")
        bare = N("ShaderNodeMix"); bare.data_type = "RGBA"
        L(add(wearm, mulc(scrm.outputs[0], 0.35 * wear)), bare.inputs["Factor"])
        L(seamc.outputs["Result"], bare.inputs["A"]); bare.inputs["B"].default_value = _lin("B4B8BF")
        self.col = bare.outputs["Result"]

        # Metallic and roughness follow the same masks.
        mv = N("ShaderNodeMapRange"); L(wearm, mv.inputs["Value"])
        mv.inputs["To Min"].default_value = metal; mv.inputs["To Max"].default_value = 1.0
        self.metal = mv.outputs[0]
        rv = N("ShaderNodeMapRange"); L(grime.outputs["Fac"], rv.inputs["Value"])
        rv.inputs["To Min"].default_value = rough - 0.08; rv.inputs["To Max"].default_value = rough + 0.12
        rw = N("ShaderNodeMix"); rw.data_type = "FLOAT"; L(wearm, rw.inputs["Factor"])
        L(rv.outputs[0], rw.inputs["A"]); rw.inputs["B"].default_value = 0.22
        rs = N("ShaderNodeMix"); rs.data_type = "FLOAT"; L(seam, rs.inputs["Factor"])
        L(rw.outputs["Result"], rs.inputs["A"]); rs.inputs["B"].default_value = 0.85
        self.rough = rs.outputs["Result"]

        # Normal: bevelled edges plus pressed-in seams.
        bump = N("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.6; bump.inputs["Distance"].default_value = 0.004
        bump.invert = True
        L(seam, bump.inputs["Height"]); L(bev.outputs[0], bump.inputs["Normal"])
        self.normal = bump.outputs[0]

        ec = N("ShaderNodeRGB"); ec.outputs[0].default_value = _lin(emit) if emit else (0, 0, 0, 1)
        self.emit = ec.outputs[0]
        self.emit_strength = emit_strength

        L(self.col, bsdf.inputs["Base Color"]); L(self.metal, bsdf.inputs["Metallic"])
        L(self.rough, bsdf.inputs["Roughness"]); L(self.normal, bsdf.inputs["Normal"])
        L(self.emit, bsdf.inputs["Emission Color"]); bsdf.inputs["Emission Strength"].default_value = emit_strength
        L(bsdf.outputs[0], out.inputs["Surface"])
        self.bsdf, self.out = bsdf, out
        m.diffuse_color = _lin(base)



def materials(v):
    """The fighter's material set for one variant."""
    return {
        "Fighter Hull": Mat("Fighter Hull", "70757F", 0.62, 0.40, seams=1.0, wear=1.0),
        "Fighter Panel": Mat("Fighter Panel", "3C4048", 0.70, 0.48, seams=1.0, wear=0.8),
        "Fighter Dark": Mat("Fighter Dark", "202227", 0.75, 0.42, seams=0.4, wear=0.5),
        "Fighter Vent": Mat("Fighter Vent", "15171B", 0.55, 0.62),
        "Fighter Accent": Mat("Fighter Accent", v["accent"], 0.1, 0.30, emit=v["accent"], emit_strength=3.0, bevel=0.004),
        "Fighter Glass": Mat("Fighter Glass", v["canopy"], 0.0, 0.05, bevel=0.006),
        "Fighter Light": Mat("Fighter Light", v["light"], 0.0, 0.3, emit=v["light"], emit_strength=4.0, bevel=0.002),
        "Fighter Nozzle": Mat("Fighter Nozzle", "2A2C31", 0.9, 0.32, wear=0.6),
    }


# ------------------------------------------------------------------ geometry
def build_fighter(name):
    """The fighter for one variant. Returns the root empty (parts are children)."""
    v = VARIANTS[name]
    M = materials(v)

    def mat(ob, key):
        ob.data.materials.clear()
        ob.data.materials.append(M[key].mat)
        return ob

    def L(n, secs, key, segs=20, sharp=32, cap=True):
        ob = loft(n, secs, None, r, segs=segs, subsurf=0, smooth_angle=sharp, cap=cap)
        return mat(ob, key)

    def S(n, pts, th, key, taper=0.0, z=0.0, bevel=0.012):
        return mat(slab(n, pts, th, None, r, bevel=bevel, taper=taper, z=z), key)

    def B(n, size, key, loc, rot=(0, 0, 0), bevel=0.02):
        return mat(box(n, size, None, r, loc, rot, bevel=bevel), key)

    def C(n, rad, depth, key, loc, rot=(0, 0, 0), verts=24, r2=None, bevel=0.01, cap=True):
        return mat(cyl(n, rad, depth, None, r, loc, rot, verts=verts, radius2=r2, bevel=bevel, cap=cap), key)

    def P(builder, n_left, n_right, *a, **k):
        left = builder(n_left, *a, **k)
        right = mirror_x(left, n_right)
        return left, right

    r = root(name)

    # Fuselage: long faceted wedge, nose low, widest under the canopy and wing roots.
    L("Fuselage", [(-3.32, 0, -0.10, 0.17, 0.045, 3.0), (-3.10, 0, -0.08, 0.27, 0.10, 3.0), (-2.60, 0, -0.03, 0.39, 0.19, 3.0),
                   (-1.80, 0, 0.03, 0.46, 0.27, 3.0), (-0.90, 0, 0.05, 0.56, 0.31, 3.2), (0.10, 0, 0.05, 0.60, 0.31, 3.2),
                   (1.30, 0, 0.04, 0.50, 0.29, 3.2), (2.40, 0, 0.03, 0.38, 0.25, 3.0), (2.95, 0, 0.03, 0.30, 0.21, 2.8)],
      "Fighter Hull", segs=24)
    B("Nose Plate", (0.30, 0.55, 0.03), "Fighter Panel", (0, -2.95, 0.005), (-12, 0, 0), bevel=0.01)
    B("Chin Plate", (0.34, 0.6, 0.03), "Fighter Panel", (0, -2.85, -0.19), (8, 0, 0), bevel=0.01)
    # Chin and belly: a dark keel with intake ridges along it.
    L("Keel", [(-2.2, 0, -0.20, 0.16, 0.06, 3), (-1.0, 0, -0.27, 0.30, 0.08, 3.4), (1.6, 0, -0.27, 0.32, 0.08, 3.4),
               (2.6, 0, -0.22, 0.22, 0.06, 3)], "Fighter Panel", segs=16)
    for i, y in enumerate((-0.6, -0.3, 0.0, 0.3)):
        B("Belly Ridge %d" % (i + 1), (0.5, 0.08, 0.05), "Fighter Vent", (0, y, -0.35), bevel=0.01)

    # Canopy: two tinted panes in a dark frame, set into the upper fuselage.
    L("Canopy", [(-2.78, 0, 0.09, 0.06, 0.03, 2.2), (-2.45, 0, 0.16, 0.21, 0.10, 2.4), (-1.75, 0, 0.24, 0.27, 0.15, 2.6),
                 (-1.25, 0, 0.25, 0.26, 0.14, 2.6), (-0.95, 0, 0.22, 0.18, 0.09, 2.4)], "Fighter Glass", segs=24, sharp=60)
    L("Canopy Frame", [(-2.80, 0, 0.08, 0.09, 0.05, 2.2), (-2.45, 0, 0.145, 0.235, 0.115, 2.4), (-1.75, 0, 0.225, 0.295, 0.155, 2.6),
                       (-1.25, 0, 0.235, 0.285, 0.145, 2.6), (-0.92, 0, 0.205, 0.21, 0.10, 2.4)], "Fighter Dark", segs=24)
    B("Canopy Bar", (0.56, 0.05, 0.07), "Fighter Dark", (0, -1.72, 0.37), bevel=0.01)
    P(lambda n: B(n, (0.03, 0.22, 0.05), "Fighter Accent", (-0.40, -2.05, -0.02), (0, 0, -12), bevel=0.005),
      "Cheek Light Left", "Cheek Light Right")
    P(lambda n: sphere(n, 0.03, None, r, (-0.36, -2.95, -0.06), segs=10, rings=5), "Nose Light Left", "Nose Light Right")

    # Dorsal spine behind the canopy: a raised module with vents and two small lights.
    B("Spine", (0.44, 3.0, 0.16), "Fighter Panel", (0, 0.9, 0.34), bevel=0.04)
    for i in range(5):
        B("Spine Vent %d" % (i + 1), (0.30, 0.07, 0.03), "Fighter Vent", (0, 1.25 + i * 0.16, 0.425), bevel=0.005)
    B("Spine Hatch", (0.30, 0.5, 0.03), "Fighter Hull", (0, 0.1, 0.425), bevel=0.01)
    sphere("Spine Light", 0.035, None, r, (0, -0.35, 0.43), segs=10, rings=5)

    # Rear deck joining the fuselage and nacelles into one solid rear hull, like the sheet.
    L("Rear Deck", [(0.40, 0, 0.06, 0.80, 0.24, 3.6), (1.20, 0, 0.06, 0.95, 0.25, 3.8), (2.60, 0, 0.05, 0.95, 0.24, 3.8),
                    (2.95, 0, 0.05, 0.90, 0.22, 3.6)], "Fighter Hull", segs=24)
    # Nacelles: rounded boxes with hexagonal intake housings and big round exhausts.
    def nacelle(n):
        return L(n, [(0.30, -0.78, 0.02, 0.27, 0.25, 3.2), (0.70, -0.78, 0.03, 0.31, 0.29, 3.4), (2.20, -0.78, 0.03, 0.31, 0.29, 3.4),
                     (2.95, -0.78, 0.03, 0.29, 0.27, 3.2)], "Fighter Hull", segs=24)
    P(nacelle, "Nacelle Left", "Nacelle Right")
    P(lambda n: L(n, [(-0.30, -0.80, 0.04, 0.24, 0.24, 2.0), (-0.10, -0.80, 0.04, 0.34, 0.33, 2.0), (0.55, -0.80, 0.04, 0.35, 0.34, 2.0),
                      (0.80, -0.80, 0.04, 0.31, 0.30, 2.0)], "Fighter Panel", segs=8, sharp=20), "Intake Housing Left", "Intake Housing Right")
    P(lambda n: L(n, [(-0.33, -0.80, 0.04, 0.27, 0.26, 2.0), (-0.28, -0.80, 0.04, 0.29, 0.28, 2.0)], "Fighter Accent",
                  segs=8, sharp=20, cap=False), "Intake Rim Left", "Intake Rim Right")
    P(lambda n: L(n, [(-0.30, -0.80, 0.04, 0.21, 0.20, 2.0), (-0.12, -0.80, 0.04, 0.20, 0.19, 2.0)], "Fighter Vent", segs=8, sharp=20),
      "Intake Mouth Left", "Intake Mouth Right")
    for i in range(4):
        P(lambda n, i=i: B(n, (0.30, 0.04, 0.035), "Fighter Vent", (-0.80, -0.05 + i * 0.12, -0.30), bevel=0.005),
          "Intake Grille Left %d" % (i + 1), "Intake Grille Right %d" % (i + 1))
    P(lambda n: B(n, (0.36, 0.55, 0.06), "Fighter Panel", (-0.80, 0.05, -0.27), bevel=0.02), "Grille Plate Left", "Grille Plate Right")
    P(lambda n: B(n, (0.05, 0.55, 0.12), "Fighter Accent", (-1.13, 0.30, 0.04), bevel=0.01), "Intake Side Light Left", "Intake Side Light Right")
    P(lambda n: B(n, (0.34, 1.2, 0.05), "Fighter Panel", (-0.78, 1.70, 0.31), bevel=0.02), "Nacelle Plate Left", "Nacelle Plate Right")
    P(lambda n: B(n, (0.02, 1.6, 0.03), "Fighter Accent", (-1.10, 1.70, 0.12), bevel=0.0), "Nacelle Stripe Left", "Nacelle Stripe Right")
    for side, nm in ((-1, "Left"), (1, "Right")):
        x = side * 0.78
        C("Exhaust " + nm, 0.30, 0.42, "Fighter Nozzle", (x, 3.12, 0.03), (90, 0, 0), verts=32, r2=0.27)
        torus("Exhaust Ring " + nm, 0.285, 0.035, None, r, (x, 3.33, 0.03), (90, 0, 0), 32, 8).data.materials.append(M["Fighter Dark"].mat)
        C("Exhaust Core " + nm, 0.21, 0.04, "Fighter Vent", (x, 3.28, 0.03), (90, 0, 0), verts=32, bevel=0.0)
        C("Exhaust Cone " + nm, 0.10, 0.25, "Fighter Nozzle", (x, 3.20, 0.03), (90, 0, 0), verts=24, r2=0.02, bevel=0.0)
        for k in range(8):
            a = math.radians(k * 45)
            B("Exhaust Vane %s %d" % (nm, k + 1), (0.03, 0.18, 0.14), "Fighter Dark",
              (x + math.cos(a) * 0.17, 3.24, 0.03 + math.sin(a) * 0.17), (0, -k * 45, 0), bevel=0.0)
        marker("Engine %s Flame" % nm, r, (x, 3.38, 0.03))

    # Main wings: swept trapezoids with darker inner panels, accent stripes and a slight droop.
    wing = [(-0.55, -0.45), (-2.85, 1.25), (-2.85, 2.15), (-1.10, 2.40), (-0.55, 2.25)]
    P(lambda n: place(S(n, wing, 0.14, "Fighter Hull", taper=0.5, bevel=0.015), (0, 0, -0.02), (0, -3, 0)), "Wing Left", "Wing Right")
    P(lambda n: place(S(n, [(-0.75, 0.55), (-1.9, 1.40), (-1.9, 2.05), (-0.75, 2.18)], 0.03, "Fighter Panel", bevel=0.006, z=0.055),
                      (0, 0, -0.02), (0, -3, 0)), "Wing Panel Left", "Wing Panel Right")
    P(lambda n: place(S(n, [(-1.55, 0.48), (-2.80, 1.30), (-2.80, 1.40), (-1.55, 0.60)], 0.035, "Fighter Accent", bevel=0.003, z=0.05),
                      (0, 0, -0.02), (0, -3, 0)), "Wing Stripe Left", "Wing Stripe Right")
    P(lambda n: place(S(n, [(-2.10, 2.12), (-2.80, 2.07), (-2.80, 2.15), (-2.10, 2.20)], 0.035, "Fighter Accent", bevel=0.003, z=0.04),
                      (0, 0, -0.02), (0, -3, 0)), "Wing Trail Stripe Left", "Wing Trail Stripe Right")
    P(lambda n: sphere(n, 0.03, None, r, (-2.2, 1.5, 0.05), segs=10, rings=5), "Wing Light Left", "Wing Light Right")
    tipz = -0.02 - math.sin(math.radians(3)) * 2.95
    # Wingtip rails with a gun pod and a long cannon barrel.
    P(lambda n: C(n, 0.075, 1.6, "Fighter Dark", (-2.95, 1.65, tipz), (90, 0, 0), verts=16), "Tip Rail Left", "Tip Rail Right")
    P(lambda n: C(n, 0.11, 0.85, "Fighter Panel", (-2.95, 1.80, tipz), (90, 0, 0), verts=20, r2=0.10), "Gun Pod Left", "Gun Pod Right")
    P(lambda n: C(n, 0.04, 0.80, "Fighter Dark", (-2.95, 0.85, tipz), (90, 0, 0), verts=12), "Cannon Left", "Cannon Right")
    P(lambda n: C(n, 0.055, 0.10, "Fighter Accent", (-2.95, 0.42, tipz), (90, 0, 0), verts=12), "Cannon Tip Left", "Cannon Tip Right")
    P(lambda n: C(n, 0.08, 0.08, "Fighter Accent", (-2.95, 2.48, tipz), (90, 0, 0), verts=16), "Rail Light Left", "Rail Light Right")
    marker("Muzzle Left", r, (-2.95, 0.30, tipz))
    marker("Muzzle Right", r, (2.95, 0.30, tipz))
    marker("Muzzle Nose", r, (0, -3.42, -0.10))

    # Underwing pylon pods (one per wing; two on the orange ship).
    pod_x = (-1.75,) if v["pods"] == 1 else (-1.35, -2.25)
    for i, px in enumerate(pod_x):
        pz = -0.02 - math.sin(math.radians(3)) * abs(px)
        P(lambda n, px=px, pz=pz: B(n, (0.04, 0.55, 0.12), "Fighter Dark", (px, 1.45, pz - 0.10), bevel=0.01),
          "Pylon Left %d" % (i + 1), "Pylon Right %d" % (i + 1))
        P(lambda n, px=px, pz=pz: C(n, 0.085, 0.95, "Fighter Panel", (px, 1.40, pz - 0.22), (90, 0, 0), verts=16, r2=0.075),
          "Pod Left %d" % (i + 1), "Pod Right %d" % (i + 1))
        P(lambda n, px=px, pz=pz: C(n, 0.05, 0.12, "Fighter Accent", (px, 0.90, pz - 0.22), (90, 0, 0), verts=12),
          "Pod Tip Left %d" % (i + 1), "Pod Tip Right %d" % (i + 1))

    # Twin tail fins on the nacelles, canted outward, with accent tips.
    fin = [(0.0, 1.85), (-0.95, 2.62), (-0.98, 3.02), (0.0, 2.95)]
    P(lambda n: place(S(n, fin, 0.08, "Fighter Hull", taper=0.4, bevel=0.01), (-0.82, 0, 0.30), (0, 70, 0)), "Fin Left", "Fin Right")
    P(lambda n: place(S(n, [(-0.86, 2.53), (-0.98, 2.63), (-0.98, 3.02), (-0.86, 3.0)], 0.10, "Fighter Accent", bevel=0.003),
                      (-0.82, 0, 0.30), (0, 70, 0)), "Fin Tip Left", "Fin Tip Right")
    P(lambda n: place(S(n, [(-0.12, 2.05), (-0.55, 2.42), (-0.55, 2.85), (-0.12, 2.85)], 0.095, "Fighter Panel", bevel=0.006),
                      (-0.82, 0, 0.30), (0, 70, 0)), "Fin Panel Left", "Fin Panel Right")

    # Ventral fins under the wing roots, angled down and out.
    P(lambda n: place(S(n, [(0.0, 0.85), (-0.62, 1.45), (-0.62, 2.0), (0.0, 2.3)], 0.06, "Fighter Panel", taper=0.3, bevel=0.008),
                      (-0.45, 0, -0.26), (0, -28, 0)), "Ventral Fin Left", "Ventral Fin Right")
    P(lambda n: place(S(n, [(-0.50, 1.40), (-0.62, 1.47), (-0.62, 1.98), (-0.50, 1.95)], 0.07, "Fighter Accent", bevel=0.003),
                      (-0.45, 0, -0.26), (0, -28, 0)), "Ventral Tip Left", "Ventral Tip Right")

    # Landing skids (orange ship): a nose strut and two main struts with skid feet, as drawn.
    if v["gear"]:
        for nm, (x, y) in (("Nose", (0.0, -1.55)), ("Left", (-0.62, 1.25)), ("Right", (0.62, 1.25))):
            C("Gear Strut " + nm, 0.04, 0.34, "Fighter Dark", (x, y, -0.48), verts=12)
            B("Gear Knee " + nm, (0.10, 0.10, 0.08), "Fighter Panel", (x, y, -0.33), bevel=0.01)
            B("Gear Skid " + nm, (0.10, 0.50, 0.04), "Fighter Dark", (x, y, -0.66), bevel=0.01)
            B("Gear Pad " + nm, (0.16, 0.14, 0.03), "Fighter Panel", (x, y, -0.68), bevel=0.01)

    # Small lights get the light material.
    for ob in r.children:
        if ob.type == "MESH" and "Light" in ob.name and not ob.data.materials:
            ob.data.materials.append(M["Fighter Light"].mat)
    for ob in r.children:
        if ob.type == "MESH" and not ob.data.materials:
            ob.data.materials.append(M["Fighter Hull"].mat)
    return r, M
