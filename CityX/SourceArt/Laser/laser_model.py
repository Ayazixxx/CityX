# THE LASER PISTOL AND THE LASER RIFLE (owner, 2026-12-14: "make a basic laser pistol and then laser rifle that is like an automatic rifle").
# Designs of our own: a pale shell over dark inner workings, a glowing seam down each side, an emitter with cooling rings and a lit lens in
# place of a bore, and a power cell in place of a magazine, with a lit window in it.
#
# THE HANDS, AND THE RELOADS, ARE THE GLOCK'S AND THE AK-47'S: each gun has the same parts by name with the same origins (the pistol's Slide,
# Magazine, Trigger; the rifle's Bolt, Magazine, Trigger), and keeps what a hand holds where theirs is (the grip's back strap, the
# forend's box, the cell's mouth, the charging handle), so their baked reloads (GlockReload, AK47Reload) play on these as they are. A change to one
# of those points belongs in glock_model.py or ak47_model.py first.
#
# AXES AND ORIGIN as theirs: the gun's Unity frame (x right, y up, z the muzzle), real metres about the web of the grip, then SCALE.
#   blender --background --python laser_model.py                    (writes LaserPistol.glb and LaserRifle.glb, with their points)
#   blender --background --python laser_model.py -- --look <dir>    (each gun alone from three sides, nothing written to the game)

import bpy
import json
import math
import os
import sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
WEAPONS = os.path.join(REPO, "CityX", "Assets", "CityX", "Weapons")
_PARTS_KIT = os.path.join(REPO, "CityX", "SourceArt", "Firearms", "firearm_parts.py")
exec(compile(open(_PARTS_KIT).read(), _PARTS_KIT, "exec"), globals())     # Part, material, U, rounded_rect, marked_rect

# (name, colour, metallic, roughness) for Blender's own renders: the game's looks are LaserGunBuilder.Finishes, by these names.
SHELL = ("LaserShell", (0.72, 0.74, 0.77), 0.1, 0.5)
DARK = ("LaserDark", (0.09, 0.095, 0.11), 0.3, 0.5)
METAL = ("LaserMetal", (0.36, 0.38, 0.42), 0.5, 0.4)
GLOW = ("LaserGlow", (1.0, 0.13, 0.08), 0.0, 0.5)

SMOOTH_DEGREES = 40.0
X, Y, Z = Vector((1.0, 0.0, 0.0)), Vector((0.0, 1.0, 0.0)), Vector((0.0, 0.0, 1.0))


def mm(points):
    return [(z * 0.001, y * 0.001) for z, y in points]


def emitter(part, y, steps, lens_z, lens_radius):
    """The barrel: turned rings, and a lit lens set back in its mouth."""
    part.lathe((0.0, y), steps, 18, mat=METAL)
    part.cylinder((0.0, y, lens_z - 0.004), (0.0, y, lens_z), lens_radius, 16, mat=GLOW)


# ---- the pistol: the Glock's scale and points -------------------------------------------------------------------------------------------

class Pistol:
    NAME = "LaserPistol"
    SCALE = 2.5
    SLIDE = Vector((0.0, 0.009, -0.003))
    MAGAZINE = Vector((0.0, -0.084, 0.025))
    TRIGGER = Vector((0.0, 0.0, 0.084))
    BORE_Y = 0.0225
    MUZZLE_Z = 0.206
    CELL_RAKE = 22.5

    @classmethod
    def build(cls, root):
        # THE FRAME: the grip (the Glock's own back and front straps), the rail over it, the guard, and the emitter out in front.
        frame = Part("Frame", (0.0, 0.0, 0.0), DARK)
        frame.slab(mm([(70, 9), (73, -6), (66, -30), (61, -40), (54, -55), (47, -74), (44, -86.5), (36, -86), (22, -83), (8, -78), (-1, -68),
                       (-1, -53), (7, -41), (16, -24), (13, -6), (8, 2), (-5.5, 6), (-3, 9)]), 0.015, 0.0035)
        frame.slab(mm([(60, 9), (140, 9), (150, 4), (146, -4), (124, -8), (66, -8)]), 0.0135, 0.003, mat=SHELL)
        frame.box((0.0, 0.020, 0.060), (0.016, 0.022, 0.120))
        frame.strap(mm([(119, -5), (120, -24), (113, -31), (78, -31), (66, -29)]), 0.0055, 0.0045)
        emitter(frame, cls.BORE_Y, [(0.112, 0.0085), (0.140, 0.0085), (0.140, 0.0135), (0.147, 0.0135), (0.147, 0.0095), (0.154, 0.0095), (0.154, 0.0135),
                                    (0.161, 0.0135), (0.161, 0.0095), (0.168, 0.0095), (0.168, 0.0145), (0.200, 0.0150), (cls.MUZZLE_Z, 0.0125),
                                    (cls.MUZZLE_Z, 0.0085), (0.196, 0.0080)], 0.198, 0.0080)
        frame.finish(root, smooth=SMOOTH_DEGREES)

        # THE SLIDE: the shell over the top, which jumps back with each shot; a glowing seam down each side and a raised spine for a sight.
        top = Part("Slide", cls.SLIDE, SHELL)

        def at(points):
            return [(z - cls.SLIDE.z, y - cls.SLIDE.y) for z, y in mm(points)]
        top.slab(at([(-3, 9.5), (128, 9.5), (134, 15), (126, 33), (112, 38), (24, 38), (2, 31), (-3, 22)]), 0.0145, 0.0045)
        for sx in (-1, 1):
            top.box((sx * 0.0146, 0.0135, 0.071), (0.0012, 0.0042, 0.072), mat=GLOW)
            for i in range(4):
                top.box((sx * 0.0146, 0.0140, 0.010 + i * 0.0058), (0.0012, 0.0150, 0.0026), mat=DARK)
        top.slab(at([(20, 37), (110, 37), (104, 41.5), (28, 41.5)]), 0.0040, 0.001, mat=DARK)
        top.box((0.0, 0.0335, 0.1035), (0.0030, 0.0030, 0.0040), mat=GLOW)
        top.finish(root, smooth=SMOOTH_DEGREES)

        # THE CELL, up the grip along its rake, and its lit foot under it.
        cell = Part("Magazine", cls.MAGAZINE, METAL)
        r = math.radians(cls.CELL_RAKE)
        up = Vector((0.0, math.cos(r), math.sin(r)))
        along = Vector((0.0, -math.sin(r), math.cos(r)))
        core = rounded_rect(0.0110, 0.0150, 0.0040)
        cell.rings([(up * 0.002 - along * 0.005, X, along, core), (up * 0.092 - along * 0.005, X, along, core)])
        for t0, t1, hw, hd, mat in ((-0.0035, 0.0030, 0.0135, 0.0210, DARK), (-0.0085, -0.0035, 0.0125, 0.0200, GLOW), (-0.0150, -0.0085, 0.0142, 0.0220, DARK)):
            foot = rounded_rect(hw, hd, 0.0050)
            cell.rings([(up * t0 + along * 0.001, X, along, foot), (up * t1 + along * 0.001, X, along, foot)], mat=mat)
        cell.finish(root, smooth=SMOOTH_DEGREES)

        trigger = Part("Trigger", cls.TRIGGER, METAL)
        trigger.strap(mm([(1, 0), (2, -9), (-1, -18), (-5, -25)]), 0.0035, 0.0055)
        trigger.finish(root, smooth=SMOOTH_DEGREES)

    @classmethod
    def points(cls):
        return {"muzzle": Vector((0.0, cls.BORE_Y, cls.MUZZLE_Z))}


# ---- the rifle: the AK-47's scale and points --------------------------------------------------------------------------------------------

class Rifle:
    NAME = "LaserRifle"
    SCALE = 1.45
    MAGAZINE = Vector((0.0, 0.004, 0.140))            # the front lug the cell rocks on
    BOLT = Vector((0.0155, 0.041, 0.162))
    TRIGGER = Vector((0.0, 0.0, 0.058))
    BORE_Y = 0.036
    MUZZLE_Z = 0.612
    BUTT = Vector((0.0, -0.030, -0.287))

    @classmethod
    def cell_slices(cls):
        """The AK magazine's arc (ak47_model.py, mag_slices): the hand takes the cell where it takes that."""
        radius, length, inside = 0.40, 0.215, 0.026
        first = Vector((0.0, inside, 0.119)) - cls.MAGAZINE
        out = []
        for i in range(9):
            th = length / radius * i / 8
            out.append((first + Vector((0.0, -radius * math.sin(th), radius * (1.0 - math.cos(th)))), Vector((0.0, math.sin(th), math.cos(th))),
                        0.021 + 0.006 * i / 8))
        return out

    @classmethod
    def build(cls, root):
        body = Part("Body", (0.0, 0.0, 0.0), SHELL)
        # THE SHELL over the receiver and the forend (inside the AK handguard's box, where the left hand holds), its chin swept up to the emitter.
        body.slab(mm([(-50, 8), (206, 4), (250, 5), (392, 8), (412, 22), (408, 54), (372, 70), (214, 74), (40, 74), (-22, 66), (-50, 52)]), 0.0205, 0.0065)
        body.slab(mm([(246, 2.5), (398, 5), (404, 16), (240, 14)]), 0.0215, 0.003, mat=DARK)
        body.rbox((0.0, 0.016, 0.119), (0.037, 0.028, 0.060), 0.004, mat=DARK)
        for sx in (-1, 1):
            body.box((sx * 0.0206, 0.0560, 0.212), (0.0010, 0.0052, 0.330), mat=GLOW)
            body.slab(mm([(196, 24), (384, 24), (396, 34), (384, 44), (208, 44)]), 0.0004, 0.0001, x=sx * 0.0207, mat=DARK)
            for i in range(5):
                body.box((sx * 0.0212, 0.0340, 0.250 + i * 0.026), (0.0010, 0.0130, 0.0075), mat=METAL)
        # (the charging handle's slot, on the right)
        body.box((0.0206, 0.0410, 0.103), (0.0010, 0.0100, 0.140), mat=DARK)

        # THE EMITTER: a core with three cooling rings, then the shroud the lens is set in.
        steps = [(0.395, 0.0105), (0.440, 0.0105)]
        for i in range(4):
            z = 0.440 + i * 0.024
            steps += [(z, 0.0175), (z + 0.010, 0.0175), (z + 0.010, 0.0105), (z + 0.024, 0.0105)]
        steps += [(0.536, 0.0190), (0.600, 0.0200), (cls.MUZZLE_Z, 0.0170), (cls.MUZZLE_Z, 0.0115), (0.596, 0.0110)]
        emitter(body, cls.BORE_Y, steps, 0.599, 0.0110)
        body.strap(mm([(404, 12), (470, 13), (538, 22)]), 0.0075, 0.0070, mat=DARK)

        # THE SIGHT: a rail, and a hooded sight on it with a lit dot.
        body.slab(mm([(30, 73), (300, 73), (292, 79.5), (38, 79.5)]), 0.0075, 0.0015, mat=DARK)
        body.slab(mm([(96, 79), (150, 79), (146, 86), (100, 86)]), 0.0120, 0.002, mat=DARK)
        for sx in (-1, 1):
            body.slab(mm([(104, 85), (142, 85), (134, 108), (112, 108)]), 0.0014, 0.0005, x=sx * 0.0105, mat=DARK)
        body.rbox((0.0, 0.1080, 0.123), (0.0250, 0.0035, 0.0240), 0.0012, mat=DARK)
        body.box((0.0, 0.0880, 0.140), (0.0040, 0.0040, 0.0040), mat=GLOW)

        # THE GRIP on the AK's rake, the guard, and the stock: a shell over a dark strut down to the butt.
        body.slab(mm([(-4, 8), (40, 8), (34, -22), (22, -60), (10, -100), (4, -105), (-32, -100), (-36, -92), (-22, -52), (-10, -20)]), 0.0138, 0.005, mat=DARK)
        body.strap(mm([(95.5, 6), (95.5, -24), (89.5, -30.5), (46, -30.5), (35, -28.5), (26.5, -22.5)]), 0.0052, 0.0034, mat=DARK)
        body.slab(mm([(-46, 56), (-46, 34), (-120, 24), (-272, 2), (-272, 26), (-200, 44), (-120, 54)]), 0.0165, 0.005)
        body.slab(mm([(-44, 36), (-44, 14), (-110, 0), (-272, -72), (-272, -48), (-150, 6)]), 0.0105, 0.003, mat=DARK)
        body.slab(mm([(-268, 30), (-268, -78), (-284, -80), (-287, -74), (-287, 22), (-283, 30)]), 0.0185, 0.004, mat=DARK)
        body.finish(root, smooth=SMOOTH_DEGREES)

        # THE CELL: the arc of an AK's magazine, its middle lit down each side behind a dark frame.
        cell = Part("Magazine", cls.MAGAZINE, METAL)
        sections, sides = [], None
        for centre, along, hd in cls.cell_slices():
            ring, sides = marked_rect(0.0150, hd, 0.0050, [hd * -0.34, hd * 0.34])
            sections.append((centre, X, along, ring))
        cell.rings(sections, inlays=[(2, 6, sides(0), GLOW)])
        centre, along, hd = cls.cell_slices()[-1]
        up = Vector((0.0, along.z, -along.y))
        foot = rounded_rect(0.0175, hd + 0.0035, 0.0055)
        cell.rings([(centre + up * 0.004, X, along, foot), (centre - up * 0.008, X, along, foot)], mat=DARK)
        cell.finish(root, smooth=SMOOTH_DEGREES)

        bolt = Part("Bolt", cls.BOLT, METAL)
        bolt.box((0.0050, 0.0, -0.006), (0.0024, 0.0085, 0.030))
        bolt.cylinder((0.005, 0.0, 0.0), (0.018, 0.0, 0.0), 0.0042, 10)
        bolt.cylinder((0.018, 0.0, 0.0), (0.028, 0.0, 0.0), 0.0055, 10, radius_end=0.0065, mat=DARK)
        bolt.finish(root, smooth=SMOOTH_DEGREES)

        trigger = Part("Trigger", cls.TRIGGER, METAL)
        trigger.strap([(0.0015, 0.003), (0.0005, -0.008), (-0.0030, -0.0170), (-0.0085, -0.0255)], 0.0035, 0.0050)
        trigger.finish(root, smooth=SMOOTH_DEGREES)

    @classmethod
    def points(cls):
        return {"muzzle": Vector((0.0, cls.BORE_Y, cls.MUZZLE_Z)), "butt": cls.BUTT}


# ---- both -------------------------------------------------------------------------------------------------------------------------------

def make(gun):
    for ob in list(bpy.context.scene.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    root = bpy.data.objects.new(gun.NAME, None)
    bpy.context.scene.collection.objects.link(root)
    gun.build(root)
    triangles = 0
    for ob in root.children:
        ob.data.transform(Matrix.Scale(gun.SCALE, 4))
        ob.location = ob.location * gun.SCALE
        ob.data.update()
        ob.data.calc_loop_triangles()
        triangles += len(ob.data.loop_triangles)
    print("%s: %d triangles" % (gun.NAME, triangles))
    return root


def export(gun):
    root = make(gun)
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for child in root.children_recursive:
        child.select_set(True)
    glb = os.path.join(WEAPONS, gun.NAME + ".glb")
    bpy.ops.export_scene.gltf(filepath=glb, export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_materials='EXPORT', export_animations=False, export_skins=False)
    points = {name: tuple(p * gun.SCALE) for name, p in gun.points().items()}
    points["scale"] = gun.SCALE
    with open(glb.replace(".glb", ".points.json"), "w") as fh:
        json.dump(points, fh, indent=1)
    print("wrote", glb, points)


def look(gun, folder):
    root = make(gun)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    shading = scene.display.shading
    shading.light, shading.color_type = 'STUDIO', 'MATERIAL'
    shading.show_object_outline = shading.show_cavity = True
    shading.cavity_type = 'BOTH'
    scene.display.render_aa = '16'
    scene.world = scene.world or bpy.data.worlds.new("World")
    scene.world.color = (0.55, 0.62, 0.72)
    scene.render.resolution_x, scene.render.resolution_y = 1400, 800
    camera = bpy.data.objects.new("LookCamera", bpy.data.cameras.new("LookCamera"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    corners = [ob.matrix_basis @ Vector(c) for ob in root.children for c in ob.bound_box]
    low = Vector([min(c[i] for c in corners) for i in range(3)])
    high = Vector([max(c[i] for c in corners) for i in range(3)])
    middle, size = (low + high) * 0.5, (high - low).length
    for name, way in (("right", (1.0, 0.05, 0.0)), ("left", (-1.0, 0.05, 0.0)), ("front", (0.75, 0.35, 0.75))):
        camera.location = middle + U(Vector(way)).normalized() * 4.0
        camera.data.type = 'ORTHO'
        camera.data.ortho_scale = size * 1.12
        camera.rotation_euler = (middle - camera.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(folder, "%s-%s.png" % (gun.NAME, name))
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    for gun in (Pistol, Rifle):
        if "--look" in sys.argv:
            look(gun, sys.argv[sys.argv.index("--look") + 1])
        else:
            export(gun)
