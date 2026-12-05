"""
Dựng chú Tư (người thu mua). Ảnh mẫu: Docs/References/3D_References/6_NhanVat/Buyer_ChuTu.png
Low-poly kiểu khối, cao ~1,7 m, gốc ở chân, mặt hướng -Y.
Phần rời để làm động tác: Head (gốc ở cổ), ArmL / ArmR (gốc ở vai). ArmL (bên +X) cầm sổ.

Chạy nền:  blender --background --factory-startup --python Tools/blender/assets_character.py
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib

import seedkit as K

importlib.reload(K)

THUMBS = r"D:/07. Unity/Projects/Seedlionaire/Temp/thumbs"


def arm(side):
    """side = +1 (bên +X, tay trái của chú, cầm sổ) hoặc -1. Các đoạn nối liền dọc một đường xiên từ vai."""
    import math
    th = math.radians(22)
    sh = (side * 0.25, 0.0, 1.2)  # khớp vai
    d = (side * math.sin(th), 0.0, -math.cos(th))
    at = lambda t, dy=0.0: (sh[0] + d[0] * t, sh[1] + dy, sh[2] + d[2] * t)
    rot = (0, -side * 22, 0)
    parts = [
        K.box(f"sleeve{side}", (0.16, 0.18, 0.2), at(0.07), "Shirt", bevel=0.03, rot=rot),
        K.box(f"upper{side}", (0.105, 0.105, 0.24), at(0.24), "Skin", bevel=0.025, rot=rot),
        K.box(f"fore{side}", (0.1, 0.1, 0.24), at(0.45), "Skin", bevel=0.025, rot=rot),
        K.box(f"hand{side}", (0.085, 0.11, 0.12), at(0.62), "Skin", bevel=0.025, rot=rot),
        K.box(f"thumb{side}", (0.035, 0.04, 0.06), at(0.59, -0.065), "Skin", bevel=0.01, rot=rot),
    ]
    if side > 0:
        nb = at(0.66, -0.03)
        parts.append(K.box("notebook", (0.025, 0.16, 0.2), (nb[0] + 0.06, nb[1], nb[2]), "GreyDark", bevel=0.006, rot=(0, -10, 0)))
        parts.append(K.box("pages", (0.028, 0.14, 0.18), (nb[0] + 0.062, nb[1] - 0.003, nb[2]), "White", bevel=0, rot=(0, -10, 0)))
    a = K.join(parts, "ArmL" if side > 0 else "ArmR")
    K.set_origin(a, sh)
    return a


def head():
    z0 = 1.3  # đáy đầu
    p = []
    p.append(K.cyl("neck", 0.06, 0.1, (0, 0, z0 - 0.02), "Skin", verts=8))
    p.append(K.box("skull", (0.3, 0.28, 0.32), (0, 0, z0 + 0.16), "Skin", bevel=0.05))
    p.append(K.box("jaw", (0.26, 0.24, 0.08), (0, -0.01, z0 + 0.03), "Skin", bevel=0.03))
    p.append(K.box("hairBack", (0.31, 0.15, 0.2), (0, 0.075, z0 + 0.22), "Hair", bevel=0.03))
    for s in (-1, 1):
        p.append(K.box(f"hairSide{s}", (0.03, 0.17, 0.12), (s * 0.15, 0.02, z0 + 0.24), "Hair", bevel=0.01))
        p.append(K.box(f"ear{s}", (0.04, 0.05, 0.07), (s * 0.165, 0.01, z0 + 0.16), "Skin", bevel=0.015))
        p.append(K.box(f"eye{s}", (0.04, 0.012, 0.055), (s * 0.065, -0.142, z0 + 0.19), "Black", bevel=0.008))
        p.append(K.box(f"brow{s}", (0.085, 0.016, 0.028), (s * 0.068, -0.143, z0 + 0.25), "Hair", bevel=0.006, rot=(0, -s * 10, 0)))
        p.append(K.box(f"stache{s}", (0.1, 0.026, 0.045), (s * 0.048, -0.15, z0 + 0.095), "Hair", bevel=0.012, rot=(0, s * 20, 0)))
    p.append(K.box("nose", (0.05, 0.04, 0.06), (0, -0.155, z0 + 0.14), "Skin", bevel=0.015))
    p.append(K.box("mouth", (0.05, 0.01, 0.016), (0, -0.142, z0 + 0.055), "BrickDark", bevel=0.003))
    for s in (-1, 1):  # khoé miệng cong lên: cười
        p.append(K.box(f"smile{s}", (0.03, 0.01, 0.014), (s * 0.034, -0.142, z0 + 0.062), "BrickDark", bevel=0.003, rot=(0, -s * 30, 0)))
        p.append(K.sphere(f"cheek{s}", 0.03, (s * 0.09, -0.13, z0 + 0.12), "Skin", subdiv=2, smooth=True))
    # nón lá
    p.append(K.cyl("hat", 0.36, 0.24, (0, 0, z0 + 0.4), "Hat", verts=14, r2=0.0, bevel=0.0))
    p.append(K.cyl("hatBrim", 0.365, 0.02, (0, 0, z0 + 0.285), "Straw", verts=14, bevel=0.0))
    h = K.join(p, "Head")
    K.set_origin(h, (0, 0, z0 - 0.05))
    h.scale = (1.35, 1.35, 1.35)  # đầu to kiểu hoạt hình như ảnh mẫu
    K.bpy.ops.object.select_all(action="DESELECT")
    h.select_set(True)
    K.bpy.context.view_layer.objects.active = h
    K.bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return h


def buyer():
    # chân + dép
    for s in (-1, 1):
        K.box(f"leg{s}", (0.15, 0.17, 0.66), (s * 0.09, 0, 0.4), "Pants", bevel=0.02)
        K.box(f"foot{s}", (0.12, 0.2, 0.05), (s * 0.1, -0.03, 0.045), "Skin", bevel=0.015)
        K.box(f"sole{s}", (0.14, 0.23, 0.02), (s * 0.1, -0.03, 0.01), "GreyDark", bevel=0.005)
        K.box(f"strap{s}", (0.13, 0.025, 0.03), (s * 0.1, -0.06, 0.07), "Grey", bevel=0.005)
    K.box("hips", (0.34, 0.19, 0.16), (0, 0, 0.72), "Pants", bevel=0.03)
    # áo sơ mi xanh ngắn tay, bỏ ngoài quần
    K.box("shirt", (0.42, 0.24, 0.52), (0, 0, 1.0), "Shirt", bevel=0.04)
    K.box("hem", (0.43, 0.25, 0.04), (0, 0, 0.75), "Shirt", bevel=0.01)
    for s in (-1, 1):
        K.box(f"collar{s}", (0.1, 0.03, 0.07), (s * 0.06, -0.12, 1.24), "Shirt", bevel=0.01, rot=(0, s * 30, 0))
    K.box("placket", (0.02, 0.01, 0.48), (0, -0.121, 0.99), "Shirt", bevel=0)
    for i in range(4):
        K.cyl(f"btn{i}", 0.012, 0.01, (0, -0.126, 1.17 - i * 0.12), "Blue", verts=8, rot=(90, 0, 0), bevel=0)
    K.box("vneck", (0.08, 0.012, 0.06), (0, -0.12, 1.22), "Skin", bevel=0, rot=(0, 45, 0))
    hd = head()
    al, ar = arm(1), arm(-1)
    K.finalize("Buyer_ChuTu", moving=[hd, al, ar])


if __name__ == "__main__":
    K.build_all({"Buyer_ChuTu": buyer}, only=None, thumbs_dir=THUMBS)
