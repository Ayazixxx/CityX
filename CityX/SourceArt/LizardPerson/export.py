"""The finished model out of the work folder: a .blend with its textures inside, an .fbx, and the textures at the size the game would use.

args: <work folder> <folder to put them in>
"""
import bpy, sys
S, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.open_mainfile(filepath=S + "/lizard.blend"); bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT + "/LizardPerson.blend", compress=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT + "/LizardPerson.fbx", use_selection=True, add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', path_mode='STRIP')
for name, game, size in (("lizard", "Body", (768, 1792)), ("lizardhand", "Hands", (1024, 1024)), ("tail", "Tail", (512, 1024))):
    for kind in ("colour", "normal"):
        i = bpy.data.images.load(S + "/%s_%s.png" % (name, kind)); i.scale(*size); i.filepath_raw = OUT + "/Lizard%s%s.png" % (game, kind.capitalize()); i.file_format = 'PNG'; i.save()
