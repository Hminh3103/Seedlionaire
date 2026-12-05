"""
Render ảnh xem trước cho model vừa dựng (chạy được ở chế độ nền: blender --background).
Dùng sau script dựng model. Biến môi trường SEED_PREVIEW_OUT = đường dẫn PNG (mặc định cạnh FBX).
Ghép 3 góc nhìn (trước, chéo, trên) thành một ảnh ngang.
"""
import math
import os

import bpy
from mathutils import Vector

out = os.environ.get("SEED_PREVIEW_OUT", r"D:/07. Unity/Projects/Seedlionaire/Temp/preview.png")
target_name = os.environ.get("SEED_PREVIEW_OBJ", "SesamePlant")
obj = bpy.data.objects[target_name]

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "MATERIAL"
scene.display.shading.show_shadows = True
scene.display.shading.show_cavity = True
scene.render.resolution_x = 700
scene.render.resolution_y = 900
scene.render.film_transparent = False
scene.world = scene.world or bpy.data.worlds.new("World")
scene.world.color = (1, 1, 1)
scene.display_settings.display_device = "sRGB"
scene.view_settings.view_transform = "Standard"

# khung bao
corners = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
center = sum(corners, Vector()) / 8
size = max((max(c[i] for c in corners) - min(c[i] for c in corners)) for i in range(3))

cam_data = bpy.data.cameras.get("PreviewCam") or bpy.data.cameras.new("PreviewCam")
cam = bpy.data.objects.get("PreviewCam") or bpy.data.objects.new("PreviewCam", cam_data)
if cam.name not in scene.collection.objects:
    scene.collection.objects.link(cam)
scene.camera = cam
cam_data.lens = 50

views = [("front", 0, 8), ("angle", 50, 25), ("top", 30, 70)]
paths = []
for name, az, el in views:
    d = size * 1.9
    a, e = math.radians(az), math.radians(el)
    cam.location = center + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * d
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    p = out.replace(".png", f"_{name}.png")
    scene.render.filepath = p
    bpy.ops.render.render(write_still=True)
    paths.append(p)

# ghép ngang 3 ảnh
imgs = [bpy.data.images.load(p) for p in paths]
w, h = imgs[0].size
combo = bpy.data.images.new("combo", w * len(imgs), h)
px = [0.0] * (w * len(imgs) * h * 4)
for k, im in enumerate(imgs):
    src = list(im.pixels)
    for y in range(h):
        row = src[y * w * 4:(y + 1) * w * 4]
        start = (y * w * len(imgs) + k * w) * 4
        px[start:start + w * 4] = row
combo.pixels = px
combo.filepath_raw = out
combo.file_format = "PNG"
combo.save()
for p in paths:
    os.remove(p)
print("Preview", out)
