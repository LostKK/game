# ============================================================
# 阳台保卫战 · Blender 高精建模流水线
# 全部模型按 Unity 坐标系编写（x 右 / y 上 / z 前），内部自动转为 Blender 坐标。
# 坐标映射（探针验证）：Unity(x,y,z) = Blender(-x, -z, y)；旋转烘焙进网格，枢轴为空物体。
# 运行：Blender -b --factory-startup -P bd_models.py -- <输出目录> [只构建的组:weapons|zombies|props|all]
# ============================================================
import bpy, sys, math, os
from mathutils import Matrix, Quaternion, Vector

# ---------- 坐标转换 ----------
_M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))   # Blender -> Unity
_MI = _M.inverted()

def bloc(p):
    """Unity 坐标 -> Blender 坐标"""
    return Vector((-p[0], -p[2], p[1]))

def _uq(ex, ey, ez):
    """Unity Euler(度, 顺序 Z-X-Y) -> 四元数(unity 空间)"""
    rx, ry, rz = math.radians(ex), math.radians(ey), math.radians(ez)
    qx = Quaternion((math.cos(rx/2), math.sin(rx/2), 0, 0))
    qy = Quaternion((math.cos(ry/2), 0, math.sin(ry/2), 0))
    qz = Quaternion((math.cos(rz/2), 0, 0, math.sin(rz/2)))
    return qy @ qx @ qz

def brot(ex, ey, ez):
    """Unity Euler -> Blender 四元数（用于烘焙进网格）"""
    ru = _uq(ex, ey, ez).to_matrix()
    rb = _MI @ ru @ _M
    return rb.to_quaternion()

# ---------- 材质 ----------
_MATS = {}
def mat(name, rgba):
    if name in _MATS: return _MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = 0.75
    _MATS[name] = m
    return m

def M(name, r, g, b):
    return mat(name, (r, g, b, 1.0))

# 共享材质表（名字与 Unity Assets/Materials/M_*.mat 一一对应）
def init_materials():
    M("dark", 0.15, 0.13, 0.12);       M("gun_brown", 0.55, 0.35, 0.2)
    M("gun_yellow", 1.0, 0.82, 0.2);   M("gun_green", 0.32, 0.72, 0.28)
    M("cream", 0.98, 0.94, 0.85);      M("gun_teal", 0.2, 0.65, 0.7)
    M("gun_pink", 0.95, 0.45, 0.65);   M("gun_ice", 0.5, 0.85, 1.0)
    M("led", 1.0, 0.98, 0.85);         M("gun_orange", 0.95, 0.5, 0.15)
    M("gun_orange_d", 0.85, 0.4, 0.1); M("gun_red", 0.85, 0.25, 0.2)
    M("gun_gray", 0.55, 0.58, 0.6);    M("gun_corn", 0.55, 0.75, 0.3)
    M("gun_corn_y", 0.98, 0.85, 0.3);  M("gun_nut", 0.52, 0.36, 0.2)
    M("gun_vulcan", 0.22, 0.2, 0.22);  M("gun_gold", 0.95, 0.72, 0.2)
    M("glow_red", 1.0, 0.3, 0.1);      M("glow_orange", 1.0, 0.6, 0.15)
    M("gun_cherry", 0.85, 0.18, 0.22); M("gun_purple", 0.6, 0.3, 0.85)
    M("glow_cyan", 0.4, 0.9, 1.0);     M("star", 1.0, 0.85, 0.25)
    M("glow_green", 0.5, 1.0, 0.4);    M("glow_amber", 1.0, 0.8, 0.3)
    M("glow_pink", 1.0, 0.4, 0.9);     M("hazard_y", 1.0, 0.85, 0.2)
    M("pants", 0.35, 0.4, 0.6);        M("eye_white", 1.0, 1.0, 1.0)
    M("black", 0.08, 0.08, 0.08);      M("hair", 0.25, 0.18, 0.12)
    M("shoe", 0.3, 0.22, 0.15);        M("collar", 0.92, 0.9, 0.85)
    M("tie_red", 0.8, 0.15, 0.15);     M("tongue_red", 0.75, 0.25, 0.3)
    M("band_red", 0.85, 0.2, 0.15);    M("gold", 0.9, 0.75, 0.25)
    M("cone_orange", 0.95, 0.45, 0.1); M("cone_dark", 0.8, 0.35, 0.08)
    M("bucket_gray", 0.6, 0.62, 0.65); M("bucket_dent", 0.45, 0.47, 0.5)
    M("paper_white", 0.95, 0.93, 0.85);M("photo_gray", 0.6, 0.62, 0.6)
    M("tutu_pink", 0.95, 0.55, 0.75);  M("tutu_pink2", 0.9, 0.45, 0.68)
    M("helmet_dark", 0.25, 0.35, 0.22);M("sole", 0.2, 0.16, 0.12)
    M("leaf", 0.3, 0.6, 0.25);         M("trunk", 0.45, 0.3, 0.18)
    M("pot", 0.75, 0.4, 0.25);         M("flower_red", 0.95, 0.35, 0.4)
    M("flower_yellow", 1.0, 0.85, 0.3);M("apple", 0.9, 0.2, 0.15)
    M("hyd_red", 0.85, 0.2, 0.15);     M("pole", 0.3, 0.32, 0.35)
    M("lamp_glow", 1.0, 0.95, 0.7);    M("cloud", 1.0, 1.0, 1.0)
    M("mush_red", 0.85, 0.25, 0.2);    M("skin_normal", 0.45, 0.72, 0.35)
    M("skin_cone", 0.45, 0.72, 0.35);  M("skin_bucket", 0.45, 0.72, 0.35)
    M("skin_runner", 0.55, 0.78, 0.4); M("skin_dancer", 0.6, 0.8, 0.55)
    M("skin_tank", 0.38, 0.62, 0.3);   M("shirt_normal", 0.5, 0.42, 0.35)
    M("shirt_cone", 0.6, 0.45, 0.3);   M("shirt_bucket", 0.45, 0.45, 0.5)
    M("shirt_runner", 0.75, 0.7, 0.55);M("shirt_dancer", 0.85, 0.5, 0.7)
    M("shirt_tank", 0.4, 0.35, 0.3);   M("shirtD_normal", 0.39, 0.33, 0.27)
    M("shirtD_cone", 0.47, 0.35, 0.23);M("shirtD_bucket", 0.35, 0.35, 0.39)
    M("shirtD_runner", 0.59, 0.55, 0.43);M("shirtD_dancer", 0.66, 0.39, 0.55)
    M("shirtD_tank", 0.31, 0.27, 0.23)

# ---------- 场景工具 ----------
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _MATS.clear()
    init_materials()

def empty(name, parent, loc):
    o = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(o)
    o.location = bloc(loc)
    if parent: o.parent = parent
    return o

def _finish(o, parent, name, loc, rot, material, bevel, smooth):
    o.name = name
    q = brot(*rot)
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = q
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.select_set(False)
    o.location = bloc(loc)
    if parent: o.parent = parent
    if material: o.data.materials.append(material)
    if smooth:
        for p in o.data.polygons: p.use_smooth = True
    if bevel > 0:
        mod = o.modifiers.new("bev", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
    return o

def box(parent, name, material, loc, size, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.active_object
    o.scale = Vector(size)
    return _finish(o, parent, name, loc, rot, material, min(bevel, min(size) * 0.28) if bevel else 0, False)

def cyl(parent, name, material, loc, radius, depth, rot=(0, 0, 0), bevel=0.0, verts=20):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth)
    o = bpy.context.active_object
    return _finish(o, parent, name, loc, rot, material, min(bevel, radius * 0.3) if bevel else 0, True)

def cone(parent, name, material, loc, r1, r2, depth, rot=(0, 0, 0), bevel=0.0, verts=20):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth)
    o = bpy.context.active_object
    return _finish(o, parent, name, loc, rot, material, min(bevel, min(r1, max(r2, 0.005)) * 0.3) if bevel else 0, True)

def sph(parent, name, material, loc, scale, bevel=0.0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=0.5)
    o = bpy.context.active_object
    o.scale = Vector(scale)
    return _finish(o, parent, name, loc, (0, 0, 0), material, 0, True)

def torus(parent, name, material, loc, major, minor, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=24, minor_segments=10)
    o = bpy.context.active_object
    return _finish(o, parent, name, loc, rot, material, 0, True)

# 导出当前场景为 FBX（空物体层级保留，网格修饰器应用）
def export(path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_mesh_modifiers=True)
    print("BD-EXPORT " + path)

# ================================================================
#  武器：13 把卡通枪械（Bevel 柔边 + 导轨槽/螺丝/握把纹等细节）
#  每把 = 一个根空物体(枪名) + 网格零件 + Muzzle 空物体 [+ Barrels 枢轴]
# ================================================================
def _sights(root, m, y, zb, zf):
    box(root, "rsight", m, (0, y, zb), (0.03, 0.04, 0.025), bevel=0.006)
    box(root, "fsight", m, (0, y, zf), (0.018, 0.045, 0.018), bevel=0.005)

def _guard(root, m, y, z):
    box(root, "tgB", m, (0, y, z), (0.022, 0.018, 0.09), bevel=0.006)
    box(root, "tgF", m, (0, y + 0.035, z + 0.035), (0.022, 0.07, 0.018), bevel=0.006)
    box(root, "tgBk", m, (0, y + 0.035, z - 0.035), (0.022, 0.07, 0.018), bevel=0.006)
    box(root, "trig", m, (0, y + 0.025, z - 0.01), (0.015, 0.05, 0.015), rot=(10, 0, 0), bevel=0.005)

def _screws(root, m, x, ys, zs, r=0.011):
    i = 0
    for y in ys:
        for z in zs:
            cyl(root, "scr%d" % i, m, (x, y, z), r, 0.012, rot=(0, 0, 90), bevel=0.003, verts=12)
            i += 1

def _rail_slots(root, m, y, z0, z1, n=5):
    for i in range(n):
        z = z0 + (z1 - z0) * i / max(n - 1, 1)
        box(root, "slot%d" % i, m, (0, y, z), (0.042, 0.008, 0.02), bevel=0.003)

def _grip_ridges(root, m, y0, z, n=3, tilt=14):
    for i in range(n):
        box(root, "ridge%d" % i, m, (0, y0 - i * 0.035, z - i * 0.008), (0.078, 0.012, 0.1), rot=(tilt, 0, 0), bevel=0.004)

def w_pistol(root, mz):
    body = mat("gun_teal", (0.2, 0.65, 0.7, 1)); acc = _MATS["gun_yellow"]; dark = _MATS["dark"]
    box(root, "frame", body, (0, 0.02, 0.1), (0.09, 0.12, 0.3), bevel=0.015)
    box(root, "slide", acc, (0, 0.1, 0.11), (0.095, 0.055, 0.3), bevel=0.012)
    for i in range(4):  # 套筒防滑纹
        box(root, "serr%d" % i, dark, (0, 0.1, -0.02 - i * 0.022), (0.097, 0.04, 0.008), bevel=0.002)
    box(root, "grip", body, (0, -0.09, -0.01), (0.075, 0.16, 0.1), rot=(14, 0, 0), bevel=0.014)
    box(root, "gripCap", acc, (0, -0.165, -0.035), (0.08, 0.03, 0.11), rot=(14, 0, 0), bevel=0.008)
    _grip_ridges(root, dark, -0.06, -0.055, 3, 14)
    cyl(root, "barrel", dark, (0, 0.1, 0.28), 0.023, 0.1, rot=(90, 0, 0), bevel=0.004)
    cyl(root, "boltL", dark, (0.05, 0.05, 0.05), 0.02, 0.012, rot=(0, 0, 90), verts=12)
    cyl(root, "boltR", dark, (-0.05, 0.05, 0.05), 0.02, 0.012, rot=(0, 0, 90), verts=12)
    _sights(root, dark, 0.145, 0.0, 0.24)
    _guard(root, dark, -0.035, 0.06)
    sph(root, "brandL", _MATS["gun_gold"], (0.048, 0.02, 0.04), (0.02, 0.02, 0.012))
    sph(root, "brandR", _MATS["gun_gold"], (-0.048, 0.02, 0.04), (0.02, 0.02, 0.012))
    box(root, "hammer", dark, (0, 0.13, -0.03), (0.03, 0.045, 0.03), rot=(-20, 0, 0), bevel=0.006)
    empty("Muzzle", root, mz)

def w_phone(root, mz):
    body = mat("gun_pink", (0.95, 0.45, 0.65, 1)); dark = _MATS["dark"]
    acc = mat("gun_ice", (0.5, 0.85, 1.0, 1))
    box(root, "case", dark, (0, 0.03, 0.045), (0.1, 0.18, 0.032), rot=(-15, 0, 0), bevel=0.014)
    box(root, "body", body, (0, 0.032, 0.062), (0.09, 0.17, 0.03), rot=(-15, 0, 0), bevel=0.012)
    box(root, "screen", acc, (0, 0.034, 0.078), (0.075, 0.14, 0.01), rot=(-15, 0, 0), bevel=0.008)
    box(root, "notch", dark, (0, 0.103, 0.082), (0.03, 0.012, 0.008), rot=(-15, 0, 0), bevel=0.004)
    box(root, "camMod", body, (0.022, 0.1, 0.042), (0.045, 0.045, 0.018), rot=(-15, 0, 0), bevel=0.008)
    cyl(root, "lens1", dark, (0.012, 0.108, 0.046), 0.014, 0.008, rot=(75, 0, 0), verts=16)
    cyl(root, "lens2", dark, (0.034, 0.092, 0.042), 0.014, 0.008, rot=(75, 0, 0), verts=16)
    torus(root, "lensRing", _MATS["gun_gold"], (0.012, 0.108, 0.049), 0.016, 0.004, rot=(75, 0, 0))
    sph(root, "lensGlint", _MATS["glow_cyan"], (0.012, 0.111, 0.05), (0.008, 0.008, 0.005))
    box(root, "flash", _MATS["led"], (-0.02, 0.1, 0.046), (0.015, 0.015, 0.012), rot=(-15, 0, 0), bevel=0.004)
    box(root, "btnSide", acc, (0.052, 0.05, 0.05), (0.008, 0.04, 0.015), rot=(-15, 0, 0), bevel=0.003)
    box(root, "btnSide2", acc, (0.052, 0.0, 0.046), (0.008, 0.03, 0.015), rot=(-15, 0, 0), bevel=0.003)
    box(root, "home", dark, (0, -0.05, 0.08), (0.02, 0.02, 0.008), rot=(-15, 0, 0), bevel=0.006)
    box(root, "speaker", dark, (0, 0.125, 0.078), (0.03, 0.008, 0.012), rot=(-15, 0, 0))
    cyl(root, "strap", dark, (-0.05, -0.1, 0.05), 0.012, 0.045, rot=(0, 0, 18), verts=10)
    empty("Muzzle", root, mz)

def w_smg(root, mz):
    body = _MATS["gun_green"]; acc = _MATS["gun_yellow"]; dark = _MATS["dark"]; brown = _MATS["gun_brown"]
    box(root, "receiver", body, (0, 0.02, 0.08), (0.09, 0.13, 0.36), bevel=0.016)
    box(root, "rail", dark, (0, 0.095, 0.08), (0.04, 0.02, 0.3), bevel=0.005)
    _rail_slots(root, dark, 0.108, -0.04, 0.2, 5)
    cyl(root, "shroud", dark, (0, 0.03, 0.3), 0.05, 0.14, rot=(90, 0, 0), bevel=0.006)
    for i in range(6):  # 散热孔
        a = i * math.pi / 3
        cyl(root, "vent%d" % i, body, (math.cos(a) * 0.052, 0.03 + math.sin(a) * 0.052, 0.3), 0.009, 0.02, rot=(0, 90, 0) if False else (90, 0, 0), verts=8)
    cyl(root, "barrel", dark, (0, 0.03, 0.38), 0.03, 0.08, rot=(90, 0, 0), bevel=0.004)
    box(root, "mag", acc, (0, -0.1, 0.06), (0.055, 0.15, 0.08), rot=(6, 0, 0), bevel=0.01)
    for i in range(4):
        sph(root, "pea%d" % i, acc, (0, 0.045, 0.1 + i * 0.045), (0.04, 0.04, 0.04))
    box(root, "foregrip", brown, (0, -0.06, 0.22), (0.045, 0.1, 0.05), rot=(8, 0, 0), bevel=0.01)
    box(root, "stock", brown, (0, 0.01, -0.12), (0.05, 0.09, 0.1), bevel=0.012)
    _sights(root, dark, 0.12, -0.05, 0.26)
    _guard(root, dark, -0.045, 0.08)
    for i in range(3):
        box(root, "ventS%d" % i, dark, (0.048, 0.04, 0.02 + i * 0.06), (0.012, 0.05, 0.03), bevel=0.003)
    sph(root, "sightGlow", _MATS["glow_green"], (0, 0.125, 0.26), (0.018, 0.018, 0.018))
    _screws(root, dark, 0.048, [-0.01, 0.06], [-0.04, 0.16])
    empty("Muzzle", root, mz)

def w_rifle(root, mz):
    body = mat("gun_orange", (0.95, 0.5, 0.15, 1)); acc = _MATS["gun_green"]; dark = _MATS["dark"]
    bd = mat("gun_orange_d", (0.85, 0.4, 0.1, 1))
    box(root, "body", body, (0, 0.02, 0.12), (0.08, 0.12, 0.52), bevel=0.016)
    box(root, "stripeL", bd, (0.045, 0.02, 0.12), (0.015, 0.08, 0.44), bevel=0.004)
    box(root, "stripeR", bd, (-0.045, 0.02, 0.12), (0.015, 0.08, 0.44), bevel=0.004)
    box(root, "rail", dark, (0, 0.09, 0.12), (0.035, 0.02, 0.4), bevel=0.005)
    _rail_slots(root, dark, 0.102, -0.04, 0.28, 6)
    cyl(root, "barrel", dark, (0, 0.03, 0.46), 0.03, 0.2, rot=(90, 0, 0), bevel=0.004)
    cyl(root, "brake", dark, (0, 0.03, 0.55), 0.045, 0.05, rot=(90, 0, 0), bevel=0.006)
    for i in range(3):  # 制退器开口
        box(root, "brakeSlot%d" % i, body, (0, 0.03, 0.53 + i * 0.02), (0.092, 0.02, 0.008), bevel=0.002)
    cyl(root, "muzzleRing", _MATS["gun_gold"], (0, 0.03, 0.58), 0.035, 0.012, rot=(90, 0, 0))
    box(root, "stock", acc, (0, 0.01, -0.16), (0.07, 0.12, 0.16), bevel=0.014)
    box(root, "leaf1", acc, (0.035, 0.09, -0.22), (0.02, 0.08, 0.1), rot=(0, 0, 25), bevel=0.006)
    box(root, "leaf2", acc, (-0.035, 0.09, -0.22), (0.02, 0.08, 0.1), rot=(0, 0, -25), bevel=0.006)
    box(root, "mag", body, (0, -0.09, 0.06), (0.05, 0.14, 0.07), rot=(12, 0, 0), bevel=0.01)
    _sights(root, dark, 0.115, -0.05, 0.34)
    _guard(root, dark, -0.04, 0.12)
    for i in range(3):
        box(root, "groove%d" % i, dark, (0, 0.02, -0.13 - i * 0.045), (0.075, 0.1, 0.012), bevel=0.003)
    _screws(root, dark, 0.042, [0.0, 0.06], [-0.02, 0.22])
    empty("Muzzle", root, mz)

def w_shotgun(root, mz):
    body = mat("gun_red", (0.85, 0.25, 0.2, 1)); acc = _MATS["cream"]; dark = _MATS["dark"]
    brown = _MATS["gun_brown"]; gray = _MATS["gun_gray"]
    sph(root, "cap", body, (0, 0.03, 0.02), (0.14, 0.11, 0.22))
    for i in range(6):  # 蘑菇斑点
        sph(root, "dot%d" % i, acc,
            (math.sin(i * 2.1) * 0.075, 0.115, 0.02 + math.cos(i * 2.1) * 0.115), (0.035, 0.035, 0.035))
    cyl(root, "tube1", dark, (0.026, 0.02, 0.3), 0.038, 0.3, rot=(90, 0, 0), bevel=0.005)
    cyl(root, "tube2", dark, (-0.026, 0.02, 0.3), 0.038, 0.3, rot=(90, 0, 0), bevel=0.005)
    torus(root, "tubeRing", _MATS["gun_gold"], (0, 0.02, 0.16), 0.055, 0.008, rot=(90, 0, 0))
    box(root, "heatshield", gray, (0, 0.065, 0.3), (0.09, 0.02, 0.24), bevel=0.005)
    for i in range(5):
        box(root, "heat%d" % i, dark, (0, 0.077, 0.21 + i * 0.045), (0.05, 0.008, 0.02), bevel=0.002)
    box(root, "pump", brown, (0, -0.04, 0.22), (0.07, 0.06, 0.15), bevel=0.012)
    for i in range(3):
        box(root, "pumpG%d" % i, dark, (0, -0.04, 0.17 + i * 0.05), (0.075, 0.065, 0.012), bevel=0.003)
    box(root, "stock", brown, (0, 0, -0.14), (0.07, 0.11, 0.14), bevel=0.014)
    for i in range(4):  # 侧鞍备弹
        cyl(root, "shell%d" % i, body, (0.045, 0.03, -0.1 - i * 0.035), 0.018, 0.06, rot=(90, 0, 0), verts=12)
        cyl(root, "shellCap%d" % i, _MATS["gun_gold"], (0.045, 0.03, -0.115 - i * 0.035), 0.019, 0.016, rot=(90, 0, 0), verts=12)
    sph(root, "bead", acc, (0, 0.08, 0.42), (0.02, 0.02, 0.02))
    _guard(root, dark, -0.05, 0.05)
    empty("Muzzle", root, mz)

def w_lmg(root, mz):
    body = _MATS["gun_brown"]; acc = _MATS["gun_yellow"]; dark = _MATS["dark"]
    box(root, "body", body, (0, 0.02, 0.1), (0.11, 0.15, 0.44), bevel=0.018)
    box(root, "rail", dark, (0, 0.105, 0.1), (0.04, 0.02, 0.34), bevel=0.005)
    _rail_slots(root, dark, 0.117, -0.04, 0.24, 6)
    cyl(root, "drum", acc, (0, -0.06, 0.05), 0.13, 0.08, bevel=0.01)
    torus(root, "drumRim", dark, (0, -0.06, 0.05), 0.115, 0.012, rot=(90, 0, 0))
    box(root, "drumWin", _MATS["glow_amber"], (0, -0.06, 0.115), (0.05, 0.05, 0.015), bevel=0.006)
    cyl(root, "barrel", dark, (0, 0.04, 0.4), 0.04, 0.22, rot=(90, 0, 0), bevel=0.005)
    cyl(root, "barrelRing", dark, (0, 0.04, 0.48), 0.045, 0.012, rot=(90, 0, 0))
    box(root, "handle", dark, (0, 0.12, 0.28), (0.03, 0.05, 0.12), bevel=0.008)
    for i in range(8):  # 向日葵花瓣
        a = i * math.pi / 4
        box(root, "petal%d" % i, acc,
            (math.cos(a) * 0.06, 0.04 + math.sin(a) * 0.06, 0.5), (0.04, 0.04, 0.018), rot=(0, 0, math.degrees(a)), bevel=0.008)
    sph(root, "flowerCore", body, (0, 0.04, 0.5), (0.045, 0.045, 0.02))
    box(root, "bipodL", dark, (0.04, -0.08, 0.35), (0.015, 0.14, 0.015), rot=(0, 0, 18), bevel=0.004)
    box(root, "bipodR", dark, (-0.04, -0.08, 0.35), (0.015, 0.14, 0.015), rot=(0, 0, -18), bevel=0.004)
    _sights(root, dark, 0.13, -0.06, 0.3)
    _guard(root, dark, -0.05, 0.1)
    _screws(root, dark, 0.058, [-0.02, 0.05], [-0.06, 0.14])
    empty("Muzzle", root, mz)

def w_sniper(root, mz):
    body = mat("gun_corn", (0.55, 0.75, 0.3, 1)); acc = mat("gun_corn_y", (0.98, 0.85, 0.3, 1))
    dark = _MATS["dark"]; brown = _MATS["gun_brown"]
    box(root, "body", body, (0, 0.02, 0.1), (0.07, 0.12, 0.58), bevel=0.014)
    cyl(root, "barrel", acc, (0, 0.03, 0.52), 0.028, 0.4, rot=(90, 0, 0), bevel=0.004)
    for i in range(5):  # 玉米环
        cyl(root, "ring%d" % i, body, (0, 0.03, 0.38 + i * 0.06), 0.042, 0.024, rot=(90, 0, 0), bevel=0.006)
    cyl(root, "scope", dark, (0, 0.11, 0.05), 0.04, 0.2, rot=(90, 0, 0), bevel=0.005)
    torus(root, "scopeRing1", _MATS["gun_gold"], (0, 0.11, -0.02), 0.042, 0.006, rot=(90, 0, 0))
    torus(root, "scopeRing2", _MATS["gun_gold"], (0, 0.11, 0.12), 0.042, 0.006, rot=(90, 0, 0))
    sph(root, "lens", _MATS["glow_cyan"], (0, 0.11, 0.15), (0.05, 0.05, 0.02))
    sph(root, "lensRear", _MATS["glow_cyan"], (0, 0.11, -0.055), (0.035, 0.035, 0.015))
    box(root, "scopeMount", dark, (0, 0.075, 0.05), (0.025, 0.04, 0.06), bevel=0.006)
    cyl(root, "bolt", dark, (0.05, 0.04, -0.05), 0.015, 0.08, rot=(0, 0, 70), verts=12)
    sph(root, "boltKnob", dark, (0.085, 0.065, -0.05), (0.025, 0.025, 0.025))
    box(root, "stock", brown, (0, 0, -0.22), (0.06, 0.12, 0.16), bevel=0.014)
    box(root, "cheek", brown, (0, 0.08, -0.22), (0.05, 0.04, 0.12), bevel=0.01)
    box(root, "bipodL", dark, (0.035, -0.06, 0.42), (0.012, 0.11, 0.012), rot=(0, 0, 20), bevel=0.003)
    box(root, "bipodR", dark, (-0.035, -0.06, 0.42), (0.012, 0.11, 0.012), rot=(0, 0, -20), bevel=0.003)
    _guard(root, dark, -0.04, 0.05)
    _screws(root, dark, 0.038, [0.0, 0.05], [-0.1, 0.18])
    empty("Muzzle", root, mz)

def w_minigun(root, mz):
    body = mat("gun_nut", (0.52, 0.36, 0.2, 1)); acc = _MATS["gun_gray"]; dark = _MATS["dark"]
    yel = _MATS["gun_yellow"]
    box(root, "receiver", body, (0, 0.03, 0.05), (0.13, 0.16, 0.32), bevel=0.018)
    box(root, "topcover", acc, (0, 0.12, 0.05), (0.1, 0.03, 0.28), bevel=0.008)
    box(root, "ammo", acc, (0.1, -0.03, 0.05), (0.07, 0.12, 0.18), bevel=0.012)
    for i in range(5):  # 弹链
        box(root, "belt%d" % i, yel, (0.07 - i * 0.014, 0.05 + i * 0.01, 0.13), (0.02, 0.03, 0.05), rot=(0, 0, -i * 8), bevel=0.005)
    barrels = empty("Barrels", root, (0, 0.04, 0.26))
    for i in range(6):
        a = i * math.pi / 3
        cyl(barrels, "b%d" % i, acc, (math.cos(a) * 0.04, math.sin(a) * 0.04, 0.14), 0.025, 0.28, rot=(90, 0, 0), bevel=0.004)
    cyl(barrels, "hub", dark, (0, 0, 0.28), 0.035, 0.04, rot=(90, 0, 0))
    cyl(barrels, "clamp", dark, (0, 0, 0.06), 0.09, 0.03, rot=(90, 0, 0), bevel=0.006)
    cyl(root, "tipRing", _MATS["gun_gold"], (0, 0.04, 0.52), 0.075, 0.012, rot=(90, 0, 0))
    box(root, "carryhandle", dark, (0, 0.16, 0.05), (0.03, 0.05, 0.14), bevel=0.008)
    box(root, "grip", body, (0, -0.07, -0.06), (0.055, 0.12, 0.07), rot=(15, 0, 0), bevel=0.012)
    _grip_ridges(root, dark, -0.05, -0.1, 3, 15)
    for i in range(3):
        box(root, "ventL%d" % i, dark, (0.068, 0.06, 0.0 + i * 0.06), (0.012, 0.06, 0.03), bevel=0.003)
    empty("Muzzle", root, mz)

def w_vulcan(root, mz):
    body = mat("gun_vulcan", (0.22, 0.2, 0.22, 1)); acc = _MATS["gun_gold"]; glow = _MATS["glow_red"]
    dark = _MATS["dark"]
    box(root, "receiver", body, (0, 0.03, 0.05), (0.16, 0.19, 0.36), bevel=0.02)
    box(root, "topcover", acc, (0, 0.14, 0.05), (0.12, 0.035, 0.3), bevel=0.01)
    box(root, "ventL", glow, (0.085, 0.05, 0.1), (0.015, 0.08, 0.16), bevel=0.005)
    box(root, "ventR", glow, (-0.085, 0.05, 0.1), (0.015, 0.08, 0.16), bevel=0.005)
    box(root, "trimL", acc, (0.082, 0.1, 0.05), (0.012, 0.02, 0.28), bevel=0.003)
    box(root, "trimR", acc, (-0.082, 0.1, 0.05), (0.012, 0.02, 0.28), bevel=0.003)
    cyl(root, "drum", acc, (0, -0.09, 0.04), 0.16, 0.1, bevel=0.012)
    torus(root, "drumRim", body, (0, -0.09, 0.04), 0.14, 0.015, rot=(90, 0, 0))
    cyl(root, "drumCap", body, (0, -0.14, 0.04), 0.12, 0.04, bevel=0.008)
    for i in range(7):  # 爆裂弹链
        box(root, "belt%d" % i, glow, (0.09 - i * 0.016, 0.06 + i * 0.012, 0.15), (0.022, 0.032, 0.055), rot=(0, 0, -i * 9), bevel=0.005)
    barrels = empty("Barrels", root, (0, 0.04, 0.28))
    for i in range(8):
        a = i * math.pi / 4
        cyl(barrels, "b%d" % i, acc if i % 2 == 0 else body,
            (math.cos(a) * 0.055, math.sin(a) * 0.055, 0.16), 0.028, 0.32, rot=(90, 0, 0), bevel=0.004)
    cyl(barrels, "hub", glow, (0, 0, 0.33), 0.04, 0.04, rot=(90, 0, 0))
    cyl(barrels, "clamp", body, (0, 0, 0.06), 0.11, 0.03, rot=(90, 0, 0), bevel=0.008)
    cyl(barrels, "clamp2", body, (0, 0, 0.2), 0.11, 0.03, rot=(90, 0, 0), bevel=0.008)
    box(root, "carryhandle", acc, (0, 0.18, 0.05), (0.035, 0.05, 0.16), bevel=0.01)
    box(root, "grip", body, (0, -0.08, -0.08), (0.06, 0.13, 0.075), rot=(15, 0, 0), bevel=0.012)
    _grip_ridges(root, dark, -0.06, -0.115, 3, 15)
    box(root, "stock", body, (0, 0.02, -0.16), (0.09, 0.13, 0.12), bevel=0.014)
    for i in range(3):
        sph(root, "rivetL%d" % i, acc, (0.082, 0.0, -0.04 + i * 0.09), (0.018, 0.018, 0.012))
        sph(root, "rivetR%d" % i, acc, (-0.082, 0.0, -0.04 + i * 0.09), (0.018, 0.018, 0.012))
    box(root, "hazard", _MATS["hazard_y"], (0, 0.165, 0.15), (0.06, 0.012, 0.08), rot=(0, 45, 0), bevel=0.002)
    empty("Muzzle", root, mz)

def w_flamer(root, mz):
    body = mat("gun_red", (0.9, 0.2, 0.12, 1)); acc = _MATS["gun_green"]; dark = _MATS["dark"]
    brown = _MATS["gun_brown"]; cream = _MATS["cream"]
    sph(root, "tank", body, (0, -0.02, 0.05), (0.13, 0.13, 0.24))
    sph(root, "tankTip", acc, (0, -0.02, 0.19), (0.065, 0.065, 0.05))
    torus(root, "tankBand", acc, (0, -0.02, 0.05), 0.125, 0.015, rot=(90, 0, 0))
    torus(root, "tankBand2", acc, (0, -0.02, -0.06), 0.115, 0.012, rot=(90, 0, 0))
    cyl(root, "gauge", cream, (0.07, 0.06, 0.02), 0.03, 0.024, rot=(0, 0, 90), bevel=0.004, verts=16)
    box(root, "needle", _MATS["gun_red"], (0.07, 0.075, 0.035), (0.008, 0.03, 0.008), rot=(0, 0, -30), bevel=0.002)
    cyl(root, "hose", dark, (0.05, 0.04, 0.14), 0.018, 0.2, rot=(70, 0, -20), bevel=0.004, verts=12)
    cyl(root, "nozzle", _MATS["gun_orange"], (0, 0.04, 0.34), 0.05, 0.16, rot=(90, 0, 0), bevel=0.006)
    cyl(root, "nozzleTip", dark, (0, 0.04, 0.42), 0.06, 0.04, rot=(90, 0, 0), bevel=0.006)
    sph(root, "pilot", _MATS["glow_orange"], (0, 0.04, 0.46), (0.035, 0.035, 0.035))
    box(root, "grip", brown, (0, -0.07, 0.22), (0.045, 0.1, 0.05), rot=(12, 0, 0), bevel=0.01)
    box(root, "warn1", _MATS["hazard_y"], (0, 0.045, 0.12), (0.13, 0.03, 0.05), rot=(0, 0, 25), bevel=0.002)
    box(root, "warn2", dark, (0, 0.045, 0.19), (0.13, 0.03, 0.05), rot=(0, 0, 25), bevel=0.002)
    cyl(root, "valve", _MATS["gun_red"], (-0.075, 0.02, 0.05), 0.05, 0.024, rot=(0, 0, 90), bevel=0.006, verts=14)
    empty("Muzzle", root, mz)

def w_freezer(root, mz):
    body = mat("gun_ice", (0.55, 0.85, 1.0, 1)); acc = _MATS["cream"]; dark = _MATS["dark"]
    box(root, "body", body, (0, 0.02, 0.1), (0.09, 0.12, 0.34), bevel=0.016)
    cyl(root, "tank", acc, (0, -0.07, 0.06), 0.07, 0.18, bevel=0.008)
    torus(root, "tankRim", body, (0, -0.07, 0.06), 0.062, 0.01, rot=(90, 0, 0))
    cyl(root, "tankCap", body, (0, -0.13, 0.06), 0.05, 0.04, bevel=0.006)
    box(root, "crystal", _MATS["glow_cyan"], (0, 0.04, 0.32), (0.055, 0.055, 0.13), rot=(0, 45, 0), bevel=0.01)
    torus(root, "frostring", acc, (0, 0.04, 0.4), 0.055, 0.012, rot=(90, 0, 0))
    box(root, "fin1", body, (0.05, 0.07, 0.18), (0.015, 0.07, 0.11), bevel=0.005)
    box(root, "fin2", body, (-0.05, 0.07, 0.18), (0.015, 0.07, 0.11), bevel=0.005)
    box(root, "fin3", body, (0, 0.1, 0.12), (0.015, 0.06, 0.11), bevel=0.005)
    _sights(root, dark, 0.1, -0.04, 0.24)
    _guard(root, dark, -0.04, 0.08)
    box(root, "snow1", acc, (0.048, 0.02, 0.08), (0.012, 0.07, 0.07), bevel=0.002)
    box(root, "snow2", acc, (0.048, 0.02, 0.08), (0.012, 0.07, 0.07), rot=(45, 0, 0), bevel=0.002)
    cyl(root, "pipe", dark, (-0.05, -0.02, 0.2), 0.015, 0.24, rot=(70, 0, 25), bevel=0.003, verts=10)
    empty("Muzzle", root, mz)

def w_grenade(root, mz):
    body = mat("gun_cherry", (0.85, 0.18, 0.22, 1)); acc = _MATS["gun_green"]; dark = _MATS["dark"]
    brown = _MATS["gun_brown"]
    cyl(root, "tube", body, (0, 0.03, 0.15), 0.085, 0.38, rot=(90, 0, 0), bevel=0.008)
    torus(root, "rim1", acc, (0, 0.03, 0.34), 0.088, 0.012, rot=(90, 0, 0))
    torus(root, "rim2", acc, (0, 0.03, 0.02), 0.082, 0.01, rot=(90, 0, 0))
    torus(root, "band", _MATS["gun_gold"], (0, 0.03, 0.24), 0.086, 0.01, rot=(90, 0, 0))
    box(root, "frame", dark, (0, -0.04, 0.1), (0.05, 0.06, 0.3), bevel=0.01)
    box(root, "stock", brown, (0, 0, -0.1), (0.07, 0.11, 0.15), bevel=0.014)
    box(root, "ladder", dark, (0, 0.11, 0.12), (0.03, 0.06, 0.08), rot=(-15, 0, 0), bevel=0.008)
    box(root, "frontSight", dark, (0, 0.09, 0.32), (0.015, 0.05, 0.015), bevel=0.004)
    sph(root, "cherry", body, (0, 0.13, -0.02), (0.065, 0.065, 0.065))
    cyl(root, "cherryStem", acc, (0.02, 0.21, -0.02), 0.012, 0.09, rot=(0, 0, 20), bevel=0.003, verts=10)
    box(root, "safety", _MATS["gun_gold"], (0.05, 0.0, 0.02), (0.015, 0.06, 0.03), rot=(0, 0, 20), bevel=0.004)
    _guard(root, dark, -0.06, 0.12)
    empty("Muzzle", root, mz)

def w_laser(root, mz):
    body = mat("gun_purple", (0.6, 0.3, 0.85, 1)); acc = _MATS["glow_cyan"]; dark = _MATS["dark"]
    star = _MATS["star"]
    box(root, "body", body, (0, 0.02, 0.1), (0.08, 0.11, 0.36), bevel=0.016)
    box(root, "stripL", acc, (0.045, 0.02, 0.1), (0.012, 0.06, 0.28), bevel=0.003)
    box(root, "stripR", acc, (-0.045, 0.02, 0.1), (0.012, 0.06, 0.28), bevel=0.003)
    box(root, "wing1", body, (0.06, 0.02, 0.16), (0.07, 0.02, 0.15), rot=(0, 15, 0), bevel=0.006)
    box(root, "wing2", body, (-0.06, 0.02, 0.16), (0.07, 0.02, 0.15), rot=(0, -15, 0), bevel=0.006)
    cyl(root, "emitter", acc, (0, 0.03, 0.32), 0.04, 0.12, rot=(90, 0, 0), bevel=0.005)
    torus(root, "emitterRing", body, (0, 0.03, 0.28), 0.05, 0.012, rot=(90, 0, 0))
    box(root, "star1", star, (0, 0.1, 0.34), (0.02, 0.08, 0.02), rot=(0, 0, 45), bevel=0.005)
    box(root, "star2", star, (0, 0.1, 0.34), (0.08, 0.02, 0.02), rot=(0, 0, 45), bevel=0.005)
    cyl(root, "antenna", acc, (0, 0.09, -0.04), 0.012, 0.16, rot=(-15, 0, 0), bevel=0.002, verts=10)
    sph(root, "antennaTip", _MATS["glow_pink"], (0, 0.132, -0.061), (0.02, 0.02, 0.02))
    cyl(root, "cell", _MATS["glow_pink"], (0, -0.05, 0.02), 0.045, 0.12, bevel=0.006)
    sph(root, "btnPower", _MATS["gun_red"], (0.042, 0.05, 0.0), (0.02, 0.02, 0.012))
    _guard(root, dark, -0.04, 0.08)
    empty("Muzzle", root, mz)

WEAPONS = {
    "pistol":  (w_pistol,  (0, 0.1, 0.35)),
    "phone":   (w_phone,   (0, 0.1, 0.12)),
    "smg":     (w_smg,     (0, 0.03, 0.44)),
    "rifle":   (w_rifle,   (0, 0.03, 0.6)),
    "shotgun": (w_shotgun, (0, 0.02, 0.48)),
    "lmg":     (w_lmg,     (0, 0.04, 0.54)),
    "sniper":  (w_sniper,  (0, 0.03, 0.74)),
    "minigun": (w_minigun, (0, 0.04, 0.58)),
    "vulcan":  (w_vulcan,  (0, 0.04, 0.64)),
    "flamer":  (w_flamer,  (0, 0.04, 0.5)),
    "freezer": (w_freezer, (0, 0.04, 0.44)),
    "grenade": (w_grenade, (0, 0.03, 0.44)),
    "laser":   (w_laser,   (0, 0.03, 0.4)),
}

def build_weapons(outdir):
    for wid, (fn, mz) in WEAPONS.items():
        reset()
        root = empty(wid, None, (0, 0, 0))
        fn(root, mz)
        export(os.path.join(outdir, "Weapons", wid + ".fbx"))

# ================================================================
#  僵尸：6 种（Visual 枢轴层级 + 滑稽五官 + 类型道具）
#  层级契约（运行时动画依赖）：Visual/ArmL ArmR LegL LegR Head Prop
# ================================================================
def _z_leg(vis, name, x, mats):
    pants, shoe, ew, sole = mats
    leg = empty(name, vis, (x, 0.72, 0))
    box(leg, "mesh", pants, (0, -0.32, 0), (0.19, 0.64, 0.2), bevel=0.05)
    box(leg, "shoe", shoe, (0, -0.62, 0.05), (0.21, 0.12, 0.34), bevel=0.045)
    box(leg, "toe", shoe, (0, -0.63, 0.2), (0.19, 0.1, 0.08), bevel=0.04)
    box(leg, "lace1", ew, (0, -0.565, 0.1), (0.13, 0.018, 0.03), bevel=0.006)
    box(leg, "lace2", ew, (0, -0.565, 0.16), (0.13, 0.018, 0.03), bevel=0.006)
    box(leg, "sole", sole, (0, -0.685, 0.05), (0.22, 0.03, 0.36), bevel=0.01)
    return leg

def _z_arm(vis, name, x, skin, shirt):
    arm = empty(name, vis, (x, 1.32, 0))
    box(arm, "mesh", skin, (0, -0.26, 0), (0.17, 0.52, 0.17), bevel=0.06)
    box(arm, "cuff", shirt, (0, -0.05, 0), (0.19, 0.08, 0.19), bevel=0.03)
    sph(arm, "hand", skin, (0, -0.54, 0), (0.2, 0.2, 0.2))
    # 三根滑稽手指 + 拇指
    sx = 0.055 if x < 0 else -0.055
    for i in range(3):
        box(arm, "fin%d" % i, skin, (-0.05 + i * 0.05, -0.66, 0.04), (0.04, 0.09, 0.05), bevel=0.018)
    box(arm, "thumb", skin, (sx, -0.56, 0.06), (0.045, 0.08, 0.05), rot=(0, 0, 30 if x < 0 else -30), bevel=0.018)
    return arm

def _z_head(vis, zid, skin, mats):
    hair, ew, black, tongue = mats
    head = empty("Head", vis, (0, 1.66, 0))
    sph(head, "skull", skin, (0, 0, 0), (0.58, 0.54, 0.52))
    box(head, "jaw", skin, (0, -0.24, 0.08), (0.34, 0.18, 0.3), bevel=0.07)
    sph(head, "chin", skin, (0, -0.3, 0.12), (0.18, 0.1, 0.18))
    box(head, "nose", skin, (0, -0.03, 0.27), (0.09, 0.1, 0.08), bevel=0.03)
    sph(head, "earL", skin, (-0.3, 0.02, 0), (0.09, 0.11, 0.07))
    sph(head, "earR", skin, (0.3, 0.02, 0), (0.09, 0.11, 0.07))
    if zid != "tank" and zid != "bucket":
        box(head, "hair1", hair, (-0.08, 0.28, 0.05), (0.06, 0.14, 0.06), rot=(0, 0, 15), bevel=0.02)
        box(head, "hair2", hair, (0.04, 0.3, 0.02), (0.06, 0.16, 0.06), rot=(0, 0, -8), bevel=0.02)
        box(head, "hair3", hair, (0.14, 0.26, 0.06), (0.05, 0.12, 0.05), rot=(0, 0, -20), bevel=0.018)
    # 凸眼 + 错位眼珠（斗鸡眼喜剧效果）
    sph(head, "eyeL", ew, (-0.12, 0.07, 0.2), (0.13, 0.13, 0.09))
    sph(head, "eyeR", ew, (0.12, 0.07, 0.2), (0.13, 0.13, 0.09))
    sph(head, "pupilL", black, (-0.1, 0.07, 0.265), (0.05, 0.05, 0.04))
    sph(head, "pupilR", black, (0.14, 0.07, 0.265), (0.05, 0.05, 0.04))
    sph(head, "glintL", ew, (-0.085, 0.09, 0.29), (0.018, 0.018, 0.012))
    sph(head, "glintR", ew, (0.155, 0.09, 0.29), (0.018, 0.018, 0.012))
    # 嘴 + 歪牙 + 舌头
    box(head, "mouth", black, (0, -0.18, 0.24), (0.18, 0.05, 0.03), bevel=0.02)
    box(head, "tooth", ew, (0.04, -0.14, 0.25), (0.045, 0.045, 0.02), bevel=0.01)
    box(head, "tooth2", ew, (-0.05, -0.145, 0.25), (0.04, 0.035, 0.02), bevel=0.008)
    box(head, "tongue", tongue, (0.01, -0.215, 0.24), (0.1, 0.03, 0.03), bevel=0.012)
    # 眉毛/鼻孔
    box(head, "browL", hair, (-0.12, 0.165, 0.245), (0.13, 0.035, 0.03), rot=(0, 0, 14), bevel=0.012)
    box(head, "browR", hair, (0.12, 0.165, 0.245), (0.13, 0.035, 0.03), rot=(0, 0, -14), bevel=0.012)
    box(head, "nostrilL", black, (-0.02, -0.055, 0.31), (0.018, 0.018, 0.015), bevel=0.006)
    box(head, "nostrilR", black, (0.02, -0.055, 0.31), (0.018, 0.018, 0.015), bevel=0.006)
    if zid == "runner":
        gold = _MATS["gold"]
        box(head, "glassL", gold, (-0.12, 0.07, 0.28), (0.15, 0.03, 0.02), bevel=0.01)
        box(head, "glassR", gold, (0.12, 0.07, 0.28), (0.15, 0.03, 0.02), bevel=0.01)
        box(head, "glassB", gold, (0, 0.07, 0.285), (0.1, 0.02, 0.015), bevel=0.006)
        box(head, "headband", _MATS["band_red"], (0, 0.16, 0), (0.6, 0.08, 0.54), bevel=0.03)
    return head

def _z_prop(vis, prop):
    if prop == "cone":
        p = empty("Prop", vis, (0, 2.0, 0))
        co, cd, cream = _MATS["cone_orange"], _MATS["cone_dark"], _MATS["cream"]
        box(p, "base", co, (0, 0, 0), (0.42, 0.05, 0.42), bevel=0.02)
        box(p, "baseIn", cd, (0, 0.055, 0), (0.34, 0.015, 0.34), bevel=0.005)
        cone(p, "cone", co, (0, 0.26, 0), 0.14, 0.035, 0.46, bevel=0.01)
        torus(p, "stripe", cream, (0, 0.18, 0), 0.115, 0.022)
        torus(p, "stripe2", cream, (0, 0.33, 0), 0.08, 0.018)
        sph(p, "tip", cd, (0, 0.5, 0), (0.07, 0.06, 0.07))
    elif prop == "bucket":
        p = empty("Prop", vis, (0, 2.0, 0))
        bg, bd, dark = _MATS["bucket_gray"], _MATS["bucket_dent"], _MATS["dark"]
        cyl(p, "bucket", bg, (0, 0.1, 0), 0.18, 0.34, bevel=0.02)
        torus(p, "rim", dark, (0, 0.27, 0), 0.18, 0.02)
        torus(p, "rimB", dark, (0, -0.06, 0), 0.165, 0.015)
        box(p, "dent1", bd, (0.14, 0.12, 0.15), (0.07, 0.05, 0.02), rot=(0, 35, 12), bevel=0.01)
        box(p, "dent2", bd, (-0.16, 0.04, 0.12), (0.05, 0.04, 0.02), rot=(0, -30, -8), bevel=0.008)
        box(p, "handleL", dark, (-0.17, 0.3, 0), (0.025, 0.1, 0.025), bevel=0.008)
        box(p, "handleR", dark, (0.17, 0.3, 0), (0.025, 0.1, 0.025), bevel=0.008)
        box(p, "handleT", dark, (0, 0.36, 0), (0.36, 0.03, 0.03), bevel=0.01)
    elif prop == "paper":
        p = empty("Prop", vis, (0.5, 1.15, 0.35))
        pw, pg, dark = _MATS["paper_white"], _MATS["photo_gray"], _MATS["dark"]
        R = (-20, -15, 0)
        box(p, "paper", pw, (0, 0, 0), (0.38, 0.3, 0.025), rot=R, bevel=0.01)
        box(p, "headline", dark, (0, 0.11, 0.015), (0.32, 0.05, 0.006), rot=R)
        box(p, "photo", pg, (-0.09, 0.02, 0.015), (0.12, 0.1, 0.005), rot=R)
        box(p, "lines", dark, (0.07, 0.04, 0.015), (0.16, 0.02, 0.006), rot=R)
        box(p, "lines2", dark, (0.07, 0.0, 0.015), (0.16, 0.02, 0.006), rot=R)
        box(p, "lines3", dark, (0.02, -0.08, 0.015), (0.26, 0.02, 0.006), rot=R)
        box(p, "lines4", dark, (0.02, -0.12, 0.015), (0.26, 0.02, 0.006), rot=R)
    elif prop == "tutu":
        p = empty("Prop", vis, (0, 0.9, 0))
        t1, t2, star = _MATS["tutu_pink"], _MATS["tutu_pink2"], _MATS["star"]
        cone(p, "tutu", t1, (0, 0.02, 0), 0.45, 0.24, 0.12, bevel=0.02)
        cone(p, "tutu2", t2, (0, 0.08, 0), 0.36, 0.19, 0.1, bevel=0.018)
        cone(p, "tutu3", t1, (0, 0.14, 0), 0.27, 0.15, 0.08, bevel=0.015)
        cyl(p, "waist", t2, (0, 0.2, 0), 0.21, 0.1, bevel=0.02)
        sph(p, "crown", star, (0, 0.28 + 0.0, 0), (0.2, 0.13, 0.2))
        for i in (-1, 0, 1):
            box(p, "crownT%d" % i, star, (i * 0.08, 0.4, 0), (0.05, 0.08, 0.05), bevel=0.015)
        for i in range(3):
            sph(p, "gem%d" % i, _MATS["glow_pink" if i == 1 else "glow_cyan"], (i * 0.08 - 0.0, 0.3, 0.09), (0.03, 0.03, 0.02))
    elif prop == "helmet":
        p = empty("Prop", vis, (0, 2.0, 0))
        hd, yel, dark = _MATS["helmet_dark"], _MATS["gun_yellow"], _MATS["dark"]
        sph(p, "helmet", hd, (0, -0.02, 0), (0.64, 0.42, 0.6))
        torus(p, "brim", hd, (0, -0.14, 0), 0.3, 0.04)
        box(p, "stripe", yel, (0, 0.13, 0), (0.07, 0.13, 0.52), bevel=0.03)
        for i in range(4):
            a = i * math.pi / 2 + 0.6
            sph(p, "rivet%d" % i, yel, (math.cos(a) * 0.3, -0.1, math.sin(a) * 0.28), (0.045, 0.045, 0.045))
        box(p, "strap", dark, (0, -0.2, 0.18), (0.04, 0.14, 0.03), bevel=0.01)

def build_zombie(zid, prop):
    reset()
    root = empty(zid, None, (0, 0, 0))
    vis = empty("Visual", root, (0, 0, 0))
    skin = _MATS["skin_" + zid]
    shirt = _MATS["shirt_" + zid]
    shirtD = _MATS["shirtD_" + zid]
    pants, ew, black = _MATS["pants"], _MATS["eye_white"], _MATS["black"]
    hair, shoe, collar = _MATS["hair"], _MATS["shoe"], _MATS["collar"]
    # 躯干：胸 + 肚腩 + 衣领 + 驼背
    box(vis, "Body", shirt, (0, 1.08, 0), (0.62, 0.68, 0.4), bevel=0.12)
    sph(vis, "belly", shirt, (0, 0.88, 0.04), (0.58, 0.52, 0.46))
    box(vis, "collarL", collar, (-0.12, 1.44, 0.12), (0.16, 0.08, 0.2), rot=(0, 0, 20), bevel=0.025)
    box(vis, "collarR", collar, (0.12, 1.44, 0.12), (0.16, 0.08, 0.2), rot=(0, 0, -20), bevel=0.025)
    sph(vis, "btn1", black, (0, 1.12, 0.21), (0.04, 0.04, 0.03))
    sph(vis, "btn2", black, (0, 0.98, 0.22), (0.04, 0.04, 0.03))
    if zid == "normal":  # 绅士领带（PvZ 致敬）
        box(vis, "tie", _MATS["tie_red"], (0, 1.28, 0.21), (0.1, 0.12, 0.04), bevel=0.02)
        box(vis, "tieTip", _MATS["tie_red"], (0, 1.08, 0.22), (0.07, 0.3, 0.035), bevel=0.015)
    _z_leg(vis, "LegL", -0.16, (pants, shoe, ew, _MATS["sole"]))
    _z_leg(vis, "LegR", 0.16, (pants, shoe, ew, _MATS["sole"]))
    _z_arm(vis, "ArmL", -0.4, skin, shirt)
    _z_arm(vis, "ArmR", 0.4, skin, shirt)
    # 垫肩/口袋/补丁/腰带金扣/驼背
    sph(vis, "shoulderL", shirt, (-0.36, 1.38, 0), (0.23, 0.2, 0.23))
    sph(vis, "shoulderR", shirt, (0.36, 1.38, 0), (0.23, 0.2, 0.23))
    box(vis, "pocket", shirtD, (-0.15, 1.16, 0.215), (0.11, 0.09, 0.03), bevel=0.012)
    box(vis, "patch", shirtD, (0.15, 0.95, 0.225), (0.12, 0.1, 0.03), rot=(0, 0, 8), bevel=0.012)
    box(vis, "belt", black, (0, 0.74, 0), (0.58, 0.09, 0.4), bevel=0.03)
    box(vis, "buckle", _MATS["gold"], (0, 0.74, 0.21), (0.09, 0.06, 0.03), bevel=0.015)
    sph(vis, "hump", shirtD, (0, 1.34, -0.22), (0.38, 0.32, 0.24))
    _z_head(vis, zid, skin, (hair, ew, black, _MATS["tongue_red"]))
    if prop: _z_prop(vis, prop)
    return root

ZOMBIES = {
    "normal": "", "cone": "cone", "bucket": "bucket",
    "runner": "paper", "dancer": "tutu", "tank": "helmet",
}

def build_zombies(outdir):
    for zid, prop in ZOMBIES.items():
        root = build_zombie(zid, prop)
        export(os.path.join(outdir, "Zombies", zid + ".fbx"))

# ================================================================
#  环境装饰件（SceneFactory 引用，替换原 Unity 图元拼装）
# ================================================================
def p_tree(root):
    trunk, leaf = _MATS["trunk"], _MATS["leaf"]
    cone(root, "trunk", trunk, (0, 1.3, 0), 0.42, 0.28, 2.6, bevel=0.06, verts=14)
    cone(root, "branch1", trunk, (0.5, 2.4, 0.2), 0.14, 0.06, 1.1, rot=(0, 0, -35), bevel=0.03, verts=10)
    cone(root, "branch2", trunk, (-0.45, 2.6, -0.2), 0.12, 0.05, 0.9, rot=(20, 0, 35), bevel=0.03, verts=10)
    sph(root, "leaf1", leaf, (0, 3.6, 0), (3.2, 2.6, 3.2))
    sph(root, "leaf2", leaf, (1.1, 4.4, 0.5), (2.2, 1.8, 2.2))
    sph(root, "leaf3", leaf, (-1.2, 4.3, -0.4), (2.0, 1.6, 2.0))
    sph(root, "leaf4", leaf, (0.2, 5.1, 0), (1.5, 1.2, 1.5))

def p_bush(root):
    leaf = _MATS["leaf"]
    sph(root, "b1", leaf, (0, 0.5, 0), (1.1, 0.85, 0.9))
    sph(root, "b2", leaf, (0.35, 0.8, -0.1), (0.7, 0.6, 0.6))
    sph(root, "b3", leaf, (-0.4, 0.7, 0.15), (0.6, 0.5, 0.55))

def p_flower(root, petal_mat):
    leaf = _MATS["leaf"]
    cyl(root, "stem", leaf, (0, 0.16, 0), 0.025, 0.32, bevel=0.008, verts=10)
    box(root, "leafL", leaf, (-0.06, 0.12, 0), (0.1, 0.03, 0.05), rot=(0, 0, 25), bevel=0.01)
    box(root, "leafR", leaf, (0.06, 0.18, 0), (0.1, 0.03, 0.05), rot=(0, 0, -25), bevel=0.01)
    for i in range(6):
        a = i * math.pi / 3
        sph(root, "petal%d" % i, petal_mat, (math.cos(a) * 0.075, 0.36, math.sin(a) * 0.075), (0.085, 0.05, 0.085))
    sph(root, "core", _MATS["gun_yellow"], (0, 0.38, 0), (0.07, 0.06, 0.07))

def p_mushroom(root):
    cream, red = _MATS["cream"], _MATS["mush_red"]
    cyl(root, "stem", cream, (0, 0.16, 0), 0.06, 0.32, bevel=0.02, verts=12)
    sph(root, "cap", red, (0, 0.36, 0), (0.36, 0.22, 0.36))
    sph(root, "dot1", cream, (0.12, 0.44, 0.1), (0.05, 0.03, 0.05))
    sph(root, "dot2", cream, (-0.1, 0.46, -0.08), (0.04, 0.025, 0.04))
    sph(root, "dot3", cream, (0.0, 0.48, -0.14), (0.035, 0.02, 0.035))

def p_cloud(root):
    c = _MATS["cloud"]
    sph(root, "p0", c, (-1.6, 0, 0), (2.6, 1.4, 1.8))
    sph(root, "p1", c, (0, 0.35, 0), (3.0, 1.6, 2.0))
    sph(root, "p2", c, (1.7, 0, 0), (2.4, 1.3, 1.7))
    sph(root, "p3", c, (0.3, -0.25, 0.3), (2.2, 1.1, 1.5))

def p_lamp(root):
    pole, glow, dark = _MATS["pole"], _MATS["lamp_glow"], _MATS["dark"]
    cyl(root, "pole", pole, (0, 2.5, 0), 0.07, 5.0, bevel=0.015, verts=12)
    cyl(root, "base", pole, (0, 0.15, 0), 0.14, 0.3, bevel=0.03, verts=12)
    box(root, "arm", pole, (-0.1, 4.9, 0.75), (0.1, 0.1, 1.7), bevel=0.03)
    box(root, "head", glow, (-0.1, 4.75, 1.55), (0.35, 0.3, 0.5), bevel=0.08)
    box(root, "cap", dark, (-0.1, 4.95, 1.55), (0.4, 0.1, 0.55), bevel=0.03)

def p_hydrant(root):
    red, gold = _MATS["hyd_red"], _MATS["gold"]
    cyl(root, "body", red, (0, 0.45, 0), 0.28, 0.9, bevel=0.05, verts=16)
    sph(root, "top", red, (0, 0.95, 0), (0.24, 0.18, 0.24))
    cyl(root, "cap", gold, (0, 0.55, 0), 0.32, 0.12, bevel=0.02, verts=16)
    cyl(root, "nozL", red, (0.3, 0.6, 0), 0.1, 0.15, rot=(0, 0, 90), bevel=0.02, verts=12)
    cyl(root, "nozR", red, (-0.3, 0.6, 0), 0.1, 0.15, rot=(0, 0, 90), bevel=0.02, verts=12)
    cyl(root, "knob", gold, (0, 1.12, 0), 0.08, 0.1, bevel=0.02, verts=10)

def p_mailbox(root):
    wood, red, gold = _MATS["trunk"], _MATS["hyd_red"], _MATS["gold"]
    box(root, "post", wood, (0, 0.6, 0), (0.12, 1.2, 0.12), bevel=0.03)
    sph(root, "box", red, (0, 1.35, 0.05), (0.5, 0.36, 0.7))
    box(root, "door", red, (0, 1.33, 0.42), (0.42, 0.3, 0.06), bevel=0.03)
    box(root, "flag", gold, (0.28, 1.5, 0.05), (0.05, 0.25, 0.08), rot=(0, 0, -15), bevel=0.015)
    sph(root, "knob", gold, (0, 1.35, 0.46), (0.05, 0.05, 0.04))

def p_pot(root):
    pot, soil, bloom = _MATS["pot"], _MATS["trunk"], _MATS["flower_red"]
    cone(root, "pot", pot, (0, 0.2, 0), 0.32, 0.24, 0.4, bevel=0.03, verts=16)
    torus(root, "rim", pot, (0, 0.4, 0), 0.3, 0.045)
    cyl(root, "soil", soil, (0, 0.4, 0), 0.28, 0.05, verts=16)
    cyl(root, "stem", _MATS["leaf"], (0, 0.55, 0), 0.03, 0.3, bevel=0.01, verts=10)
    sph(root, "bloom", bloom, (0, 0.75, 0), (0.3, 0.28, 0.3))
    for i in range(5):
        a = i * math.pi * 2 / 5
        sph(root, "pt%d" % i, bloom, (math.cos(a) * 0.16, 0.72, math.sin(a) * 0.16), (0.12, 0.08, 0.12))

def p_apple(root):
    apple, leaf, trunk = _MATS["apple"], _MATS["leaf"], _MATS["trunk"]
    sph(root, "apple", apple, (0, 0, 0), (0.18, 0.17, 0.18))
    cyl(root, "stem", trunk, (0, 0.12, 0), 0.015, 0.1, rot=(0, 0, 10), verts=8)
    box(root, "leaf", leaf, (0.05, 0.16, 0), (0.08, 0.02, 0.04), rot=(0, 0, 30), bevel=0.008)

PROPS = {
    "tree": p_tree, "bush": p_bush, "mushroom": p_mushroom, "cloud": p_cloud,
    "lamp": p_lamp, "hydrant": p_hydrant, "mailbox": p_mailbox,
    "pot": p_pot, "apple": p_apple,
}

def build_props(outdir):
    for name, fn in PROPS.items():
        reset()
        root = empty(name, None, (0, 0, 0))
        fn(root)
        export(os.path.join(outdir, "Props", name + ".fbx"))
    for color in ("flower_red", "flower_yellow"):
        reset()
        root = empty(color, None, (0, 0, 0))
        p_flower(root, _MATS[color])
        export(os.path.join(outdir, "Props", color + ".fbx"))

# ================================================================
def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    outdir = argv[0]
    group = argv[1] if len(argv) > 1 else "all"
    if group in ("weapons", "all"): build_weapons(outdir)
    if group in ("zombies", "all"): build_zombies(outdir)
    if group in ("props", "all"): build_props(outdir)
    print("BD-DONE " + group)

if "--" in sys.argv:
    main()
