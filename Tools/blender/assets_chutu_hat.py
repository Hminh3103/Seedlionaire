"""
Nón lá cho chú Tư (nhân vật Kenney character-medium). Đo đầu nhân vật để nón vừa khít.
Xuất: Assets/Art/Generated/ChuTu_Kenney/ChuTu_Hat.fbx — gốc ở tâm vành nón (đặt lên đỉnh đầu),
cùng đơn vị với character-medium.fbx. Script in ra độ cao đỉnh đầu để Unity gắn nón vào xương Head.

Chạy nền:  blender --background --factory-startup --python Tools/blender/assets_chutu_hat.py
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib

import bpy
from mathutils import Vector

import seedkit as K

importlib.reload(K)

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CHAR = os.path.join(ROOT, "Assets/Art/ThirdParty/Kenney_AnimatedProtagonists/character-medium.fbx")
OUT = os.path.join(ROOT, "Assets/Art/Generated/ChuTu_Kenney/ChuTu_Hat.fbx")

K.reset_scene()
bpy.ops.import_scene.fbx(filepath=CHAR)
mesh = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
arm = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"][0]
pts = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
top = max(p.z for p in pts)
height = top - min(p.z for p in pts)
head_pts = [p for p in pts if p.z > top - height * 0.12]
half_w = max(max(abs(p.x) for p in head_pts), max(abs(p.y) for p in head_pts))
head_bone = arm.matrix_world @ arm.data.bones["Head"].head_local
print(f"[hat] char height {height:.3f}, head top {top:.3f}, head half-width {half_w:.3f}, Head bone {tuple(round(c, 3) for c in head_bone)}")

# xoá nhân vật, chỉ giữ nón
K.reset_scene()
R = half_w * 2.1          # bán kính vành
D = R * 0.55              # chiều cao nón
seat = -half_w * 0.35     # nón ngồi sâu xuống đỉnh đầu một chút
K.SOFT = False
K.cyl("cone", R, D, (0, 0, seat + D / 2), "Hat", verts=20, r2=0.0, bevel=0)
K.cyl("inner", R * 0.97, D * 0.94, (0, 0, seat + D * 0.47 - 0.002), "Straw", verts=20, r2=0.0, bevel=0)
K.torus("rim", R, R * 0.025, (0, 0, seat), "Straw", major=32, minor=6)
for i, f in enumerate((0.33, 0.62)):  # vòng nan tre
    K.torus(f"ring{i}", R * (1 - f), R * 0.012, (0, 0, seat + D * f), "Bamboo", major=28, minor=4)
K.sphere("tip", R * 0.04, (0, 0, seat + D), "Bamboo", subdiv=1)
hat = K.join([o for o in bpy.context.scene.objects if o.type == "MESH"], "ChuTu_Hat")
K.set_origin(hat, (0, 0, 0))
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                         apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, axis_forward="-Z", axis_up="Y",
                         mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print(f"[hat] exported {OUT}  (đặt gốc nón tại độ cao đỉnh đầu {top:.3f} so với chân)")
