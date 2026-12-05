"""
Dựng 15 máy móc (cấp 2 → 4 cho 5 công đoạn). Ảnh mẫu: Docs/References/3D_References/4_MayMoc/.
Mặt trước máy hướng -Y. Bộ phận quay tách riêng, đặt tên Spin_<trục Unity>_*, Bob_* (xem seedkit.py).

Kích thước khớp chỗ đặt trong game: cấp 2 ~1,1 m, cấp 3 ~1,6 m (+ băng tải), cấp 4 đế 2,2 m, cao ~4,5 m.

Chạy nền:  blender --background --factory-startup --python Tools/blender/assets_machines.py
Chỉ dựng vài máy: SEED_ONLY="Harvest_L2,Pack_L3"
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib

import seedkit as K

importlib.reload(K)

THUMBS = r"D:/07. Unity/Projects/Seedlionaire/Temp/thumbs"


# ======================= Chi tiết dùng chung =======================
def conveyor(p, length, width, loc, axis="Y", legs=True):
    """Băng tải đen có khung và con lăn hai đầu. loc = tâm mặt băng."""
    x, y, z = loc
    if axis == "Y":
        K.box(p + "frame", (width + 0.06, length, 0.08), (x, y, z - 0.05), "GreyDark", bevel=0.01)
        K.box(p + "belt", (width, length + 0.02, 0.03), (x, y, z), "Rubber", bevel=0.008)
        for e in (-1, 1):
            K.cyl(p + "roll", 0.06, width + 0.08, (x, y + e * length / 2, z - 0.03), "Grey", verts=10, rot=(0, 90, 0))
        for i in range(int(length / 0.12)):
            K.box(p + "rib", (width, 0.015, 0.01), (x, y - length / 2 + 0.06 + i * 0.12, z + 0.018), "Black", bevel=0)
        if legs:
            for e in (-1, 1):
                for s in (-1, 1):
                    K.box(p + "leg", (0.05, 0.05, z - 0.05), (x + s * width / 2, y + e * (length / 2 - 0.08), (z - 0.05) / 2), "GreyDark", bevel=0.005)
    else:
        K.box(p + "frame", (length, width + 0.06, 0.08), (x, y, z - 0.05), "GreyDark", bevel=0.01)
        K.box(p + "belt", (length + 0.02, width, 0.03), (x, y, z), "Rubber", bevel=0.008)
        for e in (-1, 1):
            K.cyl(p + "roll", 0.06, width + 0.08, (x + e * length / 2, y, z - 0.03), "Grey", verts=10, rot=(90, 0, 0))
        for i in range(int(length / 0.12)):
            K.box(p + "rib", (0.015, width, 0.01), (x - length / 2 + 0.06 + i * 0.12, y, z + 0.018), "Black", bevel=0)
        if legs:
            for e in (-1, 1):
                for s in (-1, 1):
                    K.box(p + "leg", (0.05, 0.05, z - 0.05), (x + e * (length / 2 - 0.08), y + s * width / 2, (z - 0.05) / 2), "GreyDark", bevel=0.005)


def chimney(p, loc, h=0.45, r=0.09, col="GreyDark"):
    x, y, z = loc
    K.cyl(p + "pipe", r, h, (x, y, z + h / 2), col, verts=10)
    K.cyl(p + "cap", r * 1.35, 0.06, (x, y, z + h), col, verts=10)
    K.cyl(p + "hat", r * 1.5, 0.08, (x, y, z + h + 0.1), "Grey", verts=10, r2=0.01)


def hopper(p, loc, top, bottom, h, col, fill=None):
    """Phễu vuông miệng rộng phía trên. loc = tâm đáy phễu."""
    x, y, z = loc
    K.cyl(p + "hop", bottom * 0.72, h, (x, y, z + h / 2), col, verts=4, r2=top * 0.72, rot=(0, 0, 45), bevel=0.01)
    if fill:
        K.box(p + "fill", (top * 0.9, top * 0.9, 0.02), (x, y, z + h + 0.002), fill, bevel=0)


def funnel(p, loc, top, bottom, h, col="Steel", fill="Seeds"):
    x, y, z = loc
    K.cyl(p + "fun", bottom, h, (x, y, z + h / 2), col, verts=20, r2=top)
    K.torus(p + "rim", top, 0.025, (x, y, z + h), col, major=24, minor=6)
    if fill:
        K.sphere(p + "seed", 1.0, (x, y, z + h - 0.02), fill, subdiv=3, scale=(top * 0.95, top * 0.95, top * 0.3), smooth=True)


def gauge(p, loc, r=0.07, face="-Y"):
    rot = (90, 0, 0) if face in ("-Y", "Y") else (0, 90, 0)
    off = {"-Y": (0, -0.012, 0), "Y": (0, 0.012, 0), "X": (0.012, 0, 0), "-X": (-0.012, 0, 0)}[face]
    K.cyl(p + "ring", r, 0.03, loc, "Steel", verts=12, rot=rot)
    K.cyl(p + "face", r * 0.8, 0.032, tuple(a + b for a, b in zip(loc, off)), "White", verts=12, rot=rot, bevel=0)
    K.box(p + "needle", (0.01, 0.005, r * 0.7) if face in ("-Y", "Y") else (0.005, 0.01, r * 0.7),
          tuple(a + b * 1.4 + c for a, b, c in zip(loc, off, (0.01, 0, 0.02))), "Red", bevel=0, rot=(0, 30, 0) if face in ("-Y", "Y") else (30, 0, 0))


def buttons(p, loc, n=4, face="-Y"):
    cols = ["Red", "Yellow", "GreenBright", "Blue"]
    for i in range(n):
        dx = -0.06 * (n - 1) / 2 + i * 0.06
        pos = (loc[0] + dx, loc[1] - 0.012, loc[2]) if face == "-Y" else (loc[0] + 0.012, loc[1] + dx, loc[2])
        K.cyl(p + f"btn{i}", 0.02, 0.025, pos, cols[i % 4], verts=8, rot=(90, 0, 0) if face == "-Y" else (0, 90, 0), bevel=0.003)


def tech_base(p, r=1.0, h=0.55, col="GreyDark", stripes=True):
    """Đế kỹ thuật bát giác: viền sọc vàng-đen, bu lông, ống, đồng hồ."""
    K.cyl(p + "base", r, h, (0, 0, h / 2), col, verts=8, bevel=0.03, rot=(0, 0, 22.5))
    K.cyl(p + "top", r * 0.86, 0.1, (0, 0, h + 0.05), "Grey", verts=8, bevel=0.02, rot=(0, 0, 22.5))
    if stripes:
        n = 24
        for i in range(n):
            a = i * 2 * math.pi / n
            rr = r * math.cos(math.pi / 8) + 0.004
            b = K.box(p + f"hz{i}", (2 * math.pi * rr / n * 0.95, 0.01, 0.1), (math.cos(a) * rr, math.sin(a) * rr, h * 0.25),
                      "Yellow" if i % 2 else "Black", bevel=0)
            b.rotation_euler = (0, 0, a + math.pi / 2)
    for i in range(8):
        a = i * math.pi / 4
        K.sphere(p + f"bolt{i}", 0.035, (math.cos(a) * r * 0.9, math.sin(a) * r * 0.9, h - 0.04), "Steel", subdiv=1)
    gauge(p + "g", (0.25, -r * math.cos(math.pi / 8) - 0.02, h * 0.62), 0.08)
    buttons(p + "b", (-0.3, -r * math.cos(math.pi / 8) - 0.005, h * 0.62), 3)
    for s in (-1, 1):
        K.torus(p + f"pipe{s}", 0.18, 0.04, (s * r * 0.95, 0, h * 0.45), "Grey", major=12, minor=6, rot=(90, 0, 0))


def orb(name, z, r=0.22):
    K.torus(name + "_halo", r * 1.5, 0.025, (0, 0, z - r * 0.9), "Steel", major=20, minor=6)
    return K.sphere("Bob_" + name, r, (0, 0, z), "Glow", subdiv=2, smooth=True)


def dish(name, z, r, col="Yellow", tilt=0):
    """Chảo/đĩa ăng-ten lõm lên trên, quay quanh trục đứng."""
    parts = [K.cyl(name + "_bowl", r * 0.25, r * 0.28, (0, 0, z), col, verts=16, r2=r, bevel=0.01),
             K.cyl(name + "_mast", 0.04, r * 0.7, (0, 0, z + r * 0.35), "Grey", verts=8),
             K.sphere(name + "_tip", 0.06, (0, 0, z + r * 0.7), "Grey", subdiv=1)]
    for i in range(3):
        a = i * 2 * math.pi / 3
        st = K.cyl(name + f"_st{i}", 0.015, r * 0.8, (math.cos(a) * r * 0.45, math.sin(a) * r * 0.45, z + r * 0.4), "Grey", verts=6)
        st.rotation_euler = (math.sin(a) * -0.6, math.cos(a) * 0.6, 0)
        parts.append(st)
    d = K.join(parts, "Spin_Y_" + name)
    if tilt:
        d.rotation_euler = (math.radians(tilt), 0, 0)
    K.set_origin(d, (0, 0, z))
    return d


def lattice_tower(p, h, w, col, z0=0.0, levels=4):
    """Tháp giàn: 4 cột + giằng chéo."""
    for sx in (-1, 1):
        for sy in (-1, 1):
            K.box(p + "post", (0.08, 0.08, h), (sx * w / 2, sy * w / 2, z0 + h / 2), col, bevel=0.01)
    for k in range(levels + 1):
        z = z0 + k * h / levels
        for s in (-1, 1):
            K.box(p + "hx", (w, 0.05, 0.05), (0, s * w / 2, z), col, bevel=0.005)
            K.box(p + "hy", (0.05, w, 0.05), (s * w / 2, 0, z), col, bevel=0.005)
        if k < levels:
            zc = z + h / levels / 2
            L = math.hypot(w, h / levels)
            ang = math.degrees(math.atan2(h / levels, w))
            for s in (-1, 1):
                K.box(p + "dx", (L, 0.035, 0.035), (0, s * w / 2, zc), col, bevel=0, rot=(0, ang * (1 if k % 2 else -1), 0))
                K.box(p + "dy", (0.035, L, 0.035), (s * w / 2, 0, zc), col, bevel=0, rot=(ang * (1 if k % 2 else -1), 0, 0))


def valve(p, loc, r=0.1, face="-Y"):
    """Van tay quay đỏ."""
    rot = (90, 0, 0) if face in ("-Y", "Y") else (0, 90, 0)
    K.torus(p + "vring", r, r * 0.18, loc, "Red", major=14, minor=6, rot=rot)
    for k in range(2):
        b = K.box(p + f"vsp{k}", (r * 2, r * 0.15, r * 0.15) if face in ("-Y", "Y") else (r * 0.15, r * 2, r * 0.15), loc, "Red", bevel=0.003)
        if face in ("-Y", "Y"):
            b.rotation_euler = (0, math.radians(45 + k * 90), 0)
        else:
            b.rotation_euler = (math.radians(45 + k * 90), 0, 0)
    K.sphere(p + "vhub", r * 0.25, loc, "GreyDark", subdiv=1)


def hose(p, pts, r, col="GreyDark"):
    """Ống mềm đi qua các điểm (đoạn trụ nối khớp cầu)."""
    from mathutils import Vector
    for i in range(len(pts) - 1):
        a, b = Vector(pts[i]), Vector(pts[i + 1])
        d = b - a
        c = K.cyl(p + f"h{i}", r, d.length, tuple((a + b) / 2), col, verts=8, bevel=0)
        c.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
        K.sphere(p + f"j{i}", r, tuple(b), col, subdiv=1, smooth=True)


def vent(p, loc, w, h, face="X", col="GreyDark"):
    """Khe tản nhiệt."""
    n = max(3, int(h / 0.04))
    for i in range(n):
        z = loc[2] - h / 2 + (i + 0.5) * h / n
        if face in ("X", "-X"):
            K.box(p + f"v{i}", (0.015, w, h / n * 0.45), (loc[0], loc[1], z), col, bevel=0.002)
        else:
            K.box(p + f"v{i}", (w, 0.015, h / n * 0.45), (loc[0], loc[1], z), col, bevel=0.002)


def sack(p, loc, s=1.0):
    x, y, z = loc
    K.sphere(p + "sack", 0.09 * s, (x, y, z + 0.08 * s), "Straw", subdiv=2, scale=(1, 0.9, 1.1))
    K.cyl(p + "tie", 0.03 * s, 0.04 * s, (x, y, z + 0.18 * s), "Rope", verts=8)


def pack(p, loc, s=1.0, col="Plastic"):
    x, y, z = loc
    K.box(p + "pk", (0.1 * s, 0.03 * s, 0.13 * s), (x, y, z + 0.065 * s), col, bevel=0.008)
    K.box(p + "lb", (0.07 * s, 0.032 * s, 0.05 * s), (x, y - 0.001, z + 0.06 * s), "Gold", bevel=0)


def fan_blades(name, r, loc, axis="Y", n=4, col="GreyDark"):
    """Cánh quạt quay; axis = trục quay trong Blender."""
    x, y, z = loc
    parts = [K.cyl(name + "_hub", r * 0.2, 0.06, loc, "Steel", verts=10, rot=(90, 0, 0) if axis == "Y" else ((0, 90, 0) if axis == "X" else None))]
    for i in range(n):
        a = i * 360 / n
        if axis == "Y":
            b = K.box(name + f"_b{i}", (r * 0.85, 0.015, r * 0.32), (x, y, z), col, bevel=0.005)
            b.rotation_euler = (math.radians(15), math.radians(a), 0)
            b.location = (x + math.cos(math.radians(a)) * r * 0.45, y, z - math.sin(math.radians(a)) * r * 0.45)
        elif axis == "Z":
            b = K.box(name + f"_b{i}", (r * 0.85, r * 0.32, 0.015), (x, y, z), col, bevel=0.005)
            b.rotation_euler = (math.radians(15), 0, math.radians(a))
            b.location = (x + math.cos(math.radians(a)) * r * 0.45, y + math.sin(math.radians(a)) * r * 0.45, z)
        else:
            b = K.box(name + f"_b{i}", (0.015, r * 0.85, r * 0.32), (x, y, z), col, bevel=0.005)
            b.rotation_euler = (math.radians(a), 0, math.radians(15))
            b.location = (x, y + math.cos(math.radians(a)) * r * 0.45, z + math.sin(math.radians(a)) * r * 0.45)
        parts.append(b)
    o = K.join(parts, name)
    K.set_origin(o, loc)
    return o


def spin_gear(name, r, loc, axis="Y", col="Yellow", teeth=10):
    rot = (90, 0, 0) if axis == "Y" else ((0, 90, 0) if axis == "X" else (0, 0, 0))
    g = K.gear(name, r, 0.05, loc, col, teeth=teeth, rot=rot)
    K.set_origin(g, loc)
    return g


# ======================= GẶT (xanh lá) =======================
def harvest_l2():
    """Máy gặt mini: thân tròn trịa, cabin kính, cuộn gặt vàng phía trước (quay)."""
    K.box("body", (0.8, 0.9, 0.5), (0, 0.1, 0.55), "Green", bevel=0.06)
    K.box("cab", (0.6, 0.5, 0.45), (0, -0.05, 1.03), "Green", bevel=0.05)
    K.box("roof", (0.68, 0.58, 0.06), (0, -0.05, 1.28), "GreenDark", bevel=0.02)
    K.box("winF", (0.5, 0.02, 0.32), (0, -0.305, 1.04), "Glass", bevel=0.01)
    for s in (-1, 1):
        K.box("winS", (0.02, 0.38, 0.3), (s * 0.305, -0.05, 1.04), "Glass", bevel=0.01)
    K.box("tank", (0.55, 0.4, 0.25), (0, 0.42, 0.93), "GreenDark", bevel=0.03)
    K.cyl("pipe", 0.05, 0.6, (0.42, 0.45, 1.05), "Green", verts=8, rot=(0, 70, 0))
    chimney("ch", (-0.25, 0.42, 0.8), h=0.3, r=0.04)
    K.box("light", (0.08, 0.03, 0.05), (0.25, -0.36, 0.7), "Yellow", bevel=0.01)
    for s in (-1, 1):
        K.wheel(f"wF{s}", 0.27, 0.16, (s * 0.5, -0.15, 0.27))
        K.wheel(f"wR{s}", 0.18, 0.12, (s * 0.45, 0.45, 0.18))
    # bàn cắt + cuộn gặt
    K.box("header", (1.15, 0.3, 0.12), (0, -0.65, 0.18), "GreenDark", bevel=0.02)
    K.box("headerBack", (1.15, 0.05, 0.3), (0, -0.52, 0.3), "GreenDark", bevel=0.01)
    for s in (-1, 1):
        K.box("side", (0.05, 0.35, 0.35), (s * 0.58, -0.66, 0.38), "Yellow", bevel=0.01)
    parts = [K.cyl("reelAxle", 0.03, 1.1, (0, -0.7, 0.42), "Yellow", verts=8, rot=(0, 90, 0))]
    for k in range(5):
        a = k * 2 * math.pi / 5
        parts.append(K.cyl(f"bar{k}", 0.02, 1.05, (0, -0.7 + math.cos(a) * 0.15, 0.42 + math.sin(a) * 0.15), "Yellow", verts=6, rot=(0, 90, 0)))
    for x in (-0.45, 0, 0.45):
        parts.append(K.torus(f"disc{x}", 0.15, 0.015, (x, -0.7, 0.42), "Yellow", major=10, minor=4, rot=(0, 90, 0)))
    reel = K.join(parts, "Spin_X_Reel")
    K.set_origin(reel, (0, -0.7, 0.42))
    K.finalize("Harvest_L2", moving=[reel])


def harvest_l3():
    """Máy gặt đập liên hợp: thân lớn, cabin trắng kính, thùng chứa, ống khói, bánh răng hông (quay)."""
    K.box("body", (1.2, 1.4, 0.8), (0, 0.15, 0.85), "Green", bevel=0.06)
    K.box("tank", (1.0, 0.9, 0.4), (0, 0.35, 1.45), "GreenDark", bevel=0.04)
    K.box("tankStripe", (1.02, 0.92, 0.06), (0, 0.35, 1.36), "Yellow", bevel=0)
    K.box("cab", (0.8, 0.6, 0.6), (0, -0.4, 1.55), "Green", bevel=0.05)
    K.box("winF", (0.7, 0.02, 0.45), (0, -0.71, 1.56), "White", bevel=0.01)
    K.box("winF2", (0.6, 0.025, 0.35), (0, -0.715, 1.58), "Glass", bevel=0.01)
    for s in (-1, 1):
        K.box("winS", (0.02, 0.45, 0.4), (s * 0.405, -0.4, 1.56), "Glass", bevel=0.01)
    K.box("roof", (0.9, 0.7, 0.07), (0, -0.4, 1.89), "GreenDark", bevel=0.02)
    K.cyl("pipe", 0.07, 0.9, (0.65, 0.5, 1.55), "Green", verts=8, rot=(0, 75, 0))
    K.cyl("pipeEnd", 0.08, 0.2, (1.08, 0.5, 1.62), "Green", verts=8, rot=(0, 120, 0))
    chimney("ch", (-0.4, 0.55, 1.65), h=0.4, r=0.06)
    K.box("lamp", (0.08, 0.08, 0.06), (0.3, -0.4, 1.96), "Orange", bevel=0.01)
    for s in (-1, 1):
        K.wheel(f"wF{s}", 0.5, 0.3, (s * 0.74, -0.25, 0.5))
        K.wheel(f"wR{s}", 0.26, 0.18, (s * 0.65, 0.65, 0.26))
    K.box("header", (1.8, 0.45, 0.14), (0, -1.0, 0.22), "GreenDark", bevel=0.02)
    K.box("headerBack", (1.8, 0.06, 0.4), (0, -0.8, 0.38), "GreenDark", bevel=0.01)
    for i in range(7):
        K.cyl(f"div{i}", 0.04, 0.3, (-0.81 + i * 0.27, -1.25, 0.24), "Yellow", verts=6, r2=0.005, rot=(-80, 0, 0))
    K.box("feeder", (0.6, 0.4, 0.3), (0, -0.65, 0.5), "Green", bevel=0.03)
    for s in (-1, 1):
        K.box(f"reelArm{s}", (0.06, 0.55, 0.06), (s * 0.85, -0.95, 0.62), "GreenDark", bevel=0.01, rot=(-25, 0, 0))
    rparts = [K.cyl("reelAxle", 0.035, 1.7, (0, -1.15, 0.5), "Yellow", verts=8, rot=(0, 90, 0))]
    for k in range(6):
        a = k * 2 * math.pi / 6
        rparts.append(K.cyl(f"rbar{k}", 0.022, 1.65, (0, -1.15 + math.cos(a) * 0.2, 0.5 + math.sin(a) * 0.2), "Yellow", verts=6, rot=(0, 90, 0)))
    for x in (-0.75, -0.25, 0.25, 0.75):
        rparts.append(K.torus(f"rdisc{x}", 0.2, 0.018, (x, -1.15, 0.5), "Yellow", major=12, minor=4, rot=(0, 90, 0)))
    reel = K.join(rparts, "Spin_X_Reel")
    K.set_origin(reel, (0, -1.15, 0.5))
    K.box("grille", (0.5, 0.02, 0.25), (0, -0.715, 1.2), "GreyDark", bevel=0.01)
    vent("vt", (0.61, -0.1, 0.75), 0.4, 0.3, face="X")
    K.box("ladder", (0.04, 0.04, 0.9), (-0.62, -0.55, 0.75), "GreyDark", bevel=0.005)
    for z in (0.45, 0.75, 1.05):
        K.box("rung", (0.04, 0.2, 0.03), (-0.62, -0.45, z), "GreyDark", bevel=0.004)
    gears = [spin_gear("Spin_X_Gear1", 0.2, (0.62, 0.15, 1.0), axis="X", col="Grey"),
             spin_gear("Spin_X_Gear2", 0.13, (0.62, 0.42, 0.78), axis="X", col="Grey", teeth=8)]
    K.finalize("Harvest_L3", moving=gears + [reel])


def harvest_l4():
    """Máy gặt vệ tinh: đế kỹ thuật, tháp xanh xoay, đĩa vàng xoay, quả cầu sáng nhấp nhô."""
    tech_base("tb", 1.2, 0.6)
    valve("va", (-0.6, -1.13, 0.35), 0.09)
    tparts = []
    for k in range(5):
        z = 0.65 + k * 0.5
        tparts.append(K.cyl(f"seg{k}", 0.56 - k * 0.035, 0.46, (0, 0, z + 0.23), "Green" if k % 2 == 0 else "GreenBright", verts=10, bevel=0.02))
        tparts.append(K.torus(f"band{k}", 0.57 - k * 0.035, 0.045, (0, 0, z + 0.47), "GreyDark", major=16, minor=6))
        for i in range(4):
            a = i * math.pi / 2 + k * 0.4
            tparts.append(K.box(f"win{k}{i}", (0.1, 0.04, 0.16), (math.cos(a) * (0.56 - k * 0.035), math.sin(a) * (0.56 - k * 0.035), z + 0.23),
                                "Glow" if (i + k) % 3 == 0 else "GreenDark", bevel=0.01, rot=(0, 0, math.degrees(a) + 90)))
    for s in (-1, 1):
        tparts.append(K.cyl(f"sideDish{s}", 0.03, 0.2, (s * 0.62, 0, 2.0), "Grey", verts=8, r2=0.2, rot=(0, -s * 90, 0)))
        tparts.append(K.torus(f"pipe{s}", 0.25, 0.05, (s * 0.5, 0, 1.2), "GreyDark", major=12, minor=6, rot=(90, 0, 0)))
    tparts.append(K.torus("balcony", 0.68, 0.04, (0, 0, 2.15), "GreyDark", major=24, minor=6))
    tower = K.join(tparts, "Spin_Y_Tower")
    K.set_origin(tower, (0, 0, 0.65))
    d = dish("Dish", 3.25, 0.95, "Yellow", tilt=25)
    o = orb("Orb", 4.3)
    K.cyl("beam", 0.05, 1.0, (0, 0, 3.75), "Glow", verts=8)
    K.finalize("Harvest_L4", moving=[tower, d, o])


# ======================= TUỐT (xanh dương) =======================
def thresh_l2():
    """Máy tuốt mè: thân thép, đai xanh, phễu đầy cây mè, bánh đà bên hông (quay), máng ra hạt."""
    for sx in (-1, 1):
        for sy in (-1, 1):
            K.box("leg", (0.08, 0.08, 0.2), (sx * 0.33, sy * 0.28, 0.1), "GreyDark", bevel=0.01)
    K.box("body", (0.78, 0.68, 0.55), (0, 0, 0.47), "Steel", bevel=0.04)
    K.box("band", (0.8, 0.7, 0.14), (0, 0, 0.5), "Blue", bevel=0.02)
    hopper("hp", (0, 0, 0.74), 0.7, 0.42, 0.32, "Steel")
    rng = random.Random(2)
    for i in range(16):
        c = K.cyl(f"stalk{i}", 0.012, rng.uniform(0.25, 0.4), (rng.uniform(-0.2, 0.2), rng.uniform(-0.18, 0.18), 1.12), "Straw", verts=5, bevel=0)
        c.rotation_euler = (math.radians(rng.uniform(-25, 25)), math.radians(rng.uniform(-25, 25)), 0)
    K.box("chute", (0.22, 0.25, 0.06), (0, -0.42, 0.3), "SteelDark", bevel=0.01, rot=(-25, 0, 0))
    K.cyl("seedPile", 0.13, 0.06, (0, -0.55, 0.03), "Seeds", verts=10, r2=0.03, bevel=0)
    K.cyl("axle", 0.05, 0.12, (0.43, 0, 0.5), "GreyDark", verts=8, rot=(0, 90, 0))
    parts = [K.torus("rim", 0.3, 0.035, (0.5, 0, 0.5), "SteelDark", major=24, minor=6, rot=(0, 90, 0)),
             K.cyl("hub", 0.07, 0.08, (0.5, 0, 0.5), "GreyDark", verts=8, rot=(0, 90, 0))]
    for k in range(6):
        a = k * math.pi / 3
        s = K.box(f"spoke{k}", (0.03, 0.03, 0.56), (0.5, 0, 0.5), "SteelDark", bevel=0)
        s.rotation_euler = (a, 0, 0)
        parts.append(s)
    parts.append(K.cyl("crank", 0.025, 0.15, (0.56, 0.22, 0.6), "Red", verts=6, rot=(0, 90, 0)))
    w = K.join(parts, "Spin_X_Flywheel")
    K.set_origin(w, (0.5, 0, 0.5))
    K.finalize("Thresh_L2", moving=[w])


def thresh_l3():
    """Dây chuyền tuốt: vỏ xanh khối hộp, ống khói, 2 bánh răng vàng phía trước (quay), bảng điều khiển, băng tải bao mè."""
    K.box("body", (1.3, 1.1, 1.2), (0, 0.15, 0.7), "Blue", bevel=0.06)
    K.box("top", (1.0, 0.8, 0.2), (0, 0.2, 1.4), "Blue", bevel=0.04)
    for i, (x, z) in enumerate(((-0.35, 0.95), (0.35, 0.95), (-0.35, 0.45), (0.35, 0.45))):
        K.box(f"panel{i}", (0.45, 0.02, 0.35), (x + 0.0, -0.41, z), "BlueDark", bevel=0.01)
    K.box("door", (0.6, 0.06, 0.45), (0.05, -0.42, 0.3), "Black", bevel=0.02)
    chimney("ch", (0, 0.35, 1.5), h=0.35, r=0.1, col="Blue")
    K.box("ctrl", (0.1, 0.55, 0.5), (0.7, -0.05, 0.85), "White", bevel=0.03)
    buttons("bt", (0.755, -0.05, 0.95), 4, face="X")
    K.box("screen", (0.02, 0.3, 0.12), (0.752, -0.05, 0.78), "Glow", bevel=0.005)
    gauge("cg", (0.755, 0.12, 0.95), 0.05, face="X")
    hose("hs", [(0.7, 0.4, 1.3), (0.75, 0.55, 1.1), (0.72, 0.6, 0.6)], 0.035, "BlueDark")
    for i, x in enumerate((-0.35, 0.35)):
        K.box(f"handle{i}", (0.1, 0.03, 0.025), (x, -0.43, 0.75), "Steel", bevel=0.005)
    conveyor("cv", 1.0, 0.5, (0.05, -0.9, 0.38), axis="Y")
    for i, y in enumerate((-0.7, -0.95, -1.2)):
        sack(f"s{i}", (0.05 + (i - 1) * 0.06, y, 0.4))
    gears = [spin_gear("Spin_Z_Gear1", 0.2, (-0.3, -0.45, 1.05), axis="Y"),
             spin_gear("Spin_Z_Gear2", 0.15, (0.0, -0.45, 1.18), axis="Y", teeth=8)]
    K.finalize("Thresh_L3", moving=gears)


def thresh_l4():
    """Lốc xoáy tuốt mè: đế tối có ống, ống kính xanh chứa lốc xoáy cây mè (quay), nắp vàng có quạt (quay), quả cầu sáng."""
    tech_base("tb", 1.05, 0.6, col="GreyDark")
    K.cyl("glass", 0.72, 1.9, (0, 0, 0.7 + 0.95), "Glass", verts=20, bevel=0)
    K.torus("ringLow", 0.74, 0.06, (0, 0, 0.72), "BlueDark", major=24, minor=6)
    K.torus("ringHigh", 0.74, 0.06, (0, 0, 2.6), "BlueDark", major=24, minor=6)
    for s in (-1, 1):
        K.torus(f"sidePipe{s}", 0.25, 0.05, (s * 0.85, 0, 0.95), "Grey", major=12, minor=6, rot=(90, 0, 0))
    K.cyl("pool", 0.7, 0.12, (0, 0, 0.76), "Blue", verts=20, bevel=0.01)
    for s in (-1, 1):
        valve(f"va{s}", (s * 0.75, -0.75, 0.4), 0.09)
    hose("hs", [(-0.9, 0.3, 0.4), (-1.0, 0.3, 1.0), (-0.75, 0.3, 1.2)], 0.04, "Grey")
    rng = random.Random(4)
    tparts = []
    for k in range(9):
        z = 0.85 + k * 0.19
        r = 0.12 + k * 0.05
        tparts.append(K.torus(f"tw{k}", r, 0.025 + k * 0.004, (math.cos(k) * 0.04, math.sin(k) * 0.04, z), "White", major=14, minor=4))
    for i in range(10):
        a = rng.uniform(0, 2 * math.pi)
        z = rng.uniform(1.0, 2.4)
        st = K.cyl(f"fly{i}", 0.012, 0.22, (math.cos(a) * 0.3, math.sin(a) * 0.3, z), "Leaf", verts=5, bevel=0)
        st.rotation_euler = (rng.uniform(0, 3), rng.uniform(0, 3), 0)
        tparts.append(st)
    tornado = K.join(tparts, "Spin_Y_Tornado")
    K.set_origin(tornado, (0, 0, 1.6))
    K.cyl("lid", 0.8, 0.22, (0, 0, 2.75), "Yellow", verts=20, bevel=0.03)
    fan = fan_blades("Spin_Y_Fan", 0.6, (0, 0, 2.9), axis="Z", n=8, col="YellowDark" if False else "Gold")
    o = orb("Orb", 3.5)
    K.finalize("Thresh_L4", moving=[tornado, fan, o])


# ======================= SẢY (vàng) =======================
def winnow_l2():
    """Quạt sảy điện: vỏ trắng viền vàng, lồng quạt to phía trước (cánh quay), phễu vàng, khay hứng hạt, mô-tơ hông."""
    K.box("body", (0.7, 0.6, 0.75), (0, 0.05, 0.5), "White", bevel=0.05)
    for s in (-1, 1):
        K.box("sidePanel", (0.03, 0.62, 0.77), (s * 0.36, 0.05, 0.5), "Yellow", bevel=0.02)
    K.box("foot", (0.8, 0.7, 0.1), (0, 0.05, 0.05), "Yellow", bevel=0.02)
    K.torus("grille", 0.27, 0.035, (0, -0.26, 0.58), "Steel", major=24, minor=6, rot=(90, 0, 0))
    for i in range(3):
        K.box(f"gbar{i}", (0.52, 0.012, 0.015), (0, -0.27, 0.58), "Steel", bevel=0, rot=(0, i * 60, 0))
    K.torus("grilleIn", 0.15, 0.01, (0, -0.27, 0.58), "Steel", major=16, minor=4, rot=(90, 0, 0))
    K.cyl("fanBack", 0.27, 0.04, (0, -0.22, 0.58), "Black", verts=20, rot=(90, 0, 0), bevel=0)
    fan = fan_blades("Spin_Z_Fan", 0.24, (0, -0.24, 0.58), axis="Y", n=4, col="Grey")
    hopper("hp", (0, 0.1, 0.88), 0.55, 0.3, 0.3, "Yellow", fill="Seeds")
    K.box("tray", (0.5, 0.3, 0.08), (0, -0.35, 0.14), "Yellow", bevel=0.02)
    K.box("trayIn", (0.44, 0.24, 0.02), (0, -0.35, 0.18), "Seeds", bevel=0)
    K.cyl("motor", 0.13, 0.25, (0.48, 0.15, 0.5), "GreyDark", verts=12, rot=(0, 90, 0))
    K.box("switch", (0.02, 0.06, 0.08), (0.37, -0.15, 0.3), "Black", bevel=0.005)
    K.finalize("Winnow_L2", moving=[fan])


def winnow_l3():
    """Đường hầm gió: thân ống vàng nằm ngang trên giá có bánh, 3 quạt bên hông (quay), ống khói, phễu, băng tải dưới."""
    for sx in (-1, 1):
        for sy in (-1, 1):
            K.box("leg", (0.06, 0.06, 0.6), (sx * 0.7, sy * 0.28, 0.35), "Steel", bevel=0.008)
            K.wheel(f"caster{sx}{sy}", 0.06, 0.04, (sx * 0.7, sy * 0.28, 0.06), axis="X")
    for sy in (-1, 1):
        K.box("rail", (1.5, 0.05, 0.05), (sx * 0, sy * 0.28, 0.62), "Steel", bevel=0.005)
    K.cyl("tube", 0.38, 1.4, (0, 0, 1.0), "Yellow", verts=16, rot=(0, 90, 0))
    for s in (-1, 1):
        K.sphere(f"cap{s}", 0.38, (s * 0.7, 0, 1.0), "Yellow", subdiv=2, scale=(0.5, 1, 1))
        K.torus(f"band{s}", 0.39, 0.025, (s * 0.55, 0, 1.0), "Gold", major=20, minor=5, rot=(0, 90, 0))
    fans = []
    for i, x in enumerate((-0.4, 0.0, 0.4)):
        K.torus(f"fring{i}", 0.13, 0.025, (x, -0.38, 1.0), "Steel", major=16, minor=5, rot=(90, 0, 0))
        K.cyl(f"fback{i}", 0.13, 0.02, (x, -0.37, 1.0), "Black", verts=14, rot=(90, 0, 0), bevel=0)
        fans.append(fan_blades(f"Spin_Z_Fan{i + 1}", 0.12, (x, -0.395, 1.0), axis="Y", n=4, col="GreyDark"))
    chimney("ch", (-0.35, 0, 1.33), h=0.4, r=0.06, col="Steel")
    hopper("hp", (0.6, 0, 1.3), 0.4, 0.2, 0.25, "Yellow")
    K.box("ctrl", (0.25, 0.04, 0.18), (0.35, -0.36, 1.25), "GreyDark", bevel=0.01)
    buttons("bt", (0.35, -0.385, 1.25), 3)
    conveyor("cv", 1.2, 0.35, (0, 0, 0.4), axis="X", legs=False)
    K.finalize("Winnow_L3", moving=fans)


def winnow_l4():
    """Máy sảy phản trọng lực: đế kỹ thuật, tháp giàn vàng, cột sáng hạt bay lên, vòng trên có quạt (quay), quả cầu sáng."""
    tech_base("tb", 1.0, 0.55)
    lattice_tower("lt", 2.4, 0.9, "Yellow", z0=0.65, levels=4)
    K.cyl("column", 0.25, 2.3, (0, 0, 0.65 + 1.15), "GlowYellow", verts=12, bevel=0)
    for i in range(40):
        a = i * 0.5
        K.sphere(f"spiral{i}", 0.05, (math.cos(a) * 0.3, math.sin(a) * 0.3, 0.75 + i * 0.055), "Gold", subdiv=1)
    for s in (-1, 1):
        hose(f"hs{s}", [(s * 0.7, -0.4, 0.5), (s * 0.85, -0.4, 0.9), (s * 0.5, -0.4, 1.0)], 0.04, "Grey")
    rng = random.Random(8)
    for i in range(14):
        K.sphere(f"fseed{i}", 0.03, (rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), rng.uniform(0.9, 2.9)), "Seeds", subdiv=1)
    K.torus("topRing", 0.6, 0.06, (0, 0, 3.1), "GreyDark", major=24, minor=6)
    for s in (-1, 1):
        K.box("arm", (0.1, 0.1, 0.25), (s * 0.6, 0, 3.0), "Gold", bevel=0.01)
    fan = fan_blades("Spin_Y_Fan", 0.55, (0, 0, 3.12), axis="Z", n=6, col="Steel")
    o = orb("Orb", 3.7)
    K.finalize("Winnow_L4", moving=[fan, o])


# ======================= RANG (đỏ cam) =======================
def roast_l2():
    """Lò rang quay: trống cam nằm ngang (quay) trên khung đen, đồng hồ, tay quay, bếp lửa xanh, khay mè rang."""
    for sx in (-1, 1):
        for sy in (-1, 1):
            K.box("leg", (0.05, 0.05, 0.6), (sx * 0.4, sy * 0.3, 0.3), "Black", bevel=0.005, rot=(sy * -8, sx * 8, 0))
    for sx in (-1, 1):
        K.box("cross", (0.05, 0.65, 0.05), (sx * 0.42, 0, 0.55), "Black", bevel=0.005)
        K.box("brace", (0.05, 0.6, 0.04), (sx * 0.4, 0, 0.15), "Black", bevel=0.005)
    parts = [K.cyl("drum", 0.32, 0.8, (0, 0, 0.82), "Orange", verts=14, rot=(0, 90, 0))]
    for x in (-0.25, 0, 0.25):
        parts.append(K.torus(f"rib{x}", 0.325, 0.02, (x, 0, 0.82), "OrangeDark", major=14, minor=4, rot=(0, 90, 0)))
    parts.append(K.cyl("mouth", 0.25, 0.04, (-0.41, 0, 0.82), "Soot", verts=14, rot=(0, 90, 0), bevel=0))
    drum = K.join(parts, "Spin_X_Drum")
    K.set_origin(drum, (0, 0, 0.82))
    K.cyl("axle", 0.035, 1.05, (0.05, 0, 0.82), "Black", verts=8, rot=(0, 90, 0))
    K.box("crank", (0.03, 0.03, 0.2), (0.58, 0, 0.75), "Black", bevel=0.005)
    K.cyl("crankKnob", 0.025, 0.1, (0.62, 0, 0.66), "Black", verts=6, rot=(0, 90, 0))
    gauge("gg", (0.15, -0.36, 1.18), 0.07)
    K.box("gaugeArm", (0.02, 0.02, 0.18), (0.15, -0.34, 1.08), "Black", bevel=0)
    K.cyl("burner", 0.16, 0.05, (0, 0, 0.42), "GreyDark", verts=12)
    for i in range(6):
        a = i * math.pi / 3
        K.cyl(f"flame{i}", 0.035, 0.12, (math.cos(a) * 0.1, math.sin(a) * 0.1, 0.5), "FlameBlue", verts=5, r2=0.005, bevel=0)
    K.box("tray", (0.35, 0.3, 0.08), (-0.6, -0.15, 0.04), "WoodDark", bevel=0.01, rot=(0, 0, 15))
    K.cyl("trayPile", 0.13, 0.07, (-0.6, -0.15, 0.1), "Roasted", verts=10, r2=0.05, bevel=0)
    K.cyl("spill", 0.08, 0.2, (-0.48, -0.05, 0.6), "Roasted", verts=8, r2=0.03, bevel=0, rot=(0, -30, 0))
    K.finalize("Roast_L2", moving=[drum])


def roast_l3():
    """Lò rang băng tải: hộp lò cam có cửa sổ phát sáng, ống khói, 2 bánh răng vàng (quay), băng tải xuyên qua."""
    K.box("oven", (1.0, 0.9, 0.85), (0, 0.05, 0.75), "Orange", bevel=0.06)
    K.box("trim", (1.02, 0.92, 0.08), (0, 0.05, 1.12), "OrangeDark", bevel=0.02)
    K.box("tunnel", (1.04, 0.6, 0.35), (0, 0.05, 0.47), "Black", bevel=0.02)
    K.box("window", (0.4, 0.03, 0.25), (0.15, -0.41, 0.88), "OvenGlow", bevel=0.01)
    for i in range(3):
        K.box(f"winBar{i}", (0.012, 0.035, 0.24), (0.03 + i * 0.12, -0.415, 0.88), "OrangeDark", bevel=0)
    gauge("gg", (-0.3, -0.42, 0.95), 0.06)
    vent("vt", (0.51, 0.05, 0.8), 0.5, 0.25, face="X")
    K.box("winFrame", (0.46, 0.025, 0.31), (0.15, -0.405, 0.88), "OrangeDark", bevel=0.01)
    chimney("ch", (-0.2, 0.2, 1.17), h=0.4, r=0.09)
    conveyor("cv", 2.0, 0.6, (0, 0.05, 0.36), axis="X", legs=False)
    for e in (-1, 1):
        K.box(f"cvSide{e}", (2.0, 0.05, 0.2), (0, 0.05 + e * 0.33, 0.25), "Black", bevel=0.02)
        for k in range(5):
            K.cyl(f"cvw{e}{k}", 0.07, 0.06, (-0.9 + k * 0.45, 0.05 + e * 0.36, 0.2), "GreyDark", verts=10, rot=(90, 0, 0))
    for i, x in enumerate((-0.8, 0.75, 0.9)):
        K.cyl(f"pile{i}", 0.07, 0.05, (x, 0.05, 0.44), "Roasted", verts=8, r2=0.02, bevel=0)
    gears = [spin_gear("Spin_Z_Gear1", 0.14, (-0.25, -0.43, 0.58), axis="Y"),
             spin_gear("Spin_Z_Gear2", 0.11, (-0.03, -0.43, 0.62), axis="Y", teeth=8)]
    K.finalize("Roast_L3", moving=gears)


def roast_l4():
    """Lò rang mặt trời: đế máy có đồng hồ và ống, tháp giàn đỏ, chảo gương lớn (quay), tia nắng, quả cầu sáng."""
    K.box("base", (1.8, 1.4, 0.55), (0, 0, 0.3), "GreyDark", bevel=0.05)
    K.box("baseTop", (1.6, 1.2, 0.1), (0, 0, 0.62), "Grey", bevel=0.02)
    for i, x in enumerate((-0.55, -0.25, 0.05)):
        gauge(f"g{i}", (x, -0.71, 0.35), 0.08)
    hopper("hb", (0.55, -0.25, 0.67), 0.5, 0.3, 0.3, "SteelDark", fill="Roasted")
    for i, col in enumerate(("Red", "Blue", "Yellow")):
        hose(f"w{i}", [(-0.7 + i * 0.1, -0.72, 0.3), (-0.7 + i * 0.1, -0.85, 0.15), (-0.5 + i * 0.1, -0.85, 0.03)], 0.025, col)
    valve("va", (0.4, -0.72, 0.35), 0.08)
    lattice_tower("lt", 2.2, 0.6, "OrangeDark", z0=0.67, levels=4)
    gear_ = spin_gear("Spin_X_Gear", 0.16, (0.38, 0, 2.6), axis="X", col="GreyDark")
    parts = []
    r = 1.0
    parts.append(K.cyl("mirror", r * 0.2, r * 0.32, (0, 0, 3.16), "White", verts=24, r2=r, bevel=0.01))
    parts.append(K.torus("mirrorRim", r, 0.04, (0, 0, 3.32), "GreyDark", major=24, minor=6))
    for ring in (0.45, 0.8):
        for i in range(12):
            a = (i + ring) * math.pi / 6
            parts.append(K.box(f"facet{ring}{i}", (r * 0.22, r * 0.18, 0.015),
                               (math.cos(a) * r * ring, math.sin(a) * r * ring, 3.18 + 0.15 * ring), "Mirror", bevel=0,
                               rot=(0, -12 * ring, math.degrees(a))))
    parts.append(K.cyl("mast", 0.04, 0.7, (0, 0, 3.6), "Grey", verts=8))
    m = K.join(parts, "Spin_Y_Mirror")
    m.rotation_euler = (math.radians(50), 0, 0)
    K.set_origin(m, (0, 0, 3.0))
    K.cyl("beam", 0.07, 1.3, (0, -0.55, 3.45), "Beam", verts=8, rot=(50, 0, 0))
    o = orb("Orb", 4.3, r=0.2)
    K.finalize("Roast_L4", moving=[gear_, m, o])


# ======================= ĐÓNG GÓI (tím) =======================
def pack_l2():
    """Máy đóng gói: thân tím, phễu thép đầy mè, dải ép đỏ, bánh xe hông (quay), máng ra gói."""
    K.box("body", (0.75, 0.65, 0.75), (0, 0.05, 0.42), "Purple", bevel=0.05)
    K.box("foot", (0.8, 0.7, 0.06), (0, 0.05, 0.03), "PurpleDark", bevel=0.02)
    funnel("fn", (0, 0.05, 0.8), 0.33, 0.1, 0.4)
    K.cyl("neck", 0.08, 0.1, (0, 0.05, 0.82), "Gold", verts=10)
    for z in (0.62, 0.5):
        K.box(f"press{z}", (0.62, 0.05, 0.05), (0, -0.29, z), "Red", bevel=0.01)
    K.box("pressBlock", (0.4, 0.08, 0.12), (0, -0.3, 0.56), "GreyDark", bevel=0.01)
    K.box("chute", (0.28, 0.3, 0.04), (0, -0.42, 0.2), "PurpleDark", bevel=0.01, rot=(-20, 0, 0))
    K.box("tray", (0.4, 0.25, 0.08), (0, -0.58, 0.05), "Purple", bevel=0.015)
    for i in range(3):
        pack(f"pk{i}", (-0.1 + i * 0.1, -0.58, 0.07), s=0.8)
    vent("vt", (0.385, 0.18, 0.28), 0.22, 0.2, face="X")
    hose("hs", [(0.3, 0.38, 0.75), (0.42, 0.38, 0.6), (0.42, 0.3, 0.15)], 0.025, "Orange")
    K.box("label", (0.2, 0.01, 0.1), (0.15, -0.276, 0.3), "White", bevel=0.005)
    K.cyl("lamp", 0.03, 0.03, (-0.2, -0.29, 0.75), "GreenBright", verts=8, rot=(90, 0, 0))
    K.cyl("lamp2", 0.03, 0.03, (-0.28, -0.29, 0.75), "Red", verts=8, rot=(90, 0, 0))
    parts = [K.torus("wrim", 0.15, 0.025, (0.4, 0.0, 0.5), "Orange", major=16, minor=5, rot=(0, 90, 0))]
    for k in range(4):
        sp = K.box(f"wsp{k}", (0.02, 0.02, 0.28), (0.4, 0.0, 0.5), "Orange", bevel=0)
        sp.rotation_euler = (k * math.pi / 4, 0, 0)
        parts.append(sp)
    w = K.join(parts, "Spin_X_Wheel")
    K.set_origin(w, (0.4, 0.0, 0.5))
    K.finalize("Pack_L2", moving=[w])


def pack_l3():
    """Robot đóng gói: thân tím trên bánh xích, màn hình mặt cười, hai tay ôm gói mè, bánh răng (quay), ống khói, băng tải gói."""
    for sx in (-1, 1):
        K.box(f"track{sx}", (0.22, 1.0, 0.25), (sx * 0.42, 0.05, 0.14), "Rubber", bevel=0.08)
        for k in range(4):
            K.cyl(f"tw{sx}{k}", 0.08, 0.24, (sx * 0.42, -0.3 + k * 0.23, 0.14), "GreyDark", verts=10, rot=(0, 90, 0))
    K.box("deck", (0.7, 0.9, 0.12), (0, 0.05, 0.3), "GreyDark", bevel=0.02)
    K.box("body", (0.85, 0.7, 1.0), (0, 0.1, 0.86), "Purple", bevel=0.07)
    K.box("screen", (0.6, 0.04, 0.45), (0, -0.26, 1.02), "White", bevel=0.03)
    for s in (-1, 1):
        K.box(f"eye{s}", (0.07, 0.02, 0.1), (s * 0.12, -0.285, 1.1), "Black", bevel=0.01)
    for i, (x, z) in enumerate(((-0.13, 0.98), (-0.07, 0.94), (0, 0.925), (0.07, 0.94), (0.13, 0.98))):
        K.box(f"smile{i}", (0.07, 0.02, 0.025), (x, -0.285, z), "Black", bevel=0.005)
    K.box("chin", (0.3, 0.03, 0.1), (0, -0.26, 0.7), "PurpleDark", bevel=0.01)
    gauge("gg", (-0.25, -0.26, 0.62), 0.05)
    for s in (-1, 1):
        K.sphere(f"shoulder{s}", 0.1, (s * 0.48, 0.0, 1.05), "Yellow", subdiv=2)
        K.box(f"upper{s}", (0.12, 0.12, 0.35), (s * 0.52, -0.08, 0.85), "Purple", bevel=0.03, rot=(30, 0, 0))
        K.sphere(f"elbow{s}", 0.07, (s * 0.52, -0.18, 0.68), "Yellow", subdiv=1)
        K.box(f"fore{s}", (0.1, 0.3, 0.1), (s * 0.4, -0.35, 0.65), "Purple", bevel=0.03, rot=(0, 0, s * 25))
        K.box(f"claw{s}", (0.08, 0.06, 0.12), (s * 0.18, -0.48, 0.65), "Yellow", bevel=0.02)
    pack("held", (0, -0.5, 0.56), s=1.6, col="Straw")
    chimney("ch", (0.15, 0.25, 1.36), h=0.25, r=0.07, col="PurpleDark")
    conveyor("cv", 0.9, 0.4, (0, -0.95, 0.3), axis="Y")
    for i, y in enumerate((-0.75, -1.05, -1.3)):
        pack(f"pk{i}", (0, y, 0.33), s=1.3, col="Straw")
    g = spin_gear("Spin_X_Gear", 0.13, (0.44, 0.25, 0.95), axis="X", col="Orange")
    K.finalize("Pack_L3", moving=[g])


def pack_l4():
    """Máy in gói mè 4D: đế kỹ thuật, tháp tím có ống cong, gói mè ảo phát sáng bay quanh (nhấp nhô), đĩa nhỏ (quay), quả cầu sáng."""
    tech_base("tb", 1.15, 0.6)
    for k in range(4):
        z = 0.7 + k * 0.6
        K.cyl(f"seg{k}", 0.62 - k * 0.07, 0.58, (0, 0, z + 0.29), "Purple" if k % 2 == 0 else "PurpleDark", verts=10, bevel=0.03)
        K.torus(f"band{k}", 0.63 - k * 0.07, 0.04, (0, 0, z + 0.58), "Grey", major=16, minor=6)
    K.box("holoScreen", (0.3, 0.05, 0.7), (0.0, -0.6, 1.5), "Holo", bevel=0.02)
    for s in (-1, 1):
        hose(f"tube{s}", [(s * 0.5, -0.2, 0.75), (s * 0.85, -0.2, 1.1), (s * 0.7, -0.1, 1.6), (s * 0.45, 0, 1.9)], 0.06, "Purple")
        hose(f"tubeB{s}", [(s * 0.5, 0.3, 0.75), (s * 0.8, 0.35, 1.3), (s * 0.4, 0.3, 2.4)], 0.05, "PurpleDark")
    for i, (x, z) in enumerate(((-0.12, 3.15), (0.12, 3.2))):
        K.cyl(f"ant{i}", 0.015, 0.35, (x, 0.1, z + 0.15), "Grey", verts=6)
        K.sphere(f"antTip{i}", 0.03, (x, 0.1, z + 0.33), "Red", subdiv=1)
    holo = []
    rng = random.Random(6)
    for i in range(6):
        a = i * math.pi / 3
        x, y, z = math.cos(a) * 0.95, math.sin(a) * 0.95, 1.2 + rng.uniform(0, 1.2)
        holo.append(K.box(f"hp{i}", (0.16, 0.05, 0.2), (x, y, z), "Holo", bevel=0.01, rot=(0, rng.uniform(-20, 20), math.degrees(a))))
    hp = K.join(holo, "Bob_Holo")
    K.set_origin(hp, (0, 0, 1.7))
    d = dish("Dish", 3.15, 0.6, "Steel")
    o = orb("Orb", 3.85, r=0.2)
    K.finalize("Pack_L4", moving=[hp, d, o])


BUILDERS = {
    "Harvest_L2": harvest_l2, "Harvest_L3": harvest_l3, "Harvest_L4": harvest_l4,
    "Thresh_L2": thresh_l2, "Thresh_L3": thresh_l3, "Thresh_L4": thresh_l4,
    "Winnow_L2": winnow_l2, "Winnow_L3": winnow_l3, "Winnow_L4": winnow_l4,
    "Roast_L2": roast_l2, "Roast_L3": roast_l3, "Roast_L4": roast_l4,
    "Pack_L2": pack_l2, "Pack_L3": pack_l3, "Pack_L4": pack_l4,
}

if __name__ == "__main__":
    only = [s for s in os.environ.get("SEED_ONLY", "").split(",") if s]
    K.build_all(BUILDERS, only=only or None, thumbs_dir=THUMBS)
