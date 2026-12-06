"""
Dựng model cây mè low-poly trong Blender rồi xuất FBX cho Unity.

Chạy trong Blender (Scripting tab, hoặc qua BlenderMCP execute_code):
    exec(open(r"D:/07. Unity/Projects/Seedlionaire/Tools/blender/build_sesame_plant.py", encoding="utf-8").read())

Thiết kế theo ảnh mẫu (D:/04.Other/Image/3D_References/1_RuongMe/SesamePlant): 3 thân từ một gốc,
quả mè lục giác mập, vót nhọn hai đầu, xếp dày thành hàng ôm sát thân (vàng ở dưới, xanh chanh ở trên),
ít lá nhưng lá bầu dục to, chùm hoa chuông trắng viền hồng chúc ra ngoài trên ngọn, nụ xanh ở đỉnh.
Khác ảnh mẫu: quả mọc chéo chữ thập (mỗi tầng xoay 90°) để nhìn từ mọi phía đều thấy hai hàng quả.

Kích thước thật: cao ~1,1 m. Gốc toạ độ ở chân cây.
"""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

OUT_FBX = r"D:/07. Unity/Projects/Seedlionaire/Assets/Art/Generated/SesamePlant/SesamePlant.fbx"
SEED = 7
EXPORT = True
# Bản nhẹ cho cây ở xa: giữ lại tỉ lệ này số tam giác (Unity tự đổi qua lại nhờ tên _LOD0/_LOD1).
LOD1_RATIO = 0.35

# ---------------- Màu (sRGB, chỉnh ở đây) ----------------
COLORS = {
    "Stem": (0.38, 0.66, 0.26),
    "Leaf": (0.37, 0.68, 0.25),
    "PodGold": (0.95, 0.77, 0.42),
    "PodYellow": (0.93, 0.83, 0.52),
    "PodLime": (0.86, 0.89, 0.60),
    "PodGreen": (0.78, 0.90, 0.60),
    "Flower": (0.98, 0.96, 0.97),
    "FlowerTip": (0.98, 0.82, 0.92),
}
MAT_ORDER = list(COLORS.keys())


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def get_material(name):
    full = "Sesame_" + name
    mat = bpy.data.materials.get(full) or bpy.data.materials.new(full)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    r, g, b = COLORS[name]
    lin = (srgb_to_linear(r), srgb_to_linear(g), srgb_to_linear(b), 1.0)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = lin
        bsdf.inputs["Roughness"].default_value = 0.85
    mat.diffuse_color = lin
    return mat


# ---------------- Bộ dựng lưới ----------------
class Builder:
    def __init__(self):
        self.bm = bmesh.new()

    def poly(self, pts, mat, double=False):
        vs = [self.bm.verts.new(p) for p in pts]
        f = self.bm.faces.new(vs)
        f.material_index = MAT_ORDER.index(mat)
        if double:
            # mặt sau lệch ra 1 mm để hai mặt không chồng khít (tránh nhấp nháy/đen)
            n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
            n = n.normalized() * 0.001 if n.length > 1e-9 else Vector((0, 0, 0))
            vs2 = [self.bm.verts.new(p - n) for p in reversed(pts)]
            f2 = self.bm.faces.new(vs2)
            f2.material_index = f.material_index

    def rings(self, rings, mat, cap_start=None, cap_end=None):
        """Nối các vòng điểm (cùng số điểm) thành ống. cap_* = điểm chóp để đóng đầu."""
        n = len(rings[0])
        vr = [[self.bm.verts.new(p) for p in r] for r in rings]
        mi = MAT_ORDER.index(mat)
        for a, b in zip(vr, vr[1:]):
            for i in range(n):
                f = self.bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
                f.material_index = mi
        if cap_start is not None:
            t = self.bm.verts.new(cap_start)
            for i in range(n):
                self.bm.faces.new((vr[0][(i + 1) % n], vr[0][i], t)).material_index = mi
        if cap_end is not None:
            t = self.bm.verts.new(cap_end)
            for i in range(n):
                self.bm.faces.new((vr[-1][i], vr[-1][(i + 1) % n], t)).material_index = mi


def basis(axis):
    """Hai vector vuông góc với trục (để vẽ vòng tròn quanh trục)."""
    axis = axis.normalized()
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    u = axis.cross(ref).normalized()
    v = axis.cross(u).normalized()
    return u, v


def ring(center, axis, radius, sides, phase=0.0):
    u, v = basis(axis)
    return [center + (u * math.cos(phase + i * 2 * math.pi / sides) + v * math.sin(phase + i * 2 * math.pi / sides)) * radius
            for i in range(sides)]


# ---------------- Các bộ phận ----------------
def add_pod(b, base, direction, length, radius, mat):
    """Quả mè: lăng trụ lục giác vót nhọn hai đầu."""
    d = direction.normalized()
    r1 = ring(base + d * (length * 0.22), d, radius, 6, 0.3)
    r2 = ring(base + d * (length * 0.78), d, radius * 0.92, 6, 0.3)
    b.rings([r1, r2], mat, cap_start=base, cap_end=base + d * length)


def add_leaf(b, base, direction, side, length, width, roll=0.0):
    """Lá bầu dục phẳng, gấp nhẹ ở gân giữa, rủ xuống ở đầu lá. Vẽ hai mặt.
    roll (radian): xoay lá quanh gân giữa để mặt lá nghiêng về phía người nhìn."""
    d = direction.normalized()
    s = side.normalized()
    up = d.cross(s).normalized()
    s, up = (s * math.cos(roll) + up * math.sin(roll)).normalized(), (up * math.cos(roll) - s * math.sin(roll)).normalized()
    prof = [(0.0, 0.0), (0.18, 0.55), (0.45, 1.0), (0.72, 0.8), (0.9, 0.38), (1.0, 0.0)]
    mid, left, right = [], [], []
    for t, w in prof:
        droop = -up * (t * t * length * 0.15)
        c = base + d * (t * length) + droop
        mid.append(c + up * (w * width * 0.12))
        left.append(c + s * (w * width * 0.5))
        right.append(c - s * (w * width * 0.5))
    for i in range(len(prof) - 1):
        b.poly([mid[i], left[i], left[i + 1], mid[i + 1]], "Leaf", double=True)
        b.poly([mid[i], mid[i + 1], right[i + 1], right[i]], "Leaf", double=True)


def lobed_ring(center, axis, r_out, r_in, lobes, phase=0.0):
    """Vòng răng cưa: xen kẽ bán kính ngoài/trong, tạo cánh hoa ở miệng chuông."""
    u, v = basis(axis)
    pts = []
    for i in range(lobes * 2):
        a = phase + i * math.pi / lobes
        r = r_out if i % 2 == 0 else r_in
        pts.append(center + (u * math.cos(a) + v * math.sin(a)) * r)
    return pts


def add_flower(b, base, direction, scale=1.0):
    """Hoa chuông dài: ống trắng thắt ở cuống, loe ra thành 5 cánh viền hồng."""
    d = direction.normalized()
    L = 0.075 * scale
    # Ống hoa 5 cạnh (một đoạn), miệng loe 5 cánh. Bỏ vòng giữa và mặt trong cho nhẹ (hoa rất nhỏ, nhìn không khác).
    r0 = ring(base, d, 0.007 * scale, 5)
    r2 = ring(base + d * (L * 0.78), d, 0.019 * scale, 5)
    b.rings([r0, r2], "Flower", cap_start=base - d * 0.004)
    # 10 điểm nằm đúng trên cạnh ngũ giác r2 (đỉnh + trung điểm) để nối kín với miệng 10 điểm
    r2b = []
    for i in range(5):
        r2b += [r2[i], (r2[i] + r2[(i + 1) % 5]) * 0.5]
    mouth = lobed_ring(base + d * L, d, 0.032 * scale, 0.022 * scale, 5)
    b.rings([r2b, mouth], "FlowerTip")


def stalk_point(p0, lean, height, curve, t):
    """Thân hơi cong: nghiêng dần theo hướng lean."""
    off = lean * (t * height * curve) + lean * (t * t * height * curve * 0.6)
    return p0 + Vector((0, 0, t * height)) + off


def add_stalk(b, rng, lean_dir, height, curve, phase):
    p0 = Vector((0, 0, 0))
    segs = 5
    pts = [stalk_point(p0, lean_dir, height, curve, i / segs) for i in range(segs + 1)]
    rings_ = []
    for i, p in enumerate(pts):
        t = i / segs
        axis = (pts[min(i + 1, segs)] - pts[max(i - 1, 0)]).normalized()
        rings_.append(ring(p, axis, 0.021 * (1.0 - 0.5 * t), 6, 0.2))
    b.rings(rings_, "Stem", cap_end=pts[-1] + Vector((0, 0, 0.01)))

    def at(t):
        p = stalk_point(p0, lean_dir, height, curve, t)
        tan = (stalk_point(p0, lean_dir, height, curve, min(t + 0.01, 1)) -
               stalk_point(p0, lean_dir, height, curve, max(t - 0.01, 0))).normalized()
        return p, tan

    # Quả mè: từng cặp đối nhau, tầng sau xoay đúng 90° (chéo chữ thập -> 4 hàng quả thẳng),
    # chếch lên ~24° nên ôm sát thân, xếp dày như ảnh mẫu
    t = 0.17
    tier = 0
    while t < 0.86:
        p, tan = at(t)
        u, v = basis(tan)
        ang = phase + tier * (math.pi / 2) + rng.uniform(-0.12, 0.12)
        for k in (0, 1):
            a = ang + k * math.pi
            out = (u * math.cos(a) + v * math.sin(a))
            tilt = math.radians(24 + rng.uniform(-4, 4))
            dirv = (tan * math.cos(tilt) + out * math.sin(tilt)).normalized()
            length = 0.112 - 0.04 * t + rng.uniform(-0.006, 0.006)
            mat = "PodGold" if t < 0.4 else "PodYellow" if t < 0.55 else "PodLime" if t < 0.7 else "PodGreen"
            add_pod(b, p + out * 0.016, dirv, length, 0.026 - 0.009 * t, mat)
        t += 0.048 + rng.uniform(-0.004, 0.004)
        tier += 1

    # Lá: ít mà to, bầu dục, xòe gần ngang ra ngoài, so le hai bên
    for i, lt in enumerate((0.36, 0.55, 0.74)):
        p, tan = at(lt)
        u, v = basis(tan)
        a = phase + 0.8 + i * 2.5
        out = (u * math.cos(a) + v * math.sin(a))
        dirv = (tan * 0.6 + out * 0.9).normalized()
        side = tan.cross(out)
        size = 1.0 - 0.3 * i / 2
        add_leaf(b, p + out * 0.01, dirv, side, 0.25 * size, 0.15 * size, roll=0.8 if i % 2 else -0.8)

    # Chùm hoa trên ngọn: hai tầng hoa chuông chúc chéo ra ngoài, trên cùng là nụ xanh
    for tier_t, n, sc, down in ((0.9, 4, 0.9, 0.6), (0.96, 3, 0.8, 0.35)):
        p, tan = at(tier_t)
        u, v = basis(tan)
        for k in range(n):
            a = phase + k * 2 * math.pi / n + tier_t * 3.0
            out = (u * math.cos(a) + v * math.sin(a))
            dirv = (out * 0.85 + tan * (0.25 - down)).normalized()
            add_flower(b, p + out * 0.01, dirv, sc)
    p, tan = at(1.0)
    u, v = basis(tan)
    for k in range(3):
        a = phase + k * 2 * math.pi / 3
        out = (u * math.cos(a) + v * math.sin(a))
        add_pod(b, p - tan * 0.01, (tan + out * 0.45).normalized(), 0.04, 0.009, "PodGreen")
    add_pod(b, p, tan, 0.035, 0.008, "PodGreen")


def build():
    rng = random.Random(SEED)
    # dọn đối tượng cũ
    for n in ("SesamePlant", "SesamePlant_LOD0", "SesamePlant_LOD1"):
        old = bpy.data.objects.get(n)
        if old:
            bpy.data.objects.remove(old, do_unlink=True)

    b = Builder()
    # thân giữa cao nhất, hai thân bên nghiêng ra hai phía (xếp thành tam giác khi nhìn từ trên)
    add_stalk(b, rng, Vector((0.05, 0.03, 0)), 1.12, 1.0, 0.0)
    for ang, h in ((math.radians(200), 0.96), (math.radians(330), 0.92)):
        lean = Vector((math.cos(ang), math.sin(ang), 0)) * 0.24
        add_stalk(b, rng, lean, h, 1.0, ang)

    mesh = bpy.data.meshes.new("SesamePlant")
    b.bm.normal_update()
    b.bm.to_mesh(mesh)
    b.bm.free()
    for name in MAT_ORDER:
        mesh.materials.append(get_material(name))
    for poly in mesh.polygons:
        poly.use_smooth = False  # khối phẳng, kiểu low-poly
    obj = bpy.data.objects.new("SesamePlant_LOD0", mesh)
    bpy.context.scene.collection.objects.link(obj)

    # xoá khối mặc định của cảnh mới
    for n in ("Cube",):
        o = bpy.data.objects.get(n)
        if o:
            bpy.data.objects.remove(o, do_unlink=True)

    tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
    print(f"SesamePlant LOD0: {len(mesh.vertices)} verts, {tris} tris, size {tuple(round(x, 3) for x in obj.dimensions)}")
    return obj, build_lod1(obj)


def build_lod1(src):
    """Bản giản lược (Decimate) cho cây ở xa."""
    lod = src.copy()
    lod.data = src.data.copy()
    lod.name = "SesamePlant_LOD1"
    lod.data.name = "SesamePlant_LOD1"
    bpy.context.scene.collection.objects.link(lod)
    mod = lod.modifiers.new("Decimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = LOD1_RATIO
    bpy.ops.object.select_all(action="DESELECT")
    lod.select_set(True)
    bpy.context.view_layer.objects.active = lod
    bpy.ops.object.modifier_apply(modifier=mod.name)
    for poly in lod.data.polygons:
        poly.use_smooth = False
    tris = sum(len(p.vertices) - 2 for p in lod.data.polygons)
    print(f"SesamePlant LOD1: {tris} tris")
    return lod


def export(objs):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=OUT_FBX,
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,  # Unity nhận đúng trục Y-up, không bị xoay -90°
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        bake_anim=False,
    )
    print("Exported", OUT_FBX)


plant = build()
if EXPORT:
    export(plant)
