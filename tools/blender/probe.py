# 探针：验证 Blender→Unity 轴向、缩放、层级
# 规则假设：Unity (x,y,z) = Blender (x, -z, y)，即 Unity 前(+Z)=Blender -Y，Unity 上(+Y)=Blender +Z
import bpy, sys

argv = sys.argv[sys.argv.index("--") + 1:]
out = argv[0]

bpy.ops.wm.read_factory_settings(use_empty=True)

def box(name, loc, scale, parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if parent: o.parent = parent
    return o

root = bpy.data.objects.new("Root", None)
bpy.context.collection.objects.link(root)

piv = bpy.data.objects.new("Pivot", None)
bpy.context.collection.objects.link(piv)
piv.parent = root
piv.location = (-0.4, 0, 1.32)          # 期望 Unity localPos (-0.4, 1.32, 0)

# 长条箭头：沿 Blender -Y（期望 Unity +Z 方向，中心 z=+1）
arrow = box("Arrow", (0, -1.0, 0.2), (0.05, 0.5, 0.05), root)

# 材质名传递测试
mat = bpy.data.materials.new("gun_teal")
mat.use_nodes = True
mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.2, 0.65, 0.7, 1)
arrow.data.materials.append(mat)

bpy.ops.mesh.primitive_uv_sphere_add(radius=0.2, location=(0, 0, 1.0))
top = bpy.context.active_object
top.name = "Top"                          # 期望 Unity 中位于 y=1 高处
top.parent = root

# Pivot 的子物体：Blender 本地 (0, 0.26, 0)（期望 Unity 本地 (0, 0, -0.26)）
child = box("ChildBox", (0, 0, 0), (0.1, 0.1, 0.1), piv)
child.location = (0, 0.26, 0)

bpy.ops.export_scene.fbx(filepath=out, use_mesh_modifiers=True, bake_space_transform=True)
print("PROBE EXPORTED: " + out)
