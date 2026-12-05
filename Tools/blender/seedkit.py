"""
Bộ công cụ chung để dựng asset low-poly cho game Mè 1 Tỷ Gói bằng script Blender.

Quy ước:
- Đơn vị mét, trục Blender: X phải, -Y là MẶT TRƯỚC, Z lên trên. Gốc toạ độ ở đáy giữa vật (trừ khi ghi khác).
- Bộ phận chuyển động là object riêng, đặt tên theo trục quay TRONG UNITY:
    Spin_X_*  quay quanh trục X (Blender X)      Spin_Y_*  quay quanh trục đứng (Blender Z)
    Spin_Z_*  quay quanh trục trước-sau (Blender Y)   Bob_*  nhấp nhô lên xuống
  Gốc của object = tâm quay. Unity sẽ gắn Spinner theo tên khi dựng cảnh.
- Mỗi asset xuất một file: Assets/Art/Generated/<Tên>/<Tên>.fbx
"""
import math
import os

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

OUT_ROOT = r"D:/07. Unity/Projects/Seedlionaire/Assets/Art/Generated"

# ---------------- Bảng màu chung (sRGB) ----------------
PALETTE = {
    "Wood": (0.74, 0.47, 0.24), "WoodDark": (0.50, 0.30, 0.15), "WoodLight": (0.87, 0.63, 0.37),
    "Iron": (0.24, 0.24, 0.27), "Steel": (0.78, 0.80, 0.83), "SteelDark": (0.48, 0.50, 0.55),
    "Brick": (0.75, 0.37, 0.24), "BrickDark": (0.58, 0.27, 0.17), "Soot": (0.16, 0.12, 0.11),
    "Seeds": (0.90, 0.80, 0.62), "Roasted": (0.84, 0.62, 0.32), "Straw": (0.94, 0.76, 0.36),
    "Stalk": (0.74, 0.70, 0.28), "StalkLight": (0.85, 0.80, 0.45), "Rope": (0.86, 0.66, 0.34),
    "Bamboo": (0.86, 0.66, 0.38), "BambooDark": (0.70, 0.50, 0.26),
    "Red": (0.86, 0.18, 0.15), "Gold": (0.93, 0.72, 0.22), "White": (0.95, 0.95, 0.93),
    "Black": (0.11, 0.11, 0.12), "Rubber": (0.15, 0.15, 0.16), "Glass": (0.70, 0.88, 0.96),
    "Green": (0.27, 0.62, 0.27), "GreenDark": (0.17, 0.44, 0.19), "GreenBright": (0.30, 0.74, 0.32),
    "Yellow": (0.98, 0.80, 0.16), "Blue": (0.27, 0.57, 0.90), "BlueDark": (0.16, 0.36, 0.66),
    "Orange": (0.95, 0.40, 0.15), "OrangeDark": (0.72, 0.26, 0.10),
    "Purple": (0.56, 0.36, 0.82), "PurpleDark": (0.38, 0.22, 0.60),
    "Grey": (0.55, 0.56, 0.58), "GreyDark": (0.33, 0.34, 0.37),
    "Skin": (0.93, 0.72, 0.56), "Shirt": (0.42, 0.66, 0.90), "Pants": (0.36, 0.41, 0.53),
    "Hat": (0.90, 0.78, 0.50), "Hair": (0.12, 0.10, 0.09),
    "Leaf": (0.33, 0.62, 0.22), "PodGold": (0.86, 0.62, 0.30), "PodGreen": (0.70, 0.78, 0.42),
    "Plastic": (0.95, 0.95, 0.95), "Mirror": (0.50, 0.72, 0.95),
}
# Màu phát sáng (emission) — Unity nhập thành vật liệu có Emission
EMISSIVE = {
    "Fire": ((1.0, 0.55, 0.12), 3.0), "Glow": ((0.45, 0.95, 1.0), 3.0), "HotStrip": ((1.0, 0.5, 0.15), 2.0),
    "FlameBlue": ((0.35, 0.6, 1.0), 2.5), "Holo": ((0.5, 0.95, 1.0), 2.0), "OvenGlow": ((1.0, 0.75, 0.25), 2.0),
    "Beam": ((1.0, 0.85, 0.35), 3.0), "GlowYellow": ((1.0, 0.92, 0.45), 2.5), "MagicGlow": ((1.0, 0.8, 0.35), 1.2),
}


def _lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def mat(name):
    full = "M_" + name
    m = bpy.data.materials.get(full)
    if m:
        return m
    m = bpy.data.materials.new(full)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if name in EMISSIVE:
        rgb, strength = EMISSIVE[name]
    else:
        rgb, strength = PALETTE[name], 0.0
    lin = (_lin(rgb[0]), _lin(rgb[1]), _lin(rgb[2]), 1.0)
    m.diffuse_color = lin
    if bsdf:
        bsdf.inputs["Base Color"].default_value = lin
        metal = name in ("Steel", "SteelDark", "Iron", "Gold")
        bsdf.inputs["Metallic"].default_value = 0.6 if metal else 0.0
        bsdf.inputs["Roughness"].default_value = 0.35 if metal else 0.8
        if strength > 0:
            bsdf.inputs["Emission Color"].default_value = lin
            bsdf.inputs["Emission Strength"].default_value = strength
        if name == "Glass":
            bsdf.inputs["Alpha"].default_value = 0.4
    if name == "Glass":
        m.diffuse_color = (lin[0], lin[1], lin[2], 0.35)
        m.blend_method = "BLEND" if hasattr(m, "blend_method") else None
    return m


# ---------------- Cảnh ----------------
def reset_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for block in (bpy.data.meshes, bpy.data.curves):
        for d in list(block):
            if d.users == 0:
                block.remove(d)


def _finish(obj, name, material, bevel, rot, parent, smooth=False):
    obj.name = name
    if material:
        obj.data.materials.clear()
        obj.data.materials.append(mat(material))
    if rot:
        obj.rotation_euler = Euler([math.radians(a) for a in rot])
    if bevel and bevel > 0 and SOFT:
        # bo tròn mềm kiểu đồ chơi: khối càng to thì bo càng rộng, nhiều nấc hơn
        dmin = min(d for d in obj.dimensions if d > 1e-4) if any(d > 1e-4 for d in obj.dimensions) else 0.1
        m = obj.modifiers.new("Bevel", "BEVEL")
        m.width = min(max(bevel, dmin * 0.16), 0.06, dmin * 0.42)
        m.segments = 1 if dmin < 0.03 else (2 if dmin < 0.25 else 3)
        m.limit_method = "ANGLE"
        m.angle_limit = math.radians(35)
        m.harden_normals = False
    elif bevel and bevel > 0:
        m = obj.modifiers.new("Bevel", "BEVEL")
        m.width = bevel
        m.segments = 1
        m.limit_method = "ANGLE"
        m.angle_limit = math.radians(35)
    for p in obj.data.polygons:
        p.use_smooth = smooth
    if parent:
        obj.parent = parent
    return obj


# ---------------- Chi tiết tự động ----------------
SOFT = True     # bo tròn mềm
DETAIL = True   # tự thêm ốc + đường ghép lên tấm vỏ máy lớn
PANEL_DARK = {
    "Green": "GreenDark", "GreenDark": "Green", "GreenBright": "GreenDark",
    "Blue": "BlueDark", "BlueDark": "Blue", "Yellow": "Gold",
    "Orange": "OrangeDark", "OrangeDark": "Orange", "Purple": "PurpleDark", "PurpleDark": "Purple",
    "Grey": "GreyDark", "GreyDark": "Grey", "Steel": "SteelDark", "SteelDark": "Steel",
    "White": "Grey", "Iron": "GreyDark",
}


def _panel_details(o, size, loc, material):
    """Gắn ốc 4 góc + đường ghép tấm lên mặt trước (-Y) và hai mặt bên (±X) của khối to.
    Làm trước khi xoay khối, rồi gộp vào khối để xoay theo."""
    sx, sy, sz = size
    x, y, z = loc
    dark = PANEL_DARK[material]
    bolt_mat = "SteelDark" if material in ("Steel", "White", "Grey") else "Steel"
    extra = []
    ins = min(0.06, min(sx, sz) * 0.14) + 0.02
    br = max(0.012, min(0.025, min(size) * 0.05))
    # mặt trước
    for ex in (-1, 1):
        for ez in (-1, 1):
            extra.append(_raw_sphere((x + ex * (sx / 2 - ins), y - sy / 2 - br * 0.25, z + ez * (sz / 2 - ins)), br, bolt_mat))
    if sz >= 0.5:
        extra.append(_raw_box((sx * 0.9, 0.006, 0.012), (x, y - sy / 2 - 0.002, z + sz * 0.12), dark))
    # hai mặt bên
    if sy >= 0.35:
        for side in (-1, 1):
            for ey in (-1, 1):
                for ez in (-1, 1):
                    extra.append(_raw_sphere((x + side * (sx / 2 + br * 0.25), y + ey * (sy / 2 - ins), z + ez * (sz / 2 - ins)), br, bolt_mat))
            if sz >= 0.5:
                extra.append(_raw_box((0.006, sy * 0.9, 0.012), (x + side * (sx / 2 + 0.002), y, z + sz * 0.12), dark))
    for m in list(o.modifiers):
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=m.name)
    name = o.name
    bpy.ops.object.select_all(action="DESELECT")
    for e in extra:
        e.select_set(True)
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    return o


def _raw_sphere(loc, r, material):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=4, radius=r, location=loc)
    o = bpy.context.active_object
    o.data.materials.append(mat(material))
    return o


def _raw_box(size, loc, material):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat(material))
    return o



def box(name, size, loc, material, bevel=0.01, rot=None, parent=None):
    """Hộp kích thước size=(x,y,z), tâm ở loc."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o = _finish(o, name, material, bevel, None, parent)
    if DETAIL and material in PANEL_DARK and min(size) >= 0.12 and max(size) >= 0.35:
        o = _panel_details(o, size, loc, material)
    if rot:
        o.rotation_euler = Euler([math.radians(a) for a in rot])
    return o


def cyl(name, r, depth, loc, material, verts=12, rot=None, bevel=0.006, r2=None, parent=None, smooth=False):
    """Trụ (hoặc nón cụt nếu có r2) dọc trục Z, tâm ở loc. rot=(90,0,0) để nằm dọc Y, (0,90,0) dọc X."""
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=depth, location=loc)
    return _finish(bpy.context.active_object, name, material, bevel, rot, parent, smooth)


def sphere(name, r, loc, material, subdiv=2, scale=(1, 1, 1), parent=None, smooth=False):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdiv, radius=r, location=loc)
    o = bpy.context.active_object
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return _finish(o, name, material, 0, None, parent, smooth)


def torus(name, R, r, loc, material, major=24, minor=8, rot=None, parent=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=major, minor_segments=minor, location=loc)
    return _finish(bpy.context.active_object, name, material, 0, rot, parent)


def mesh_obj(name, verts, faces, material, loc=(0, 0, 0), bevel=0.0):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    return _finish(o, name, material, bevel, None, None)


def gear(name, r, thick, loc, material, teeth=10, rot=(90, 0, 0)):
    """Bánh răng: đĩa + răng, mặt quay về -Y (mặc định). Gốc ở tâm."""
    parts = [cyl(name + "_d", r * 0.8, thick, loc, material, verts=teeth * 2, bevel=0.004)]
    for i in range(teeth):
        a = i * 2 * math.pi / teeth
        t = box(name + f"_t{i}", (r * 0.32, r * 0.35, thick), (loc[0] + math.cos(a) * r * 0.9, loc[1] + math.sin(a) * r * 0.9, loc[2]), material, bevel=0.003)
        t.rotation_euler = (0, 0, a)
        parts.append(t)
    parts.append(cyl(name + "_hub", r * 0.25, thick * 1.6, loc, "GreyDark", verts=8, bevel=0.003))
    g = join(parts, name)
    g.rotation_euler = Euler([math.radians(a) for a in rot])
    bpy.ops.object.select_all(action="DESELECT")
    g.select_set(True)
    bpy.context.view_layer.objects.active = g
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)  # trục local = trục thế giới
    return g


def wheel(name, r, width, loc, tire="Rubber", hub="Grey", axis="X"):
    """Bánh xe: lốp + vành. axis = trục quay (X: bánh hai bên thân xe)."""
    rot = (0, 90, 0) if axis == "X" else (90, 0, 0)
    t = cyl(name + "_tire", r, width, loc, tire, verts=16, bevel=0.012, rot=rot)
    h = cyl(name + "_hub", r * 0.55, width * 1.08, loc, hub, verts=8, bevel=0.005, rot=rot)
    parts = [t, h, cyl(name + "_cap", r * 0.2, width * 1.16, loc, "GreyDark", verts=8, bevel=0.004, rot=rot)]
    if r >= 0.15:  # gai lốp
        n = 14
        for i in range(n):
            a = i * 2 * math.pi / n
            if axis == "X":
                pos = (loc[0], loc[1] + math.cos(a) * r, loc[2] + math.sin(a) * r)
                b = box(name + f"_tr{i}", (width * 0.9, r * 0.16, r * 0.1), pos, tire, bevel=0.004)
                b.rotation_euler = (a + math.pi / 2, 0, 0)
            else:
                pos = (loc[0] + math.cos(a) * r, loc[1], loc[2] + math.sin(a) * r)
                b = box(name + f"_tr{i}", (r * 0.16, width * 0.9, r * 0.1), pos, tire, bevel=0.004)
                b.rotation_euler = (0, -a + math.pi / 2, 0)
            parts.append(b)
    return join(parts, name)


def join(objs, name):
    """Gộp nhiều object thành một (gốc = gốc của object đầu tiên). Áp modifier trước khi gộp."""
    objs = [o for o in objs if o is not None]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.context.view_layer.objects.active = objs[0]
    # đưa rotation/scale vào lưới để gộp đúng
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    return o


def set_origin(obj, point):
    """Đặt gốc object tại điểm (toạ độ thế giới) — dùng cho bộ phận quay."""
    cursor = bpy.context.scene.cursor
    old = cursor.location.copy()
    cursor.location = point
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    cursor.location = old


def finalize(static_name, moving=()):
    """Gộp mọi object không phải bộ phận chuyển động thành một khối chính tên static_name."""
    moving_set = set(moving)
    statics = [o for o in bpy.context.scene.objects if o.type == "MESH" and o not in moving_set]
    body = join(statics, static_name)
    set_origin(body, (0, 0, 0))
    for o in moving:
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)
    return body


def soften_all(angle=40):
    """Áp modifier còn lại rồi làm mịn theo góc: mặt cong trông tròn, cạnh vuông vẫn rõ."""
    for o in [o for o in bpy.context.scene.objects if o.type == "MESH"]:
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)
        if SOFT:
            bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle), keep_sharp_edges=True)


def stats():
    tris = 0
    for o in bpy.context.scene.objects:
        if o.type == "MESH":
            tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
    return tris


def export(name):
    soften_all()
    folder = os.path.join(OUT_ROOT, name)
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, name + ".fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH", "EMPTY"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="OFF",  # xuất pháp tuyến đã làm mịn theo góc
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        bake_anim=False,
    )
    dims = _scene_dims()
    print(f"[seedkit] {name}: {stats()} tris, size {dims} -> {path}")
    return path


def _scene_dims():
    pts = []
    for o in bpy.context.scene.objects:
        if o.type == "MESH":
            pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    if not pts:
        return (0, 0, 0)
    return tuple(round(max(p[i] for p in pts) - min(p[i] for p in pts), 2) for i in range(3))


# ---------------- Xem trước ----------------
def render_thumb(path, size=420, az=35, el=22):
    """Render một ảnh nhỏ góc chéo (Workbench, nền trắng) của toàn bộ cảnh."""
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = False
    scene.display.shading.show_cavity = True
    scene.render.resolution_x = size
    scene.render.resolution_y = size
    scene.render.film_transparent = False
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.color = (1, 1, 1)
    scene.view_settings.view_transform = "Standard"
    pts = []
    for o in scene.objects:
        if o.type == "MESH":
            pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    center = sum(pts, Vector()) / len(pts)
    radius = max((p - center).length for p in pts)
    cam_data = bpy.data.cameras.new("ThumbCam")
    cam = bpy.data.objects.new("ThumbCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam_data.lens = 50
    a, e = math.radians(az), math.radians(el)
    d = radius * 3.0
    cam.location = center + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * d  # chéo trước-phải như ảnh mẫu
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)


def build_all(builders, only=None, thumbs_dir=None):
    """builders: dict tên -> hàm dựng. Mỗi hàm dựng trên cảnh trống rồi được xuất FBX."""
    for name, fn in builders.items():
        if only and name not in only:
            continue
        reset_scene()
        fn()
        export(name)
        if thumbs_dir:
            os.makedirs(thumbs_dir, exist_ok=True)
            render_thumb(os.path.join(thumbs_dir, name + ".png"))
