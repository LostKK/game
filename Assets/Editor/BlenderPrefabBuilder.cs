using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BalconyDefense.EditorTools
{
    /// <summary>
    /// Blender FBX → 游戏预制体构建器：
    /// 1) 层级归一化——消掉 FBX 导入的 270° 旋转与 100 倍缩放，得到 Unity 原生米制层级
    ///    （坐标映射：Unity(x,y,z) = (-bx, bz, -by)；网格数据自带导入器 X 镜像，网格节点补 -90°X）
    /// 2) 材质重映射到 Assets/Materials/M_*.mat（受击变色 PropertyBlock 依赖统一材质）
    /// 3) 僵尸挂碰撞体/HeadHit/Zombie/图层，覆盖写入 Resources/Prefabs
    /// </summary>
    public static class BlenderPrefabBuilder
    {
        const string ModelRoot = "Assets/Models";

        static readonly Dictionary<string, Color> Emissions = new Dictionary<string, Color>
        {
            { "glow_cyan", new Color(0.2f, 0.7f, 1f) },
            { "glow_red", new Color(1f, 0.25f, 0.05f) },
            { "glow_orange", new Color(1f, 0.45f, 0.1f) },
            { "glow_green", new Color(0.3f, 0.9f, 0.2f) },
            { "glow_amber", new Color(0.9f, 0.7f, 0.15f) },
            { "glow_pink", new Color(0.9f, 0.25f, 0.7f) },
            { "led", new Color(0.9f, 0.85f, 0.6f) },
            { "star", new Color(0.8f, 0.6f, 0.1f) },
            { "lamp_glow", new Color(1f, 0.9f, 0.5f) },
        };

        static Vector3 FixPos(Vector3 p) { return new Vector3(-p.x, p.z, -p.y) * 100f; }

        static Material Remap(Material imported)
        {
            if (imported == null) return PrefabFactory.Mat("dark", new Color(0.15f, 0.13f, 0.12f));
            string n = imported.name;
            int di = n.IndexOf('.'); if (di > 0) n = n.Substring(0, di);
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_" + n + ".mat");
            if (m != null) return m;
            Color c = imported.HasProperty("_Color") ? imported.color : new Color(0.6f, 0.6f, 0.6f);
            Color em;
            return PrefabFactory.Mat(n, c, 0.08f, Emissions.TryGetValue(n, out em) ? em : default(Color));
        }

        /// <summary>递归归一化：src 的子树 → dstParent 下的 Unity 原生层级。</summary>
        static void NormalizeChildren(Transform src, Transform dstParent)
        {
            foreach (Transform c in src)
            {
                var go = new GameObject(c.name);
                go.transform.SetParent(dstParent, false);
                go.transform.localPosition = FixPos(c.localPosition);
                var mf = c.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    // 网格数据经导入器 X 镜像且为 Blender Z-up：补 -90°X 立起；
                    // 顶点数据为 FBX 厘米单位（1/100 米），节点补 100 倍缩放
                    go.transform.localRotation = Quaternion.Euler(270f, 0f, 0f);
                    go.transform.localScale = Vector3.one * 100f;
                    var dstMf = go.AddComponent<MeshFilter>();
                    dstMf.sharedMesh = mf.sharedMesh;
                    var dstMr = go.AddComponent<MeshRenderer>();
                    var srcMr = c.GetComponent<MeshRenderer>();
                    var mats = srcMr != null ? srcMr.sharedMaterials : new Material[0];
                    var remapped = new Material[mats.Length];
                    for (int i = 0; i < mats.Length; i++) remapped[i] = Remap(mats[i]);
                    dstMr.sharedMaterials = remapped;
                }
                NormalizeChildren(c, go.transform);
            }
        }

        /// <summary>加载 FBX 并构建归一化层级到指定根物体下（跳过文件根与模型包装层）。</summary>
        internal static bool BuildNormalized(string fbxPath, GameObject prefabRoot)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return false;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            try
            {
                // Unity 会把 FBX 中唯一的顶层空物体与文件根合并：
                // 文件根(270°旋转/100 缩放)的直接子节点即模型内容层
                NormalizeChildren(inst.transform, prefabRoot.transform);
                return prefabRoot.transform.childCount > 0;
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        public static void BuildAll(string weaponOut, string zombieOut, string propOut, int zombieLayer)
        {
            int w = 0, z = 0, p = 0;
            foreach (var d in WeaponDef.Catalog())
                if (BuildWeapon(d.id, weaponOut)) w++;
            foreach (var d in ZombieDef.Catalog())
                if (BuildZombie(d.id, zombieOut, zombieLayer)) z++;
            string[] props = { "tree", "bush", "mushroom", "cloud", "lamp", "hydrant", "mailbox", "pot", "apple", "flower_red", "flower_yellow" };
            foreach (var name in props)
                if (BuildProp(name, propOut)) p++;
            AssetDatabase.SaveAssets();
            Debug.Log("=== Blender 预制体构建完成：武器 " + w + " / 僵尸 " + z + " / 装饰 " + p + " ===");
        }

        static bool BuildWeapon(string id, string outDir)
        {
            var root = new GameObject(id);
            try
            {
                if (!BuildNormalized(ModelRoot + "/Weapons/" + id + ".fbx", root)) { Object.DestroyImmediate(root); return false; }
                if (root.transform.Find("Muzzle") == null)
                    Debug.LogWarning("[Blender] 武器 " + id + " 缺少 Muzzle 挂点！");
                PrefabUtility.SaveAsPrefabAsset(root, outDir + "/" + id + ".prefab");
                return true;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static bool BuildZombie(string id, string outDir, int zombieLayer)
        {
            var root = new GameObject(id);
            try
            {
                if (!BuildNormalized(ModelRoot + "/Zombies/" + id + ".fbx", root)) { Object.DestroyImmediate(root); return false; }
                var vis = root.transform.Find("Visual");
                var head = vis != null ? vis.Find("Head") : null;
                if (vis == null || head == null)
                {
                    Debug.LogError("[Blender] 僵尸 " + id + " 缺少 Visual/Head 枢轴，回退图元版");
                    Object.DestroyImmediate(root);
                    return false;
                }
                var headCol = head.gameObject.AddComponent<SphereCollider>();
                headCol.radius = 0.3f;
                head.gameObject.AddComponent<HeadHit>();
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 0.85f, 0);
                cap.height = 1.45f;
                cap.radius = 0.26f;
                root.AddComponent<Zombie>();
                SetLayerRecursively(root, zombieLayer);
                PrefabUtility.SaveAsPrefabAsset(root, outDir + "/" + id + ".prefab");
                return true;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static bool BuildProp(string name, string outDir)
        {
            var root = new GameObject(name);
            try
            {
                if (!BuildNormalized(ModelRoot + "/Props/" + name + ".fbx", root)) { Object.DestroyImmediate(root); return false; }
                PrefabUtility.SaveAsPrefabAsset(root, outDir + "/" + name + ".prefab");
                return true;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursively(c.gameObject, layer);
        }
    }
}
