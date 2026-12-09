"""
Dựng các vật nhỏ: bó mè, trạm làm tay, dụng cụ cấp 1, đồ trên bàn đóng gói.
Ảnh mẫu: Docs/References/3D_References/.

Chạy nền:  blender --background --factory-startup --python Tools/blender/assets_props.py
Chỉ dựng vài vật: đặt biến môi trường SEED_ONLY="Tool_Sickle,SeedBin"
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib

import seedkit as K

importlib.reload(K)
from mathutils import Vector

THUMBS = r"D:/07. Unity/Projects/Seedlionaire/Temp/thumbs"


# ======================= Ruộng mè =======================
def _basis(axis):
    axis = axis.normalized()
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    u = axis.cross(ref).normalized()
    return u, axis.cross(u).normalized()


def _tube(name, pts, radius, material, sides=6, closed=False):
    """Ống tròn chạy theo dãy điểm (dùng cho sợi dây thừng)."""
    verts, faces = [], []
    n = len(pts)
    for i, p in enumerate(pts):
        if closed:
            tan = pts[(i + 1) % n] - pts[(i - 1) % n]
        else:
            tan = pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]
        u, v = _basis(tan)
        for k in range(sides):
            a = k * 2 * math.pi / sides
            verts.append(p + (u * math.cos(a) + v * math.sin(a)) * radius)
    rows = n if closed else n - 1
    for i in range(rows):
        j = (i + 1) % n
        for k in range(sides):
            k2 = (k + 1) % sides
            faces.append((i * sides + k, i * sides + k2, j * sides + k2, j * sides + k))
    if not closed:
        faces.append(tuple(range(sides))[::-1])
        faces.append(tuple((n - 1) * sides + k for k in range(sides)))
    return K.mesh_obj(name, verts, faces, material)


def _rope(name, path, radius, closed=False, twists_per_m=60.0):
    """Dây thừng xoắn: hai sợi quấn quanh đường path."""
    length = sum((path[(i + 1) % len(path)] - path[i]).length for i in range(len(path) - (0 if closed else 1)))
    for strand in (0, 1):
        pts, dist = [], 0.0
        for i, p in enumerate(path):
            if i:
                dist += (p - path[i - 1]).length
            n = len(path)
            tan = (path[(i + 1) % n] - path[(i - 1) % n]) if closed else (path[min(i + 1, n - 1)] - path[max(i - 1, 0)])
            u, v = _basis(tan)
            a = dist * twists_per_m * 2 * math.pi / max(length, 1e-6) * length + strand * math.pi
            pts.append(p + (u * math.cos(a) + v * math.sin(a)) * radius * 0.55)
        _tube(f"{name}_s{strand}", pts, radius * 0.62, "Rope", sides=5, closed=closed)


def sesame_bundle():
    """Bó mè đã cắt, cao ~0,7 m, gốc ở GIỮA bó (khớp collider trong game).
    Ảnh mẫu: D:/04.Other/Image/3D_References/1_RuongMe/SesameBundle.
    Thân bó chặt ở chỗ buộc rồi xòe ra hai đầu (dáng đồng hồ cát), đầu cắt màu sáng ở dưới,
    quả mè nhỏ mọc so le dọc nửa trên, dây thừng xoắn có nút và hai đầu dây thòng xuống."""
    rng = random.Random(3)
    TIE_Z = -0.03
    # 20 thân (trước 30) và ít cạnh hơn: bó mè nhỏ, nhìn gần vẫn đủ dày, mà nhẹ hơn ~3 lần.
    for i in range(20):
        a = rng.uniform(0, 2 * math.pi)
        rr = math.sqrt(rng.random())
        r_tie = rr * 0.05
        r_top = rr * 0.11 + rng.uniform(0.0, 0.025)
        r_bot = rr * 0.085 + rng.uniform(0.0, 0.01)
        a_top = a + rng.uniform(-0.15, 0.15)
        dirxy = lambda ang: Vector((math.cos(ang), math.sin(ang), 0.0))
        tie = dirxy(a) * r_tie + Vector((0, 0, TIE_Z))
        top = dirxy(a_top) * r_top + Vector((0, 0, rng.uniform(0.28, 0.37)))
        bot = dirxy(a) * r_bot + Vector((0, 0, rng.uniform(-0.34, -0.31)))
        mat_st = "Stalk" if i % 3 else "StalkLight"
        for tag, p0, p1 in (("lo", bot, tie), ("hi", tie, top)):
            d = p1 - p0
            c = K.cyl(f"st{i}{tag}", 0.016, d.length + 0.01, (p0 + p1) / 2, mat_st, verts=5, bevel=0)
            c.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
        # đầu cắt sáng màu ở dưới
        dl = (tie - bot).normalized()
        cap = K.cyl(f"cut{i}", 0.0165, 0.008, bot - dl * 0.004, "StalkLight", verts=5, bevel=0)
        cap.rotation_euler = dl.to_track_quat("Z", "Y").to_euler()
        # quả mè so le dọc nửa trên thân, chếch ra ngoài ~35°
        d = (top - tie).normalized()
        u, v = _basis(d)
        n_pods = rng.randint(4, 5)
        for k in range(n_pods):
            t = 0.42 + 0.55 * k / max(n_pods - 1, 1)
            ang = a + k * 2.4 + rng.uniform(-0.3, 0.3)
            out = u * math.cos(ang) + v * math.sin(ang)
            pd = (d * math.cos(math.radians(35)) + out * math.sin(math.radians(35))).normalized()
            base = tie + (top - tie) * t + out * 0.01
            L = 0.042 - 0.01 * k / max(n_pods - 1, 1)
            pod = K.cyl(f"pod{i}_{k}", 0.013, L, base + pd * (L / 2), "Stalk" if k % 2 else "StalkLight",
                        verts=4, r2=0.003, bevel=0)
            pod.rotation_euler = pd.to_track_quat("Z", "Y").to_euler()
        # nụ nhỏ ở đỉnh thân
        tip = K.cyl(f"tip{i}", 0.009, 0.03, top + d * 0.012, "StalkLight", verts=4, r2=0.002, bevel=0)
        tip.rotation_euler = d.to_track_quat("Z", "Y").to_euler()

    # dây thừng xoắn quấn hai vòng sát nhau quanh chỗ buộc
    R, rr = 0.068, 0.02
    for j, dz in enumerate((-0.016, 0.016)):
        ring_pts = [Vector((math.cos(t) * R, math.sin(t) * R, TIE_Z + dz))
                    for t in (k * 2 * math.pi / 28 for k in range(28))]
        _rope(f"rope{j}", ring_pts, rr, closed=True, twists_per_m=9 + j)
    # nút thắt + hai đầu dây thòng xuống
    knot_c = Vector((R + 0.01, -0.02, TIE_Z))
    K.sphere("knot", 0.026, knot_c, "Rope", subdiv=1, scale=(1.0, 1.2, 1.1))
    knot_loop = [knot_c + Vector((0.012 * math.cos(t), 0.02 * math.sin(t) * 0.0 + 0.016 * math.sin(t), 0.018 * math.sin(t)))
                 for t in (k * 2 * math.pi / 10 for k in range(10))]
    _rope("knotloop", knot_loop, 0.015, closed=True, twists_per_m=3)
    for j, (dx, dy) in enumerate(((0.035, -0.02), (0.02, -0.045))):
        tail = [knot_c + Vector((dx * s, dy * s, -0.11 * s * (0.8 + 0.2 * j) + 0.02 * s * s)) for s in (x / 8 for x in range(9))]
        _rope(f"tail{j}", tail, 0.017, twists_per_m=2.5)
        K.sphere(f"tailend{j}", 0.011, tail[-1], "StalkLight", subdiv=1)
    K.finalize("SesameBundle")


# ======================= Trạm làm tay =======================
def thresh_tub():
    """Thùng đập mè 1,3 x 1,1 x 0,7 m (gốc ở đáy giữa), đầy rơm mè. Chày đập vẫn là khối code."""
    W, D, H, t = 1.3, 1.1, 0.7, 0.06
    K.box("floor", (W, D, 0.06), (0, 0, 0.03), "WoodDark")
    for k in range(3):  # 3 tấm ván mỗi thành
        z = 0.06 + k * (H - 0.06) / 3 + (H - 0.06) / 6
        hh = (H - 0.06) / 3 - 0.012
        col = "Wood" if k % 2 == 0 else "WoodLight"
        K.box(f"pf{k}", (W, t, hh), (0, -D / 2 + t / 2, z), col, bevel=0.012)
        K.box(f"pb{k}", (W, t, hh), (0, D / 2 - t / 2, z), col, bevel=0.012)
        K.box(f"pl{k}", (t, D - 2 * t, hh), (-W / 2 + t / 2, 0, z), col, bevel=0.012)
        K.box(f"pr{k}", (t, D - 2 * t, hh), (W / 2 - t / 2, 0, z), col, bevel=0.012)
    for sx in (-1, 1):
        for sy in (-1, 1):
            K.box("post", (0.1, 0.1, H + 0.04), (sx * (W / 2 - 0.02), sy * (D / 2 - 0.02), (H + 0.04) / 2), "WoodDark", bevel=0.015)
            # nẹp sắt góc
            for z in (0.15, H - 0.12):
                K.box("brk", (0.16, 0.012, 0.07), (sx * (W / 2 - 0.08), sy * (D / 2 + 0.006), z), "Iron", bevel=0.003)
                K.box("brk2", (0.012, 0.16, 0.07), (sx * (W / 2 + 0.006), sy * (D / 2 - 0.08), z), "Iron", bevel=0.003)
    K.box("straw", (W - 0.14, D - 0.14, 0.42), (0, 0, 0.27), "Straw", bevel=0.03)
    K.sphere("heap", 1.0, (0.05, 0, 0.48), "Straw", subdiv=3, scale=(0.5, 0.4, 0.12), smooth=True)
    rng = random.Random(5)
    for i in range(40):
        a = rng.uniform(0, math.pi)
        L = rng.uniform(0.35, 0.6)
        c = K.cyl(f"stalk{i}", 0.014, L, (rng.uniform(-0.45, 0.45), rng.uniform(-0.35, 0.35), 0.52 + rng.uniform(0, 0.1)),
                  "Stalk" if i % 2 else "Straw", verts=6, bevel=0, rot=(90, 0, math.degrees(a)))
        c.rotation_euler[1] = math.radians(rng.uniform(-15, 15))
    for i in range(30):
        K.sphere(f"seed{i}", 0.014, (rng.uniform(-0.5, 0.5), rng.uniform(-0.4, 0.4), 0.485), "Seeds", subdiv=1, scale=(1.5, 1, 0.6))
    K.finalize("ThreshTub")


def winnow_stand():
    """Chân đỡ nong sảy 1 x 0,8 x 0,8 m. Cái nong là asset riêng (WinnowTray) vì nó lắc."""
    W, D, H = 1.0, 0.8, 0.8
    for sx in (-1, 1):
        for sy in (-1, 1):
            K.box("leg", (0.08, 0.08, H), (sx * (W / 2 - 0.05), sy * (D / 2 - 0.05), H / 2), "Wood", bevel=0.012)
            K.box("cap", (0.1, 0.1, 0.04), (sx * (W / 2 - 0.05), sy * (D / 2 - 0.05), H + 0.02), "WoodDark", bevel=0.01)
    for z, s in ((H - 0.06, 0.07), (0.22, 0.05)):
        for sy in (-1, 1):
            K.box("railx", (W - 0.1, 0.05, s), (0, sy * (D / 2 - 0.05), z), "WoodDark" if z < 0.5 else "Wood", bevel=0.008)
        for sx in (-1, 1):
            K.box("raily", (0.05, D - 0.1, s), (sx * (W / 2 - 0.05), 0, z), "WoodDark" if z < 0.5 else "Wood", bevel=0.008)
    K.finalize("WinnowStand")


def woven_disc(prefix, r, z, colA="Bamboo", colB="BambooDark", n=14, thick=0.008):
    """Mặt đan tre: các nan đan chéo nhau, cắt theo hình tròn."""
    step = 2 * r / n
    for axis in (0, 1):
        for i in range(n):
            c = -r + step * (i + 0.5)
            half = math.sqrt(max(r * r - c * c, 0.0001))
            col = colA if (i + axis) % 2 == 0 else colB
            size = (2 * half, step * 0.92, thick) if axis == 0 else (step * 0.92, 2 * half, thick)
            loc = (0, c, z + axis * thick * 0.6) if axis == 0 else (c, 0, z + axis * thick * 0.6)
            K.box(f"{prefix}{axis}_{i}", size, loc, col, bevel=0)


def winnow_tray():
    """Nong tre tròn r=0,55 m có mè, gốc ở đáy giữa."""
    woven_disc("w", 0.53, 0.01, "WoodLight", "BambooDark")
    K.torus("rim", 0.55, 0.035, (0, 0, 0.03), "BambooDark", major=28, minor=6)
    K.torus("rim2", 0.53, 0.02, (0, 0, 0.06), "Bamboo", major=28, minor=6)
    K.cyl("seeds", 0.44, 0.03, (0, 0, 0.035), "Seeds", verts=20, r2=0.36, bevel=0)
    K.finalize("WinnowTray")


def roast_stove():
    """Bếp gạch tròn + chảo gang đầy mè rang. Cao ~1 m, gốc ở đáy giữa. Xẻng đảo vẫn là khối code."""
    rows = 6
    for row in range(rows):
        z = 0.06 + row * 0.12
        r = 0.47 - 0.13 * (row / (rows - 1)) ** 2
        K.cyl(f"core{row}", r - 0.04, 0.12, (0, 0, z + 0.06), "BrickDark", verts=16, bevel=0)
        n = 12
        for i in range(n):
            a = (i + 0.5 * (row % 2)) * 2 * math.pi / n
            # chừa cửa lò phía trước (-Y) ở 3 hàng dưới
            if row < 3 and abs(math.atan2(math.sin(a + math.pi / 2), math.cos(a + math.pi / 2))) < 0.45:
                continue
            col = "Brick" if (i + row) % 3 else "BrickDark"
            b = K.box(f"b{row}_{i}", (0.22, 0.09, 0.105), (math.cos(a) * r, math.sin(a) * r, z + 0.06), col, bevel=0.012)
            b.rotation_euler = (0, 0, a + math.pi / 2)
    K.cyl("base", 0.5, 0.06, (0, 0, 0.03), "BrickDark", verts=16, bevel=0.01)
    # cửa lò: lòng tối + lửa
    K.box("mouth", (0.3, 0.12, 0.3), (0, -0.4, 0.24), "Soot", bevel=0.02)
    K.cyl("arch", 0.15, 0.12, (0, -0.4, 0.39), "Soot", verts=10, rot=(90, 0, 0), bevel=0)
    for i, (x, h) in enumerate(((-0.07, 0.12), (0, 0.17), (0.07, 0.11))):
        K.cyl(f"flame{i}", 0.045, h, (x, -0.45, 0.12 + h / 2), "Fire", verts=6, r2=0.005, bevel=0)
    K.torus("rimtop", 0.33, 0.045, (0, 0, 0.8), "BrickDark", major=20, minor=6)
    # chảo gang
    K.cyl("wok", 0.43, 0.16, (0, 0, 0.88), "Iron", verts=20, r2=0.24, rot=(180, 0, 0), bevel=0.01)
    K.torus("wokrim", 0.43, 0.018, (0, 0, 0.96), "Iron", major=24, minor=6)
    for sx in (-1, 1):
        K.torus("handle", 0.06, 0.014, (sx * 0.49, 0, 0.96), "Iron", major=12, minor=6, rot=(90, 0, 0))
    K.sphere("roasted", 1.0, (0, 0, 0.94), "Roasted", subdiv=3, scale=(0.39, 0.39, 0.075), smooth=True)
    rng = random.Random(9)
    for i in range(18):
        a, rr = rng.uniform(0, 6.28), rng.uniform(0, 0.33)
        K.sphere(f"rs{i}", 0.012, (math.cos(a) * rr, math.sin(a) * rr, 1.0 + 0.012 * (1 - rr / 0.33)), "WoodLight", subdiv=1, scale=(1.4, 1, 0.6))
    K.finalize("RoastStove")


# ======================= Dụng cụ (cấp 1) =======================
def tool_sickle():
    """Liềm bén: lưỡi cong sáng loáng, cán gỗ quấn vải đỏ. Dựng đứng, gốc ở đáy cán."""
    outer, inner = [], []
    cx, cz = 0.0, 0.48
    for i in range(15):
        a = math.radians(-70 + i * (250 / 14))
        outer.append((cx + math.cos(a) * 0.17, cz + math.sin(a) * 0.17))
        w = 0.1 * math.sin(math.pi * i / 14) ** 0.7 + 0.01
        inner.append((cx + 0.02 + math.cos(a) * (0.17 - w), cz + math.sin(a) * (0.17 - w)))
    verts = []
    for (ox, oz), (ix, iz) in zip(outer, inner):
        verts += [(ox, -0.003, oz), (ix, -0.016, iz), (ox, 0.003, oz), (ix, 0.016, iz)]
    faces = []
    for i in range(len(outer) - 1):
        a, b = i * 4, (i + 1) * 4
        faces += [(a, b, b + 1, a + 1), (a + 2, a + 3, b + 3, b + 2), (a, a + 2, b + 2, b), (a + 1, b + 1, b + 3, a + 3)]
    K.mesh_obj("blade", verts, faces, "Steel")
    K.cyl("ferrule", 0.031, 0.05, (0.06, 0, 0.30), "Gold", verts=8, bevel=0.003)
    K.cyl("handle", 0.028, 0.3, (0.06, 0, 0.15), "Wood", verts=8, bevel=0.005)
    K.cyl("grip", 0.032, 0.09, (0.06, 0, 0.1), "Red", verts=8, bevel=0.004)
    K.cyl("end", 0.034, 0.03, (0.06, 0, 0.015), "WoodDark", verts=8, bevel=0.004)
    K.sphere("sparkle", 0.015, (0.17, -0.01, 0.5), "GlowYellow", subdiv=0)
    K.finalize("Tool_Sickle")


def tool_double_flail():
    """Chày đôi: cán dài + hai chày ngắn nối bằng dây da và khoen đồng. Dựng đứng."""
    K.cyl("handle", 0.04, 0.85, (0, 0, 0.425), "Wood", verts=8, bevel=0.006)
    for z in (0.05, 0.3, 0.6, 0.83):
        K.cyl(f"ring{z}", 0.045, 0.035, (0, 0, z), "Gold", verts=8, bevel=0.003)
    K.torus("link", 0.03, 0.008, (0, 0, 0.9), "Gold", major=10, minor=4, rot=(90, 0, 0))
    for i, sx in enumerate((-1, 1)):
        x = sx * 0.11
        K.box(f"strap{i}", (0.1, 0.012, 0.025), (x * 0.5, 0, 0.92), "WoodDark", bevel=0.002)
        b = K.cyl(f"beater{i}", 0.055, 0.34, (x + sx * 0.03, 0, 0.78), "Wood", verts=8, bevel=0.006, rot=(0, sx * 12, 0))
        K.cyl(f"bring{i}", 0.06, 0.03, (x + sx * 0.06, 0, 0.92), "Gold", verts=8, bevel=0.003, rot=(0, sx * 12, 0))
    K.finalize("Tool_DoubleFlail")


def tool_premium_tray():
    """Nong tre xịn: đan đều, vành sơn đỏ viền vàng. r = 0,4 m, nằm phẳng."""
    woven_disc("w", 0.38, 0.01, "WoodLight", "Bamboo", n=16)
    K.torus("wall", 0.41, 0.03, (0, 0, 0.005), "Bamboo", major=28, minor=6)
    K.torus("rim", 0.4, 0.035, (0, 0, 0.03), "Red", major=28, minor=6)
    K.torus("gold1", 0.4, 0.012, (0, 0, 0.068), "Gold", major=28, minor=4)
    K.torus("gold2", 0.43, 0.01, (0, 0, 0.03), "Gold", major=28, minor=4)
    K.finalize("Tool_PremiumTray")


def tool_magic_paddle():
    """Xẻng gỗ thần: cán dài, lưỡi rộng có vân xoáy, viền phát sáng nhẹ, nơ đỏ. Dựng đứng, lưỡi ở dưới."""
    import bpy
    def ellipse(nm, rx, rz, th, z, y, col):
        o = K.cyl(nm, 1.0, th, (0, y, z), col, verts=20, rot=(90, 0, 0), bevel=0.012)
        o.scale = (rx, rz, 1)  # scale cục bộ trước khi xoay: X rộng, "Y cục bộ" thành chiều cao
        return o
    ellipse("blade", 0.13, 0.17, 0.035, 0.18, 0, "WoodLight")
    ellipse("glow", 0.145, 0.185, 0.014, 0.18, 0.012, "MagicGlow")
    for i, (x, z, r) in enumerate(((-0.035, 0.13, 0.045), (0.04, 0.23, 0.04))):
        K.torus(f"swirl{i}", r, 0.009, (x, -0.019, z), "WoodDark", major=14, minor=4, rot=(90, 0, 0))
        K.torus(f"swirlIn{i}", r * 0.45, 0.008, (x, -0.019, z), "WoodDark", major=10, minor=4, rot=(90, 0, 0))
    K.cyl("neck", 0.05, 0.08, (0, 0, 0.37), "WoodLight", verts=10, r2=0.03, bevel=0.004)
    K.cyl("handle", 0.032, 0.5, (0, 0, 0.66), "Wood", verts=10, bevel=0.006)
    K.cyl("knob", 0.042, 0.05, (0, 0, 0.93), "WoodDark", verts=10, bevel=0.008)
    K.cyl("bow", 0.037, 0.04, (0, 0, 0.84), "Red", verts=10, bevel=0.004)
    K.sphere("bowknot", 0.025, (0, -0.035, 0.84), "Red", subdiv=1)
    K.box("bowtail1", (0.014, 0.03, 0.08), (0.03, -0.035, 0.8), "Red", bevel=0.003, rot=(0, 25, 0))
    K.box("bowtail2", (0.014, 0.03, 0.07), (-0.025, -0.035, 0.8), "Red", bevel=0.003, rot=(0, -20, 0))
    K.finalize("Tool_MagicPaddle")


def scoop(name, L, r, handle_len, metal="Steel"):
    """Muỗng xúc kiểu máng (như muỗng xúc bột): thân trụ nằm dọc X, đáy sau kín, miệng trước cắt xiên mở rộng,
    cán gỗ ở đuôi. Miệng hướng +X. Gốc ở đáy giữa."""
    import bmesh
    import bpy
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=L, location=(0, 0, 0), rotation=(0, math.radians(90), 0))
    o = bpy.context.active_object
    bpy.ops.object.transform_apply(rotation=True)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    # bỏ nắp trước (+X)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.x > 0.9], context="FACES")
    # cắt xiên: phần sau còn nguyên ống, từ 30% chiều dài trở đi mép trên hạ dần xuống miệng
    x0 = -L / 2 + L * 0.3
    slope = (r * 1.3) / (L / 2 - x0)
    n = Vector((slope, 0, 1)).normalized()
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(x0, 0, r), plane_no=n, clear_outer=True)
    # miệng loe nhẹ
    for v in bm.verts:
        t = max(0.0, (v.co.x - x0) / (L / 2 - x0))
        v.co.y *= 1 + 0.12 * t
    bm.to_mesh(o.data)
    bm.free()
    o.location = (0, 0, r)
    K._finish(o, name + "_body", metal, 0, None, None)
    sol = o.modifiers.new("Solid", "SOLIDIFY")
    sol.thickness = max(0.006, r * 0.06)
    sol.offset = -1
    bv = o.modifiers.new("Bevel", "BEVEL")
    bv.width = sol.thickness * 0.45
    bv.segments = 2
    bv.limit_method = "ANGLE"
    back = -L / 2
    K.cyl(name + "_collar", r * 0.32, r * 0.5, (back - r * 0.2, 0, r * 1.05), "SteelDark", verts=10, rot=(0, -80, 0), bevel=0.003)
    ang = math.radians(10)
    hx = back - r * 0.4 - math.cos(ang) * handle_len / 2
    hz = r * 1.05 + math.sin(ang) * handle_len / 2
    K.cyl(name + "_handle", r * 0.3, handle_len, (hx, 0, hz), "Wood", verts=10, r2=r * 0.36, rot=(0, -80, 0), bevel=0.005)
    K.cyl(name + "_cap", r * 0.37, r * 0.2, (hx - math.cos(ang) * handle_len / 2, 0, hz + math.sin(ang) * handle_len / 2),
          "WoodDark", verts=10, rot=(0, -80, 0), bevel=0.004)


def tool_giant_scoop():
    scoop("g", 0.4, 0.13, 0.26)
    K.finalize("Tool_GiantScoop")


# ======================= Bàn đóng gói =======================
def seed_bin():
    """Thùng gỗ chứa mè 0,5 x 0,45 x 0,3 m, rỗng bên trong (mè trong thùng do game vẽ). Gốc ở đáy giữa."""
    W, D, H, t = 0.5, 0.45, 0.3, 0.025
    K.box("floor", (W, D, t), (0, 0, t / 2), "WoodDark", bevel=0.004)
    for k in range(2):
        z = t + k * (H - t) / 2 + (H - t) / 4
        hh = (H - t) / 2 - 0.006
        col = "Wood" if k == 0 else "WoodLight"
        K.box(f"f{k}", (W, t, hh), (0, -D / 2 + t / 2, z), col, bevel=0.006)
        K.box(f"b{k}", (W, t, hh), (0, D / 2 - t / 2, z), col, bevel=0.006)
        K.box(f"l{k}", (t, D - 2 * t, hh), (-W / 2 + t / 2, 0, z), col, bevel=0.006)
        K.box(f"r{k}", (t, D - 2 * t, hh), (W / 2 - t / 2, 0, z), col, bevel=0.006)
    for sx in (-1, 1):
        for sy in (-1, 1):
            K.box("post", (0.05, 0.05, H + 0.02), (sx * (W / 2 - 0.01), sy * (D / 2 - 0.01), (H + 0.02) / 2), "WoodDark", bevel=0.008)
    K.box("plate", (0.1, 0.006, 0.045), (0, -D / 2 - 0.002, 0.13), "Steel", bevel=0.002)
    K.finalize("SeedBin")


def delivery_crate():
    """Sọt nhựa xanh 0,56 x 0,56 x 0,32 m có khe thoáng, rỗng. Gốc ở đáy giữa."""
    W, H, t = 0.56, 0.32, 0.022
    K.box("floor", (W, W, t), (0, 0, t / 2), "Green", bevel=0.004)
    for i, (size, loc) in enumerate((((W, t, H), (0, -W / 2 + t / 2, H / 2)), ((W, t, H), (0, W / 2 - t / 2, H / 2)),
                                     ((t, W - 2 * t, H), (-W / 2 + t / 2, 0, H / 2)), ((t, W - 2 * t, H), (W / 2 - t / 2, 0, H / 2)))):
        K.box(f"wall{i}", size, loc, "GreenBright", bevel=0.004)
    for sy in (-1, 1):
        K.box("lipx", (W + 0.02, 0.04, 0.03), (0, sy * (W / 2 - 0.01), H - 0.015), "GreenBright", bevel=0.008)
    for sx in (-1, 1):
        K.box("lipy", (0.04, W + 0.02, 0.03), (sx * (W / 2 - 0.01), 0, H - 0.015), "GreenBright", bevel=0.008)
    # khe thoáng (mảng tối trên mặt ngoài) + lỗ quai
    for side in range(4):
        for col in range(5):
            for row in range(2):
                u = -0.2 + col * 0.1
                z = 0.08 + row * 0.11
                if side < 2:
                    y = (-1 if side == 0 else 1) * (W / 2 + 0.001)
                    K.box("slot", (0.03, 0.004, 0.07), (u, y, z), "GreenDark", bevel=0)
                else:
                    x = (-1 if side == 2 else 1) * (W / 2 + 0.001)
                    if row == 1 and 1 <= col <= 3:
                        continue
                    K.box("slot", (0.004, 0.03, 0.07), (x, u, z), "GreenDark", bevel=0)
        if side >= 2:
            x = (-1 if side == 2 else 1) * (W / 2 + 0.002)
            K.box("handlehole", (0.004, 0.16, 0.045), (x, 0, H - 0.07), "GreenDark", bevel=0)
    K.finalize("DeliveryCrate")


def heat_sealer():
    """Máy ép miệng túi để bàn. Dài ~0,36 m. Cần ép là object riêng 'Arm' (bản lề ở phía sau)."""
    K.box("base", (0.36, 0.14, 0.08), (0, 0, 0.05), "Plastic", bevel=0.012)
    K.box("foot", (0.37, 0.14, 0.015), (0, 0, 0.0075), "Red", bevel=0.004)
    K.box("strip", (0.3, 0.025, 0.006), (0, -0.01, 0.092), "HotStrip", bevel=0)
    K.box("hinge", (0.06, 0.05, 0.06), (0.15, 0.04, 0.11), "Red", bevel=0.008)
    K.cyl("dial", 0.018, 0.02, (-0.12, -0.072, 0.04), "GreyDark", verts=10, rot=(90, 0, 0), bevel=0.003)
    K.box("switch", (0.025, 0.01, 0.018), (0.12, -0.068, 0.04), "Red", bevel=0.002)
    for i in range(5):
        K.cyl(f"cord{i}", 0.006, 0.06, (0.19 + i * 0.03, 0.03 + i * 0.012, 0.03 - i * 0.004), "GreyDark", verts=6, rot=(0, 80, 20), bevel=0)
    K.box("plug", (0.03, 0.02, 0.015), (0.35, 0.09, 0.012), "Plastic", bevel=0.003)
    # cần ép: quay quanh bản lề (trục X) ở đầu phải phía sau
    arm = K.box("Arm_bar", (0.33, 0.045, 0.03), (0.0, -0.005, 0.125), "Plastic", bevel=0.008)
    h = K.box("Arm_handle", (0.07, 0.055, 0.04), (-0.17, -0.005, 0.13), "Red", bevel=0.012)
    s = K.box("Arm_strip", (0.29, 0.025, 0.006), (0.0, -0.01, 0.108), "Red", bevel=0)
    a = K.join([arm, h, s], "Arm")
    K.set_origin(a, (0.15, 0.04, 0.12))
    K.finalize("HeatSealer", moving=[a])


def small_scoop():
    scoop("s", 0.17, 0.055, 0.11)
    K.finalize("Scoop")


# ======================= Muôi + túi mè (khớp kích thước vật lý trong game) =======================
def _rrect(hx, hy, r, n=5):
    """Đường viền hình chữ nhật bo góc (nửa rộng hx, nửa sâu hy, bán kính góc r), ngược chiều kim đồng hồ."""
    pts = []
    for cx, cy, a0 in ((hx - r, hy - r, 0), (-hx + r, hy - r, 90), (-hx + r, -hy + r, 180), (hx - r, -hy + r, 270)):
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def _open_shell(name, rings, material, thickness, bevel_rim=True):
    """Vỏ mở miệng trên: rings = [(z, hx, hy, r), ...] từ đáy lên; đáy kín. Dày 'thickness' vào trong."""
    prof = [_rrect(hx, hy, r) for (_, hx, hy, r) in rings]
    n = len(prof[0])
    verts, faces = [], []
    for k, (z, *_rest) in enumerate(rings):
        for (x, y) in prof[k]:
            verts.append((x, y, z))
    for k in range(len(rings) - 1):
        a, b = k * n, (k + 1) * n
        for i in range(n):
            j = (i + 1) % n
            faces.append((a + i, a + j, b + j, b + i))
    faces.append(tuple(reversed(range(n))))  # đáy
    o = K.mesh_obj(name, verts, faces, material)
    sol = o.modifiers.new("Solid", "SOLIDIFY")
    sol.thickness = thickness
    sol.offset = -1
    if bevel_rim:
        bv = o.modifiers.new("Bevel", "BEVEL")
        bv.width = thickness * 0.45
        bv.segments = 2
        bv.limit_method = "ANGLE"
    return o


def _bag_half(f, W=0.16, D=0.08):
    """Nửa rộng/nửa sâu của túi ở độ cao tương đối f (0 đáy, 1 miệng): đáy hơi thu, giữa phồng, trên dẹt dần."""
    bulge = 1 + 0.04 * math.sin(math.pi * min(1.0, f * 1.1))
    hx = W / 2 * (0.96 if f == 0 else bulge)
    hy = D / 2 * (0.92 if f == 0 else bulge * (1 - 0.4 * max(0.0, f - 0.72)))
    return hx, hy


def sesame_bag():
    """Túi mè đứng 0,16 (X) x 0,08 (Y) x 0,22 m, miệng mở, hơi phồng ở giữa. Gốc ở giữa đáy.
    Mặt trước (-Y) để trống cho nhãn; mặt sau có ô cửa sổ thấy hạt mè."""
    import bmesh
    import bpy
    H, t = 0.22, 0.003
    rings = []
    for k in range(12):
        f = k / 11
        hx, hy = _bag_half(f)
        rings.append((H * f, hx, hy, 0.02 if k else 0.016))
    _open_shell("pouch", rings, "Yellow", t, bevel_rim=False)
    # mép miệng cuộn nhẹ
    hx, hy = _bag_half(1.0)
    _tube("lip", [Vector((x, y, H)) for (x, y) in _rrect(hx - 0.001, hy - 0.001, 0.02, n=6)], 0.0022, "Yellow", sides=6, closed=True)
    # băng in đỏ mảnh, dán sát thân
    for nm, f, th in (("band", 0.8, 0.008), ("band2", 0.745, 0.003)):
        hx, hy = _bag_half(f)
        _open_shell(nm, [(H * f - th / 2, hx + 0.0006, hy + 0.0006, 0.0203), (H * f + th / 2, hx + 0.0006, hy + 0.0006, 0.0203)],
                    "Red", 0.001, bevel_rim=False)
        o = bpy.data.objects[nm]
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.delete(bm, geom=[fc for fc in bm.faces if abs(fc.normal.z) > 0.9], context="FACES")
        bm.to_mesh(o.data); bm.free()
    # đường gấp đáy (gusset) ở hai mặt
    for sy in (-1, 1):
        hx, hy = _bag_half(0.06)
        K.box(f"fold{sy}", (hx * 2 - 0.03, 0.0012, 0.0025), (0, sy * (hy + 0.0004), H * 0.06), "OrangeDark", bevel=0)
    # mặt sau: ô cửa sổ trong (màu mè) có vài hạt in
    hx, hy = _bag_half(0.45)
    K.box("window", (0.085, 0.0015, 0.06), (0, hy + 0.0005, H * 0.45), "Seeds", bevel=0.0007)
    random.seed(7)
    for i in range(16):
        x = random.uniform(-0.036, 0.036)
        z = H * 0.45 + random.uniform(-0.024, 0.024)
        K.sphere(f"dot{i}", 0.0045, (x, hy + 0.0016, z), "Roasted", subdiv=1, scale=(1, 0.3, 0.55))
    K.finalize("SesameBag")


def sesame_bag_seal():
    """Miệng túi đã ép: nắp che miệng + mép ép răng cưa màu đỏ. Gốc trùng gốc túi (giữa đáy)."""
    W, H = 0.16, 0.22
    hx, hy = _bag_half(1.0)
    K.box("lid", (hx * 2 - 0.006, hy * 2 - 0.006, 0.005), (0, 0, H - 0.003), "Yellow", bevel=0.002)
    K.box("pinch", (W + 0.006, 0.016, 0.026), (0, 0, H + 0.01), "Yellow", bevel=0.004)
    K.box("crimp", (W + 0.01, 0.02, 0.014), (0, 0, H + 0.012), "Red", bevel=0.002)
    n = 26
    for sy in (-1, 1):
        for i in range(n):
            x = -W / 2 - 0.004 + (W + 0.008) * (i + 0.5) / n
            K.box(f"ridge{sy}_{i}", (0.0022, 0.0016, 0.012), (x, sy * 0.0102, H + 0.012), "OrangeDark", bevel=0)
    K.finalize("SesameBagSeal")


def bag_stack():
    """Chồng túi rỗng gấp đôi để trên bàn, đáy 0,2 x 0,12 m, cao ~0,08 m. Gốc ở giữa đáy."""
    random.seed(11)
    n, th = 8, 0.0095
    for i in range(n):
        z = th * i + th / 2
        dx, dy, rz = random.uniform(-0.006, 0.006), random.uniform(-0.005, 0.005), random.uniform(-4, 4)
        K.box(f"pouch{i}", (0.185, 0.11, th * 0.92), (dx, dy, z), "Yellow", bevel=0.003, rot=(0, 0, rz))
        K.box(f"stripe{i}", (0.186, 0.012, th * 0.94), (dx, dy + 0.03, z), "Red", bevel=0.001, rot=(0, 0, rz))
    # túi trên cùng: có ô cửa sổ và hạt mè in
    top = th * n
    K.box("window", (0.07, 0.045, 0.001), (0, -0.012, top + 0.0003), "Seeds", bevel=0.0004)
    for i in range(9):
        x, y = random.uniform(-0.028, 0.028), -0.012 + random.uniform(-0.016, 0.016)
        K.sphere(f"dot{i}", 0.004, (x, y, top + 0.0011), "Roasted", subdiv=1, scale=(1, 0.55, 0.3))
    K.finalize("BagStack")

BUILDERS = {
    "SesameBundle": sesame_bundle,
    "ThreshTub": thresh_tub,
    "WinnowStand": winnow_stand,
    "WinnowTray": winnow_tray,
    "RoastStove": roast_stove,
    "Tool_Sickle": tool_sickle,
    "Tool_DoubleFlail": tool_double_flail,
    "Tool_PremiumTray": tool_premium_tray,
    "Tool_MagicPaddle": tool_magic_paddle,
    "Tool_GiantScoop": tool_giant_scoop,
    "SeedBin": seed_bin,
    "DeliveryCrate": delivery_crate,
    "HeatSealer": heat_sealer,
    "Scoop": small_scoop,
    "SesameBag": sesame_bag,
    "SesameBagSeal": sesame_bag_seal,
    "BagStack": bag_stack,
}

if __name__ == "__main__":
    only = [s for s in os.environ.get("SEED_ONLY", "").split(",") if s]
    K.build_all(BUILDERS, only=only or None, thumbs_dir=THUMBS)
