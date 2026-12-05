"""
Dựng model cây mè low-poly trong Blender rồi xuất FBX cho Unity.

Chạy trong Blender (Scripting tab, hoặc qua BlenderMCP execute_code):
    exec(open(r"D:/07. Unity/Projects/Seedlionaire/Tools/blender/build_sesame_plant.py", encoding="utf-8").read())

Thiết kế theo ảnh mẫu Gemini: 3 thân từ một gốc, quả mè lục giác vót nhọn hai đầu
(vàng ở dưới, xanh nhạt ở trên), lá bầu dục, chùm hoa chuông trắng hồng trên ngọn.
Khác ảnh mẫu: quả mọc xoắn quanh thân (không dẹt một mặt) để nhìn từ mọi phía đều đẹp.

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

# ---------------- Màu (sRGB, chỉnh ở đây) ----------------
COLORS = {
    "Stem": (0.36, 0.62, 0.24),
    "Leaf": (0.33, 0.62, 0.22),
    "PodGold": (0.86, 0.62, 0.30),
    "PodYellow": (0.85, 0.72, 0.40),
    "PodLime": (0.76, 0.80, 0.48),
    "PodGreen": (0.66, 0.80, 0.50),
    "Flower": (0.97, 0.92, 0.95),
    "FlowerTip": (0.97, 0.78, 0.89),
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


def add_leaf(b, base, direction, side, length, width):
    """Lá bầu dục phẳng, gấp nhẹ ở gân giữa, rủ xuống ở đầu lá. Vẽ hai mặt."""
    d = direction.normalized()
    s = side.normalized()
    up = d.cross(s).normalized()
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


def add_flower(b, base, direction):
    """Hoa chuông: phễu 5 cạnh mở rộng ra, miệng màu hồng nhạt."""
    d = direction.normalized()
    L = 0.06
    r0 = ring(base, d, 0.008, 5)
    r1 = ring(base + d * (L * 0.6), d, 0.016, 5)
    r2 = ring(base + d * L, d, 0.027, 5)
    b.rings([r0, r1, r2], "Flower", cap_start=base - d * 0.004)
    # mặt trong miệng hoa (nhìn vào thấy hồng)
    inner = ring(base + d * (L * 0.85), d, 0.02, 5)
    b.poly(inner, "FlowerTip", double=True)


def stalk_point(p0, lean, height, curve, t):
    """Thân hơi cong: nghiêng dần theo hướng lean."""
    off = lean * (t * height * curve) + lean * (t * t * height * curve * 0.6)
    return p0 + Vector((0, 0, t * height)) + off


def add_stalk(b, rng, lean_dir, height, curve, phase):
    p0 = Vector((0, 0, 0))
    segs = 8
    pts = [stalk_point(p0, lean_dir, height, curve, i / segs) for i in range(segs + 1)]
    rings_ = []
    for i, p in enumerate(pts):
        t = i / segs
        axis = (pts[min(i + 1, segs)] - pts[max(i - 1, 0)]).normalized()
        rings_.append(ring(p, axis, 0.017 * (1.0 - 0.5 * t), 6, 0.2))
    b.rings(rings_, "Stem", cap_end=pts[-1] + Vector((0, 0, 0.01)))

    def at(t):
        p = stalk_point(p0, lean_dir, height, curve, t)
        tan = (stalk_point(p0, lean_dir, height, curve, min(t + 0.01, 1)) -
               stalk_point(p0, lean_dir, height, curve, max(t - 0.01, 0))).normalized()
        return p, tan

    # Quả mè: từng cặp đối nhau, mỗi tầng xoay ~90° (mọc xoắn), chếch lên ~28°
    t = 0.2
    tier = 0
    while t < 0.9:
        p, tan = at(t)
        u, v = basis(tan)
        ang = phase + tier * (math.pi / 2 + 0.25)
        for k in (0, 1):
            a = ang + k * math.pi
            out = (u * math.cos(a) + v * math.sin(a))
            dirv = (tan * math.cos(math.radians(28)) + out * math.sin(math.radians(28))).normalized()
            length = 0.105 - 0.035 * t + rng.uniform(-0.006, 0.006)
            mat = "PodGold" if t < 0.42 else "PodYellow" if t < 0.56 else "PodLime" if t < 0.72 else "PodGreen"
            add_pod(b, p + out * 0.012, dirv, length, 0.021 - 0.006 * t, mat)
        t += 0.058 + rng.uniform(-0.006, 0.006)
        tier += 1

    # Lá: so le hai bên, to ở giữa thân, nhỏ dần lên ngọn
    for i, lt in enumerate((0.38, 0.52, 0.66, 0.8, 0.91)):
        p, tan = at(lt)
        u, v = basis(tan)
        a = phase + 0.6 + i * 2.3
        out = (u * math.cos(a) + v * math.sin(a))
        dirv = (tan * 0.65 + out * 0.8).normalized()
        side = tan.cross(out)
        size = 1.0 - 0.45 * (lt - 0.38) / 0.53
        add_leaf(b, p, dirv, side, 0.21 * size, 0.11 * size)

    # Chùm hoa trên ngọn: 5 bông chúc xuống chéo ra ngoài + nụ ở đỉnh
    p, tan = at(1.0)
    u, v = basis(tan)
    for k in range(5):
        a = phase + k * 2 * math.pi / 5
        out = (u * math.cos(a) + v * math.sin(a))
        dirv = (out * 0.8 + tan * 0.1).normalized()
        add_flower(b, p - tan * (0.01 + 0.012 * (k % 2)), dirv)
    add_pod(b, p, tan, 0.035, 0.008, "PodGreen")


def build():
    rng = random.Random(SEED)
    # dọn đối tượng cũ
    old = bpy.data.objects.get("SesamePlant")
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
    obj = bpy.data.objects.new("SesamePlant", mesh)
    bpy.context.scene.collection.objects.link(obj)

    # xoá khối mặc định của cảnh mới
    for n in ("Cube",):
        o = bpy.data.objects.get(n)
        if o:
            bpy.data.objects.remove(o, do_unlink=True)

    tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
    print(f"SesamePlant: {len(mesh.vertices)} verts, {tris} tris, size {tuple(round(x, 3) for x in obj.dimensions)}")
    return obj


def export(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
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
