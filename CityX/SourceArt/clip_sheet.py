# A SHEET OF CHECK RENDERS OF EACH CLIP: hand-picked moments across, from the game's camera, the front, the side and close on the face down. Loaded with exec by a move's
# build script, after its clips are baked.
import numpy as np

run(os.path.join(SOURCE_ART, "Firearms", "firearm_render.py"))
PICTURE = 360

# Blender axes: the character faces -Y, its right is -X, up is +Z.
SHEET_VIEWS = (
    ("game", Vector((-0.87, 5.0, 2.9)), Vector((-0.5, -1.0, 1.5)), 50.0),
    ("front", Vector((-2.0, -5.0, 2.2)), Vector((-0.2, 0.0, 1.8)), 32.0),
    ("side", Vector((-6.0, -0.6, 2.1)), Vector((0.0, -0.2, 1.8)), 30.0),
    ("face", Vector((-1.4, -1.9, 2.4)), Vector((-0.1, -0.2, 2.1)), 34.0),
)


def render_sheets(spans, moments, out_dir, show):
    """`spans`: {clip: (first frame, frames)}; `moments`: seconds into each; `show(clip, seconds)` hides and shows what is in the hand."""
    os.makedirs(out_dir, exist_ok=True)
    scene = bpy.context.scene
    _workbench(scene, size=(PICTURE, PICTURE))
    floor = bpy.data.meshes.new("Floor")
    floor.from_pydata([(-12, -12, 0), (12, -12, 0), (12, 12, 0), (-12, 12, 0)], [], [(0, 1, 2, 3)])
    scene.collection.objects.link(bpy.data.objects.new("Floor", floor))
    path = os.path.join(out_dir, "_shot.png")
    for name, (first, frames) in spans.items():
        sheet = np.zeros((PICTURE * len(SHEET_VIEWS), PICTURE * len(moments), 4), dtype=np.float32)
        for i, seconds in enumerate(moments):
            scene.frame_set(first + min(frames - 1, int(round(seconds * FPS))))
            show(name, seconds)
            bpy.context.view_layer.update()
            for row, (_, position, target, fov) in enumerate(SHEET_VIEWS):
                _camera(scene, position, target, fov)
                scene.render.filepath = path
                bpy.ops.render.render(write_still=True)
                shot = bpy.data.images.load(path)
                pixels = np.array(shot.pixels[:], dtype=np.float32).reshape(PICTURE, PICTURE, 4)
                bpy.data.images.remove(shot)
                top = (len(SHEET_VIEWS) - 1 - row) * PICTURE
                sheet[top:top + PICTURE, i * PICTURE:(i + 1) * PICTURE] = pixels
        out = bpy.data.images.new(name, PICTURE * len(moments), PICTURE * len(SHEET_VIEWS), alpha=True)
        out.pixels = sheet.ravel()
        out.filepath_raw = os.path.join(out_dir, name + ".png")
        out.file_format = 'PNG'
        out.save()
    os.remove(path)
    print("rendered to", out_dir)
