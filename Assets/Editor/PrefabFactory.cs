using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BalconyDefense.EditorTools
{
    /// <summary>
    /// 标准化建模流水线 v2：模型定义 → 基础体拼装（卡通比例/高饱和配色/立体细节）→
    /// 挂点/碰撞层配置 → 预制体落盘（Resources/Prefabs）。
    /// </summary>
    public static class PrefabFactory
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Material Mat(string name, Color c, float smooth = 0.08f, Color emission = default)
        {
            if (mats.TryGetValue(name, out var m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_" + name + ".mat");
            if (m == null)
            {
                m = new Material(Shader.Find("Standard")) { color = c };
                m.SetFloat("_Glossiness", smooth);
                if (emission != default)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission);
                }
                AssetDatabase.CreateAsset(m, "Assets/Materials/M_" + name + ".mat");
            }
            mats[name] = m;
            return m;
        }

        /// <summary>透明材质（玻璃护栏等：可见但不挡视线）。</summary>
        public static Material TransparentMat(string name, Color c, float smooth = 0.7f)
        {
            if (mats.TryGetValue(name, out var m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_" + name + ".mat");
            if (m == null)
            {
                m = new Material(Shader.Find("Standard")) { color = c };
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue = 3000;
                m.SetFloat("_Glossiness", smooth);
                AssetDatabase.CreateAsset(m, "Assets/Materials/M_" + name + ".mat");
            }
            mats[name] = m;
            return m;
        }

        public static GameObject Part(Transform parent, PrimitiveType type, string name, Material mat,
            Vector3 pos, Vector3 scale, Vector3 euler = default, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Pivot(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go;
        }

        static void SavePrefab(GameObject go, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        static void Sights(Transform t, Material m, float y, float zBack, float zFront)
        {
            Part(t, PrimitiveType.Cube, "rsight", m, V(0, y, zBack), V(0.03f, 0.04f, 0.025f));
            Part(t, PrimitiveType.Cube, "fsight", m, V(0, y, zFront), V(0.018f, 0.045f, 0.018f));
        }

        static void Guard(Transform t, Material m, float y, float z)
        {
            Part(t, PrimitiveType.Cube, "tgB", m, V(0, y, z), V(0.022f, 0.018f, 0.09f));
            Part(t, PrimitiveType.Cube, "tgF", m, V(0, y + 0.035f, z + 0.035f), V(0.022f, 0.07f, 0.018f));
            Part(t, PrimitiveType.Cube, "trig", m, V(0, y + 0.025f, z - 0.01f), V(0.015f, 0.05f, 0.015f), V(10f, 0, 0));
        }

        // ================================================================
        //  武器视模型 v2（加厚机身 + 导轨/瞄具/护圈/散热细节）
        // ================================================================
        public static void BuildAllWeapons(string folder)
        {
            Material dark = Mat("dark", new Color(0.15f, 0.13f, 0.12f));
            Material brown = Mat("gun_brown", new Color(0.55f, 0.35f, 0.2f));
            Material yellow = Mat("gun_yellow", new Color(1f, 0.82f, 0.2f));
            Material green = Mat("gun_green", new Color(0.32f, 0.72f, 0.28f));
            Material cream = Mat("cream", new Color(0.98f, 0.94f, 0.85f));

            foreach (var d in WeaponDef.Catalog())
            {
                var root = new GameObject(d.id);
                var t = root.transform;
                Material body, accent;
                Vector3 muzzle;
                switch (d.id)
                {
                    case "pistol":
                        body = Mat("gun_teal", new Color(0.2f, 0.65f, 0.7f));
                        accent = yellow;
                        Part(t, PrimitiveType.Cube, "frame", body, V(0, 0.02f, 0.1f), V(0.09f, 0.12f, 0.3f));
                        Part(t, PrimitiveType.Cube, "slide", accent, V(0, 0.1f, 0.11f), V(0.095f, 0.055f, 0.3f));
                        Part(t, PrimitiveType.Cube, "grip", body, V(0, -0.09f, -0.01f), V(0.075f, 0.16f, 0.1f), V(14f, 0, 0));
                        Part(t, PrimitiveType.Cube, "gripCap", accent, V(0, -0.165f, -0.035f), V(0.08f, 0.03f, 0.11f), V(14f, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "barrel", dark, V(0, 0.1f, 0.28f), V(0.045f, 0.05f, 0.045f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "boltL", dark, V(0.05f, 0.05f, 0.05f), V(0.02f, 0.012f, 0.02f), V(0, 0, 90));
                        Part(t, PrimitiveType.Cylinder, "boltR", dark, V(-0.05f, 0.05f, 0.05f), V(0.02f, 0.012f, 0.02f), V(0, 0, 90));
                        Sights(t, dark, 0.145f, 0.0f, 0.24f);
                        Guard(t, dark, -0.035f, 0.06f);
                        muzzle = V(0, 0.1f, 0.35f);
                        break;
                    case "phone":
                        body = Mat("gun_pink", new Color(0.95f, 0.45f, 0.65f));
                        accent = Mat("gun_ice", new Color(0.5f, 0.85f, 1f), 0.3f, new Color(0.3f, 0.6f, 0.9f));
                        Part(t, PrimitiveType.Cube, "case", dark, V(0, 0.03f, 0.045f), V(0.1f, 0.18f, 0.032f), V(-15f, 0, 0));
                        Part(t, PrimitiveType.Cube, "body", body, V(0, 0.032f, 0.062f), V(0.09f, 0.17f, 0.03f), V(-15f, 0, 0));
                        Part(t, PrimitiveType.Cube, "screen", accent, V(0, 0.034f, 0.078f), V(0.075f, 0.14f, 0.01f), V(-15f, 0, 0));
                        Part(t, PrimitiveType.Cube, "camMod", body, V(0.022f, 0.1f, 0.042f), V(0.045f, 0.045f, 0.018f), V(-15f, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "lens1", dark, V(0.012f, 0.108f, 0.046f), V(0.014f, 0.008f, 0.014f), V(75, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "lens2", dark, V(0.034f, 0.092f, 0.042f), V(0.014f, 0.008f, 0.014f), V(75, 0, 0));
                        Part(t, PrimitiveType.Cube, "flash", Mat("led", new Color(1f, 0.98f, 0.85f), 0.3f, new Color(0.9f, 0.85f, 0.6f)), V(-0.02f, 0.1f, 0.046f), V(0.015f, 0.015f, 0.012f), V(-15f, 0, 0));
                        Part(t, PrimitiveType.Cube, "btnSide", accent, V(0.052f, 0.05f, 0.05f), V(0.008f, 0.04f, 0.015f), V(-15f, 0, 0));
                        Part(t, PrimitiveType.Cube, "home", dark, V(0, -0.05f, 0.08f), V(0.02f, 0.02f, 0.008f), V(-15f, 0, 0));
                        muzzle = V(0, 0.1f, 0.12f);
                        break;
                    case "smg":
                        body = green; accent = yellow;
                        Part(t, PrimitiveType.Cube, "receiver", body, V(0, 0.02f, 0.08f), V(0.09f, 0.13f, 0.36f));
                        Part(t, PrimitiveType.Cube, "rail", dark, V(0, 0.095f, 0.08f), V(0.04f, 0.02f, 0.3f));
                        Part(t, PrimitiveType.Cylinder, "shroud", dark, V(0, 0.03f, 0.3f), V(0.05f, 0.07f, 0.05f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "barrel", dark, V(0, 0.03f, 0.38f), V(0.03f, 0.04f, 0.03f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cube, "mag", accent, V(0, -0.1f, 0.06f), V(0.055f, 0.15f, 0.08f), V(6f, 0, 0));
                        for (int i = 0; i < 4; i++)
                            Part(t, PrimitiveType.Sphere, "pea" + i, accent, V(0, 0.045f, 0.1f + i * 0.045f), V(0.04f, 0.04f, 0.04f));
                        Part(t, PrimitiveType.Cube, "foregrip", brown, V(0, -0.06f, 0.22f), V(0.045f, 0.1f, 0.05f), V(8f, 0, 0));
                        Part(t, PrimitiveType.Cube, "stock", brown, V(0, 0.01f, -0.12f), V(0.05f, 0.09f, 0.1f));
                        Sights(t, dark, 0.12f, -0.05f, 0.26f);
                        Guard(t, dark, -0.045f, 0.08f);
                        muzzle = V(0, 0.03f, 0.44f);
                        break;
                    case "rifle":
                        body = Mat("gun_orange", new Color(0.95f, 0.5f, 0.15f));
                        accent = green;
                        Part(t, PrimitiveType.Cube, "body", body, V(0, 0.02f, 0.12f), V(0.08f, 0.12f, 0.52f));
                        Part(t, PrimitiveType.Cube, "stripeL", Mat("gun_orange_d", new Color(0.85f, 0.4f, 0.1f)), V(0.045f, 0.02f, 0.12f), V(0.015f, 0.08f, 0.44f));
                        Part(t, PrimitiveType.Cube, "stripeR", Mat("gun_orange_d", new Color(0.85f, 0.4f, 0.1f)), V(-0.045f, 0.02f, 0.12f), V(0.015f, 0.08f, 0.44f));
                        Part(t, PrimitiveType.Cube, "rail", dark, V(0, 0.09f, 0.12f), V(0.035f, 0.02f, 0.4f));
                        Part(t, PrimitiveType.Cylinder, "barrel", dark, V(0, 0.03f, 0.46f), V(0.03f, 0.1f, 0.03f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "brake", dark, V(0, 0.03f, 0.55f), V(0.045f, 0.025f, 0.045f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cube, "stock", accent, V(0, 0.01f, -0.16f), V(0.07f, 0.12f, 0.16f));
                        Part(t, PrimitiveType.Cube, "leaf1", accent, V(0.035f, 0.09f, -0.22f), V(0.02f, 0.08f, 0.1f), V(0, 0, 25));
                        Part(t, PrimitiveType.Cube, "leaf2", accent, V(-0.035f, 0.09f, -0.22f), V(0.02f, 0.08f, 0.1f), V(0, 0, -25));
                        Part(t, PrimitiveType.Cube, "mag", body, V(0, -0.09f, 0.06f), V(0.05f, 0.14f, 0.07f), V(12f, 0, 0));
                        Sights(t, dark, 0.115f, -0.05f, 0.34f);
                        Guard(t, dark, -0.04f, 0.12f);
                        muzzle = V(0, 0.03f, 0.6f);
                        break;
                    case "shotgun":
                        body = Mat("gun_red", new Color(0.85f, 0.25f, 0.2f));
                        accent = cream;
                        var cap = Part(t, PrimitiveType.Sphere, "cap", body, V(0, 0.03f, 0.02f), V(0.14f, 0.11f, 0.22f));
                        for (int i = 0; i < 6; i++)
                            Part(cap.transform, PrimitiveType.Sphere, "dot" + i, accent,
                                V(Mathf.Sin(i * 2.1f) * 0.55f, 0.75f, Mathf.Cos(i * 2.1f) * 0.55f), V(0.26f, 0.26f, 0.26f));
                        Part(t, PrimitiveType.Cylinder, "tube1", dark, V(0.026f, 0.02f, 0.3f), V(0.038f, 0.15f, 0.038f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "tube2", dark, V(-0.026f, 0.02f, 0.3f), V(0.038f, 0.15f, 0.038f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cube, "heatshield", Mat("gun_gray", new Color(0.55f, 0.58f, 0.6f)), V(0, 0.065f, 0.3f), V(0.09f, 0.02f, 0.24f));
                        Part(t, PrimitiveType.Cube, "pump", brown, V(0, -0.04f, 0.22f), V(0.07f, 0.06f, 0.15f));
                        Part(t, PrimitiveType.Cube, "stock", brown, V(0, 0f, -0.14f), V(0.07f, 0.11f, 0.14f));
                        Part(t, PrimitiveType.Sphere, "bead", accent, V(0, 0.08f, 0.42f), V(0.02f, 0.02f, 0.02f));
                        Guard(t, dark, -0.05f, 0.05f);
                        muzzle = V(0, 0.02f, 0.48f);
                        break;
                    case "lmg":
                        body = brown; accent = yellow;
                        Part(t, PrimitiveType.Cube, "body", body, V(0, 0.02f, 0.1f), V(0.11f, 0.15f, 0.44f));
                        Part(t, PrimitiveType.Cube, "rail", dark, V(0, 0.105f, 0.1f), V(0.04f, 0.02f, 0.34f));
                        Part(t, PrimitiveType.Cylinder, "drum", accent, V(0, -0.06f, 0.05f), V(0.13f, 0.04f, 0.13f));
                        Part(t, PrimitiveType.Cylinder, "barrel", dark, V(0, 0.04f, 0.4f), V(0.04f, 0.11f, 0.04f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cube, "handle", dark, V(0, 0.12f, 0.28f), V(0.03f, 0.05f, 0.12f));
                        for (int i = 0; i < 8; i++)
                            Part(t, PrimitiveType.Cube, "petal" + i, accent,
                                V(Mathf.Cos(i * Mathf.PI / 4) * 0.06f, 0.04f + Mathf.Sin(i * Mathf.PI / 4) * 0.06f, 0.5f),
                                V(0.04f, 0.04f, 0.018f), V(0, 0, i * 45f));
                        Part(t, PrimitiveType.Cube, "bipodL", dark, V(0.04f, -0.08f, 0.35f), V(0.015f, 0.14f, 0.015f), V(0, 0, 18));
                        Part(t, PrimitiveType.Cube, "bipodR", dark, V(-0.04f, -0.08f, 0.35f), V(0.015f, 0.14f, 0.015f), V(0, 0, -18));
                        Sights(t, dark, 0.13f, -0.06f, 0.3f);
                        Guard(t, dark, -0.05f, 0.1f);
                        muzzle = V(0, 0.04f, 0.54f);
                        break;
                    case "sniper":
                        body = Mat("gun_corn", new Color(0.55f, 0.75f, 0.3f));
                        accent = Mat("gun_corn_y", new Color(0.98f, 0.85f, 0.3f));
                        Part(t, PrimitiveType.Cube, "body", body, V(0, 0.02f, 0.1f), V(0.07f, 0.12f, 0.58f));
                        Part(t, PrimitiveType.Cylinder, "barrel", accent, V(0, 0.03f, 0.52f), V(0.028f, 0.2f, 0.028f), V(90, 0, 0));
                        for (int i = 0; i < 5; i++)
                            Part(t, PrimitiveType.Cylinder, "ring" + i, body, V(0, 0.03f, 0.38f + i * 0.06f), V(0.042f, 0.012f, 0.042f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "scope", dark, V(0, 0.11f, 0.05f), V(0.04f, 0.1f, 0.04f), V(90, 0, 0));
                        Part(t, PrimitiveType.Sphere, "lens", Mat("glow_cyan", new Color(0.4f, 0.9f, 1f), 0.4f, new Color(0.2f, 0.7f, 1f)), V(0, 0.11f, 0.15f), V(0.05f, 0.05f, 0.02f));
                        Part(t, PrimitiveType.Cube, "scopeMount", dark, V(0, 0.075f, 0.05f), V(0.025f, 0.04f, 0.06f));
                        Part(t, PrimitiveType.Cylinder, "bolt", dark, V(0.05f, 0.04f, -0.05f), V(0.015f, 0.04f, 0.015f), V(0, 0, 70));
                        Part(t, PrimitiveType.Cube, "stock", brown, V(0, 0, -0.22f), V(0.06f, 0.12f, 0.16f));
                        Part(t, PrimitiveType.Cube, "cheek", brown, V(0, 0.08f, -0.22f), V(0.05f, 0.04f, 0.12f));
                        Part(t, PrimitiveType.Cube, "bipodL", dark, V(0.035f, -0.06f, 0.42f), V(0.012f, 0.11f, 0.012f), V(0, 0, 20));
                        Part(t, PrimitiveType.Cube, "bipodR", dark, V(-0.035f, -0.06f, 0.42f), V(0.012f, 0.11f, 0.012f), V(0, 0, -20));
                        Guard(t, dark, -0.04f, 0.05f);
                        muzzle = V(0, 0.03f, 0.74f);
                        break;
                    case "minigun":
                        body = Mat("gun_nut", new Color(0.52f, 0.36f, 0.2f));
                        accent = Mat("gun_gray", new Color(0.55f, 0.58f, 0.6f));
                        Part(t, PrimitiveType.Cube, "receiver", body, V(0, 0.03f, 0.05f), V(0.13f, 0.16f, 0.32f));
                        Part(t, PrimitiveType.Cube, "topcover", accent, V(0, 0.12f, 0.05f), V(0.1f, 0.03f, 0.28f));
                        Part(t, PrimitiveType.Cube, "ammo", accent, V(0.1f, -0.03f, 0.05f), V(0.07f, 0.12f, 0.18f));
                        for (int i = 0; i < 5; i++)  // 弹链
                            Part(t, PrimitiveType.Cube, "belt" + i, yellow, V(0.07f - i * 0.014f, 0.05f + i * 0.01f, 0.13f), V(0.02f, 0.03f, 0.05f), V(0, 0, -i * 8f));
                        var barrels = Pivot(t, "Barrels", V(0, 0.04f, 0.26f));
                        for (int i = 0; i < 6; i++)
                            Part(barrels.transform, PrimitiveType.Cylinder, "b" + i, accent,
                                V(Mathf.Cos(i * Mathf.PI / 3) * 0.04f, Mathf.Sin(i * Mathf.PI / 3) * 0.04f, 0.14f),
                                V(0.025f, 0.14f, 0.025f), V(90, 0, 0));
                        Part(barrels.transform, PrimitiveType.Cylinder, "hub", dark, V(0, 0, 0.28f), V(0.035f, 0.02f, 0.035f), V(90, 0, 0));
                        Part(barrels.transform, PrimitiveType.Cylinder, "clamp", dark, V(0, 0, 0.06f), V(0.09f, 0.015f, 0.09f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cube, "carryhandle", dark, V(0, 0.16f, 0.05f), V(0.03f, 0.05f, 0.14f));
                        Part(t, PrimitiveType.Cube, "grip", body, V(0, -0.07f, -0.06f), V(0.055f, 0.12f, 0.07f), V(15, 0, 0));
                        muzzle = V(0, 0.04f, 0.58f);
                        break;
                    case "vulcan":
                        body = Mat("gun_vulcan", new Color(0.22f, 0.2f, 0.22f));
                        accent = Mat("gun_gold", new Color(0.95f, 0.72f, 0.2f));
                        Material glowR = Mat("glow_red", new Color(1f, 0.3f, 0.1f), 0.4f, new Color(1f, 0.25f, 0.05f));
                        Part(t, PrimitiveType.Cube, "receiver", body, V(0, 0.03f, 0.05f), V(0.16f, 0.19f, 0.36f));
                        Part(t, PrimitiveType.Cube, "topcover", accent, V(0, 0.14f, 0.05f), V(0.12f, 0.035f, 0.3f));
                        Part(t, PrimitiveType.Cube, "ventL", glowR, V(0.085f, 0.05f, 0.1f), V(0.015f, 0.08f, 0.16f));
                        Part(t, PrimitiveType.Cube, "ventR", glowR, V(-0.085f, 0.05f, 0.1f), V(0.015f, 0.08f, 0.16f));
                        Part(t, PrimitiveType.Cylinder, "drum", accent, V(0, -0.09f, 0.04f), V(0.16f, 0.05f, 0.16f));
                        Part(t, PrimitiveType.Cylinder, "drumCap", body, V(0, -0.14f, 0.04f), V(0.12f, 0.02f, 0.12f));
                        for (int i = 0; i < 7; i++)  // 爆裂弹链
                            Part(t, PrimitiveType.Cube, "belt" + i, glowR, V(0.09f - i * 0.016f, 0.06f + i * 0.012f, 0.15f), V(0.022f, 0.032f, 0.055f), V(0, 0, -i * 9f));
                        var vbarrels = Pivot(t, "Barrels", V(0, 0.04f, 0.28f));
                        for (int i = 0; i < 8; i++)
                            Part(vbarrels.transform, PrimitiveType.Cylinder, "b" + i, i % 2 == 0 ? accent : body,
                                V(Mathf.Cos(i * Mathf.PI / 4) * 0.055f, Mathf.Sin(i * Mathf.PI / 4) * 0.055f, 0.16f),
                                V(0.028f, 0.16f, 0.028f), V(90, 0, 0));
                        Part(vbarrels.transform, PrimitiveType.Cylinder, "hub", glowR, V(0, 0, 0.33f), V(0.04f, 0.02f, 0.04f), V(90, 0, 0));
                        Part(vbarrels.transform, PrimitiveType.Cylinder, "clamp", body, V(0, 0, 0.06f), V(0.11f, 0.015f, 0.11f), V(90, 0, 0));
                        Part(vbarrels.transform, PrimitiveType.Cylinder, "clamp2", body, V(0, 0, 0.2f), V(0.11f, 0.015f, 0.11f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cube, "carryhandle", accent, V(0, 0.18f, 0.05f), V(0.035f, 0.05f, 0.16f));
                        Part(t, PrimitiveType.Cube, "grip", body, V(0, -0.08f, -0.08f), V(0.06f, 0.13f, 0.075f), V(15, 0, 0));
                        Part(t, PrimitiveType.Cube, "stock", body, V(0, 0.02f, -0.16f), V(0.09f, 0.13f, 0.12f));
                        muzzle = V(0, 0.04f, 0.64f);
                        break;
                    case "flamer":
                        body = Mat("gun_red", new Color(0.9f, 0.2f, 0.12f));
                        accent = green;
                        var tank = Part(t, PrimitiveType.Capsule, "tank", body, V(0, -0.02f, 0.05f), V(0.12f, 0.15f, 0.12f), V(90, 0, 0));
                        Part(tank.transform, PrimitiveType.Sphere, "tip", accent, V(0, 0.58f, 0), V(0.5f, 0.42f, 0.5f));
                        Part(tank.transform, PrimitiveType.Cylinder, "band", accent, V(0, 0, 0), V(1.02f, 0.12f, 1.02f));
                        Part(t, PrimitiveType.Cylinder, "gauge", cream, V(0.07f, 0.06f, 0.02f), V(0.03f, 0.012f, 0.03f), V(0, 0, 90));
                        Part(t, PrimitiveType.Cylinder, "hose", dark, V(0.05f, 0.04f, 0.14f), V(0.018f, 0.1f, 0.018f), V(70, 0, -20));
                        Part(t, PrimitiveType.Cylinder, "nozzle", Mat("gun_orange", new Color(0.95f, 0.5f, 0.15f)), V(0, 0.04f, 0.34f), V(0.05f, 0.08f, 0.05f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "nozzleTip", dark, V(0, 0.04f, 0.42f), V(0.06f, 0.02f, 0.06f), V(90, 0, 0));
                        Part(t, PrimitiveType.Sphere, "pilot", Mat("glow_orange", new Color(1f, 0.6f, 0.15f), 0.2f, new Color(1f, 0.45f, 0.1f)), V(0, 0.04f, 0.46f), V(0.035f, 0.035f, 0.035f));
                        Part(t, PrimitiveType.Cube, "grip", brown, V(0, -0.07f, 0.22f), V(0.045f, 0.1f, 0.05f), V(12f, 0, 0));
                        muzzle = V(0, 0.04f, 0.5f);
                        break;
                    case "freezer":
                        body = Mat("gun_ice", new Color(0.55f, 0.85f, 1f));
                        accent = cream;
                        Part(t, PrimitiveType.Cube, "body", body, V(0, 0.02f, 0.1f), V(0.09f, 0.12f, 0.34f));
                        Part(t, PrimitiveType.Cylinder, "tank", accent, V(0, -0.07f, 0.06f), V(0.07f, 0.09f, 0.07f));
                        Part(t, PrimitiveType.Cylinder, "tankCap", body, V(0, -0.13f, 0.06f), V(0.05f, 0.02f, 0.05f));
                        Part(t, PrimitiveType.Cube, "crystal", Mat("glow_cyan", new Color(0.4f, 0.9f, 1f), 0.4f, new Color(0.2f, 0.7f, 1f)), V(0, 0.04f, 0.32f), V(0.055f, 0.055f, 0.13f), V(0, 45, 0));
                        Part(t, PrimitiveType.Cylinder, "frostring", accent, V(0, 0.04f, 0.4f), V(0.07f, 0.015f, 0.07f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cube, "fin1", body, V(0.05f, 0.07f, 0.18f), V(0.015f, 0.07f, 0.11f));
                        Part(t, PrimitiveType.Cube, "fin2", body, V(-0.05f, 0.07f, 0.18f), V(0.015f, 0.07f, 0.11f));
                        Part(t, PrimitiveType.Cube, "fin3", body, V(0, 0.1f, 0.12f), V(0.015f, 0.06f, 0.11f));
                        Sights(t, dark, 0.1f, -0.04f, 0.24f);
                        Guard(t, dark, -0.04f, 0.08f);
                        muzzle = V(0, 0.04f, 0.44f);
                        break;
                    case "grenade":
                        body = Mat("gun_cherry", new Color(0.85f, 0.18f, 0.22f));
                        accent = green;
                        Part(t, PrimitiveType.Cylinder, "tube", body, V(0, 0.03f, 0.15f), V(0.085f, 0.19f, 0.085f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "rim1", accent, V(0, 0.03f, 0.34f), V(0.095f, 0.015f, 0.095f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "rim2", accent, V(0, 0.03f, 0.02f), V(0.09f, 0.012f, 0.09f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cube, "frame", dark, V(0, -0.04f, 0.1f), V(0.05f, 0.06f, 0.3f));
                        Part(t, PrimitiveType.Cube, "stock", brown, V(0, 0, -0.1f), V(0.07f, 0.11f, 0.15f));
                        Part(t, PrimitiveType.Cube, "ladder", dark, V(0, 0.11f, 0.12f), V(0.03f, 0.06f, 0.08f), V(-15f, 0, 0));
                        var cherry = Part(t, PrimitiveType.Sphere, "cherry", body, V(0, 0.13f, -0.02f), V(0.065f, 0.065f, 0.065f));
                        Part(cherry.transform, PrimitiveType.Cylinder, "stem", accent, V(0, 1.1f, 0), V(0.15f, 0.5f, 0.15f), V(0, 0, 20));
                        Guard(t, dark, -0.06f, 0.12f);
                        muzzle = V(0, 0.03f, 0.44f);
                        break;
                    case "laser":
                        body = Mat("gun_purple", new Color(0.6f, 0.3f, 0.85f));
                        accent = Mat("glow_cyan", new Color(0.4f, 0.9f, 1f), 0.4f, new Color(0.2f, 0.7f, 1f));
                        Part(t, PrimitiveType.Cube, "body", body, V(0, 0.02f, 0.1f), V(0.08f, 0.11f, 0.36f));
                        Part(t, PrimitiveType.Cube, "stripL", accent, V(0.045f, 0.02f, 0.1f), V(0.012f, 0.06f, 0.28f));
                        Part(t, PrimitiveType.Cube, "stripR", accent, V(-0.045f, 0.02f, 0.1f), V(0.012f, 0.06f, 0.28f));
                        Part(t, PrimitiveType.Cube, "wing1", body, V(0.06f, 0.02f, 0.16f), V(0.07f, 0.02f, 0.15f), V(0, 15, 0));
                        Part(t, PrimitiveType.Cube, "wing2", body, V(-0.06f, 0.02f, 0.16f), V(0.07f, 0.02f, 0.15f), V(0, -15, 0));
                        Part(t, PrimitiveType.Cylinder, "emitter", accent, V(0, 0.03f, 0.32f), V(0.04f, 0.06f, 0.04f), V(90, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "emitterRing", body, V(0, 0.03f, 0.28f), V(0.055f, 0.015f, 0.055f), V(90, 0, 0));
                        var starM = Mat("star", new Color(1f, 0.85f, 0.25f), 0.3f, new Color(0.8f, 0.6f, 0.1f));
                        Part(t, PrimitiveType.Cube, "star1", starM, V(0, 0.1f, 0.34f), V(0.02f, 0.08f, 0.02f), V(0, 0, 45));
                        Part(t, PrimitiveType.Cube, "star2", starM, V(0, 0.1f, 0.34f), V(0.08f, 0.02f, 0.02f), V(0, 0, 45));
                        Part(t, PrimitiveType.Cube, "antenna", accent, V(0, 0.09f, -0.04f), V(0.012f, 0.08f, 0.012f), V(-15f, 0, 0));
                        Guard(t, dark, -0.04f, 0.08f);
                        muzzle = V(0, 0.03f, 0.4f);
                        break;
                    default:
                        body = Mat("gun_gray", new Color(0.5f, 0.5f, 0.55f));
                        Part(t, PrimitiveType.Cube, "body", body, V(0, 0.02f, 0.1f), V(0.09f, 0.12f, 0.3f));
                        muzzle = V(0, 0.03f, 0.3f);
                        break;
                }
                AddWeaponDetails(d.id, t);
                var mz = new GameObject("Muzzle");
                mz.transform.SetParent(t, false);
                mz.transform.localPosition = muzzle;
                SavePrefab(root, folder + "/" + d.id + ".prefab");
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>武器精修件：每把枪在主体建模后追加 2~4 个细节零件（扳机/散热孔/铭牌/背带等）。</summary>
        static void AddWeaponDetails(string id, Transform t)
        {
            Material dark = Mat("dark", new Color(0.15f, 0.13f, 0.12f));
            Material gold = Mat("gun_gold", new Color(0.95f, 0.72f, 0.2f));
            Material red = Mat("gun_red", new Color(0.85f, 0.25f, 0.2f));
            switch (id)
            {
                case "pistol":
                    Part(t, PrimitiveType.Cube, "trigger", dark, V(0, -0.02f, 0.06f), V(0.02f, 0.05f, 0.03f), V(15f, 0, 0));
                    Part(t, PrimitiveType.Cube, "hammer", dark, V(0, 0.13f, -0.03f), V(0.03f, 0.045f, 0.03f), V(-20f, 0, 0));
                    Part(t, PrimitiveType.Sphere, "brandL", gold, V(0.048f, 0.02f, 0.04f), V(0.02f, 0.02f, 0.012f));
                    Part(t, PrimitiveType.Sphere, "brandR", gold, V(-0.048f, 0.02f, 0.04f), V(0.02f, 0.02f, 0.012f));
                    break;
                case "phone":
                    Part(t, PrimitiveType.Cylinder, "lensRing", gold, V(0.012f, 0.108f, 0.05f), V(0.022f, 0.006f, 0.022f), V(75f, 0, 0));
                    Part(t, PrimitiveType.Cube, "speaker", dark, V(0, 0.125f, 0.078f), V(0.03f, 0.008f, 0.012f), V(-15f, 0, 0));
                    Part(t, PrimitiveType.Cylinder, "strap", dark, V(-0.05f, -0.1f, 0.05f), V(0.012f, 0.045f, 0.012f), V(0, 0, 18f));
                    break;
                case "smg":
                    for (int i = 0; i < 3; i++)
                        Part(t, PrimitiveType.Cube, "vent" + i, dark, V(0.048f, 0.04f, 0.02f + i * 0.06f), V(0.012f, 0.05f, 0.03f));
                    Part(t, PrimitiveType.Cube, "trigger", dark, V(0, -0.03f, 0.1f), V(0.02f, 0.05f, 0.03f), V(15f, 0, 0));
                    Part(t, PrimitiveType.Sphere, "sightGlow", Mat("glow_green", new Color(0.5f, 1f, 0.4f), 0.4f, new Color(0.3f, 0.9f, 0.2f)), V(0, 0.125f, 0.26f), V(0.018f, 0.018f, 0.018f));
                    break;
                case "rifle":
                    Part(t, PrimitiveType.Cube, "trigger", dark, V(0, -0.03f, 0.14f), V(0.02f, 0.05f, 0.03f), V(15f, 0, 0));
                    for (int i = 0; i < 3; i++)  // 枪托胡萝卜纹
                        Part(t, PrimitiveType.Cube, "groove" + i, dark, V(0, 0.02f, -0.13f - i * 0.045f), V(0.075f, 0.1f, 0.012f));
                    Part(t, PrimitiveType.Cylinder, "muzzleRing", gold, V(0, 0.03f, 0.58f), V(0.035f, 0.012f, 0.035f), V(90f, 0, 0));
                    break;
                case "shotgun":
                    for (int i = 0; i < 4; i++)  // 枪托侧备弹
                    {
                        Part(t, PrimitiveType.Cylinder, "shell" + i, red, V(0.045f, 0.03f, -0.1f - i * 0.035f), V(0.018f, 0.03f, 0.018f), V(90f, 0, 0));
                        Part(t, PrimitiveType.Cylinder, "shellCap" + i, gold, V(0.045f, 0.03f, -0.115f - i * 0.035f), V(0.019f, 0.008f, 0.019f), V(90f, 0, 0));
                    }
                    for (int i = 0; i < 3; i++)  // 泵动防滑纹
                        Part(t, PrimitiveType.Cube, "pumpG" + i, dark, V(0, -0.04f, 0.17f + i * 0.05f), V(0.075f, 0.065f, 0.012f));
                    break;
                case "lmg":
                    Part(t, PrimitiveType.Cube, "drumWin", Mat("glow_amber", new Color(1f, 0.8f, 0.3f), 0.3f, new Color(0.9f, 0.7f, 0.15f)), V(0, -0.06f, 0.115f), V(0.05f, 0.05f, 0.015f));
                    Part(t, PrimitiveType.Cube, "trigger", dark, V(0, -0.03f, 0.12f), V(0.02f, 0.05f, 0.03f), V(15f, 0, 0));
                    Part(t, PrimitiveType.Cylinder, "barrelRing", dark, V(0, 0.04f, 0.48f), V(0.045f, 0.012f, 0.045f), V(90f, 0, 0));
                    break;
                case "sniper":
                    Part(t, PrimitiveType.Cylinder, "scopeRing1", gold, V(0, 0.11f, -0.02f), V(0.045f, 0.01f, 0.045f), V(90f, 0, 0));
                    Part(t, PrimitiveType.Cylinder, "scopeRing2", gold, V(0, 0.11f, 0.12f), V(0.045f, 0.01f, 0.045f), V(90f, 0, 0));
                    Part(t, PrimitiveType.Sphere, "lensRear", Mat("glow_cyan", new Color(0.4f, 0.9f, 1f), 0.4f, new Color(0.2f, 0.7f, 1f)), V(0, 0.11f, -0.055f), V(0.035f, 0.035f, 0.015f));
                    Part(t, PrimitiveType.Cube, "trigger", dark, V(0, -0.03f, 0.08f), V(0.02f, 0.05f, 0.03f), V(15f, 0, 0));
                    break;
                case "minigun":
                    Part(t, PrimitiveType.Cylinder, "tipRing", gold, V(0, 0.04f, 0.52f), V(0.075f, 0.012f, 0.075f), V(90f, 0, 0));
                    for (int i = 0; i < 3; i++)
                        Part(t, PrimitiveType.Cube, "ventL" + i, dark, V(0.068f, 0.06f, 0.0f + i * 0.06f), V(0.012f, 0.06f, 0.03f));
                    Part(t, PrimitiveType.Cube, "trigger", dark, V(0, -0.02f, -0.02f), V(0.02f, 0.05f, 0.03f), V(15f, 0, 0));
                    break;
                case "flamer":
                    Part(t, PrimitiveType.Cube, "warn1", Mat("hazard_y", new Color(1f, 0.85f, 0.2f)), V(0, 0.045f, 0.12f), V(0.13f, 0.03f, 0.05f), V(0, 0, 25f));
                    Part(t, PrimitiveType.Cube, "warn2", dark, V(0, 0.045f, 0.19f), V(0.13f, 0.03f, 0.05f), V(0, 0, 25f));
                    Part(t, PrimitiveType.Cylinder, "valve", red, V(-0.075f, 0.02f, 0.05f), V(0.05f, 0.012f, 0.05f), V(0, 0, 90f));
                    Part(t, PrimitiveType.Cube, "needle", red, V(0.07f, 0.075f, 0.035f), V(0.008f, 0.03f, 0.008f), V(0, 0, -30f));
                    break;
                case "freezer":
                    Part(t, PrimitiveType.Cube, "snow1", Mat("cream", new Color(0.98f, 0.94f, 0.85f)), V(0.048f, 0.02f, 0.08f), V(0.012f, 0.07f, 0.07f));
                    Part(t, PrimitiveType.Cube, "snow2", Mat("cream", new Color(0.98f, 0.94f, 0.85f)), V(0.048f, 0.02f, 0.08f), V(0.012f, 0.07f, 0.07f), V(45f, 0, 0));
                    Part(t, PrimitiveType.Cylinder, "pipe", dark, V(-0.05f, -0.02f, 0.2f), V(0.015f, 0.12f, 0.015f), V(70f, 0, 25f));
                    Part(t, PrimitiveType.Cube, "trigger", dark, V(0, -0.03f, 0.1f), V(0.02f, 0.05f, 0.03f), V(15f, 0, 0));
                    break;
                case "grenade":
                    Part(t, PrimitiveType.Cube, "frontSight", dark, V(0, 0.09f, 0.32f), V(0.015f, 0.05f, 0.015f));
                    Part(t, PrimitiveType.Cube, "safety", gold, V(0.05f, 0.0f, 0.02f), V(0.015f, 0.06f, 0.03f), V(0, 0, 20f));
                    Part(t, PrimitiveType.Cylinder, "band", gold, V(0, 0.03f, 0.24f), V(0.088f, 0.012f, 0.088f), V(90f, 0, 0));
                    break;
                case "laser":
                    Part(t, PrimitiveType.Cylinder, "cell", Mat("glow_pink", new Color(1f, 0.4f, 0.9f), 0.4f, new Color(0.9f, 0.25f, 0.7f)), V(0, -0.05f, 0.02f), V(0.045f, 0.06f, 0.045f));
                    Part(t, PrimitiveType.Sphere, "btnPower", red, V(0.042f, 0.05f, 0.0f), V(0.02f, 0.02f, 0.012f));
                    Part(t, PrimitiveType.Cube, "trigger", dark, V(0, -0.03f, 0.1f), V(0.02f, 0.05f, 0.03f), V(15f, 0, 0));
                    break;
                case "vulcan":
                    Part(t, PrimitiveType.Cube, "trimL", gold, V(0.082f, 0.1f, 0.05f), V(0.012f, 0.02f, 0.28f));
                    Part(t, PrimitiveType.Cube, "trimR", gold, V(-0.082f, 0.1f, 0.05f), V(0.012f, 0.02f, 0.28f));
                    for (int i = 0; i < 3; i++)
                    {
                        Part(t, PrimitiveType.Sphere, "rivetL" + i, gold, V(0.082f, 0.0f, -0.04f + i * 0.09f), V(0.018f, 0.018f, 0.012f));
                        Part(t, PrimitiveType.Sphere, "rivetR" + i, gold, V(-0.082f, 0.0f, -0.04f + i * 0.09f), V(0.018f, 0.018f, 0.012f));
                    }
                    Part(t, PrimitiveType.Cube, "hazard", Mat("hazard_y", new Color(1f, 0.85f, 0.2f)), V(0, 0.165f, 0.15f), V(0.06f, 0.012f, 0.08f), V(0, 45f, 0));
                    break;
            }
        }

        // ================================================================
        //  僵尸 v2（立体躯干 + 下巴/鼻子/耳朵/头发 + 手/鞋 + 类型特色配件）
        // ================================================================
        public static void BuildAllZombies(string folder, int zombieLayer)
        {
            Material pants = Mat("pants", new Color(0.35f, 0.4f, 0.6f));
            Material eyeW = Mat("eye_white", Color.white);
            Material black = Mat("black", new Color(0.08f, 0.08f, 0.08f));
            Material hair = Mat("hair", new Color(0.25f, 0.18f, 0.12f));
            Material shoe = Mat("shoe", new Color(0.3f, 0.22f, 0.15f));
            Material collar = Mat("collar", new Color(0.92f, 0.9f, 0.85f));

            foreach (var d in ZombieDef.Catalog())
            {
                var root = new GameObject(d.id);
                var visual = Pivot(root.transform, "Visual", Vector3.zero);
                var t = visual.transform;

                Material skin = Mat("skin_" + d.id, d.skin);
                Material shirt = Mat("shirt_" + d.id, ShirtColor(d.id));

                // 躯干：胸 + 肚腩 + 衣领
                Part(t, PrimitiveType.Cube, "Body", shirt, V(0, 1.08f, 0), V(0.62f, 0.68f, 0.4f));
                Part(t, PrimitiveType.Sphere, "belly", shirt, V(0, 0.88f, 0.04f), V(0.58f, 0.52f, 0.46f));
                Part(t, PrimitiveType.Cube, "collarL", collar, V(-0.12f, 1.44f, 0.12f), V(0.16f, 0.08f, 0.2f), V(0, 0, 20));
                Part(t, PrimitiveType.Cube, "collarR", collar, V(0.12f, 1.44f, 0.12f), V(0.16f, 0.08f, 0.2f), V(0, 0, -20));
                Part(t, PrimitiveType.Sphere, "btn1", black, V(0, 1.12f, 0.21f), V(0.04f, 0.04f, 0.03f));
                Part(t, PrimitiveType.Sphere, "btn2", black, V(0, 0.98f, 0.22f), V(0.04f, 0.04f, 0.03f));
                if (d.id == "normal")  // 绅士领带（PvZ 致敬）
                {
                    Part(t, PrimitiveType.Cube, "tie", Mat("tie_red", new Color(0.8f, 0.15f, 0.15f)), V(0, 1.28f, 0.21f), V(0.1f, 0.12f, 0.04f));
                    Part(t, PrimitiveType.Cube, "tieTip", Mat("tie_red", new Color(0.8f, 0.15f, 0.15f)), V(0, 1.08f, 0.22f), V(0.07f, 0.3f, 0.035f));
                }
                // 腿 + 鞋
                var legL = Pivot(t, "LegL", V(-0.16f, 0.72f, 0));
                Part(legL.transform, PrimitiveType.Cube, "mesh", pants, V(0, -0.32f, 0), V(0.19f, 0.64f, 0.2f));
                Part(legL.transform, PrimitiveType.Cube, "shoe", shoe, V(0, -0.62f, 0.05f), V(0.21f, 0.12f, 0.34f));
                Part(legL.transform, PrimitiveType.Cube, "lace1", eyeW, V(0, -0.565f, 0.1f), V(0.13f, 0.018f, 0.03f));
                Part(legL.transform, PrimitiveType.Cube, "lace2", eyeW, V(0, -0.565f, 0.16f), V(0.13f, 0.018f, 0.03f));
                Part(legL.transform, PrimitiveType.Cube, "sole", Mat("sole", new Color(0.2f, 0.16f, 0.12f)), V(0, -0.685f, 0.05f), V(0.22f, 0.03f, 0.36f));
                var legR = Pivot(t, "LegR", V(0.16f, 0.72f, 0));
                Part(legR.transform, PrimitiveType.Cube, "mesh", pants, V(0, -0.32f, 0), V(0.19f, 0.64f, 0.2f));
                Part(legR.transform, PrimitiveType.Cube, "shoe", shoe, V(0, -0.62f, 0.05f), V(0.21f, 0.12f, 0.34f));
                Part(legR.transform, PrimitiveType.Cube, "lace1", eyeW, V(0, -0.565f, 0.1f), V(0.13f, 0.018f, 0.03f));
                Part(legR.transform, PrimitiveType.Cube, "lace2", eyeW, V(0, -0.565f, 0.16f), V(0.13f, 0.018f, 0.03f));
                Part(legR.transform, PrimitiveType.Cube, "sole", Mat("sole", new Color(0.2f, 0.16f, 0.12f)), V(0, -0.685f, 0.05f), V(0.22f, 0.03f, 0.36f));
                // 手臂 + 手
                var armL = Pivot(t, "ArmL", V(-0.4f, 1.32f, 0));
                Part(armL.transform, PrimitiveType.Cube, "mesh", skin, V(0, -0.26f, 0), V(0.17f, 0.52f, 0.17f));
                Part(armL.transform, PrimitiveType.Cube, "cuff", shirt, V(0, -0.05f, 0), V(0.19f, 0.08f, 0.19f));
                Part(armL.transform, PrimitiveType.Sphere, "hand", skin, V(0, -0.54f, 0), V(0.2f, 0.2f, 0.2f));
                var armR = Pivot(t, "ArmR", V(0.4f, 1.32f, 0));
                Part(armR.transform, PrimitiveType.Cube, "mesh", skin, V(0, -0.26f, 0), V(0.17f, 0.52f, 0.17f));
                Part(armR.transform, PrimitiveType.Cube, "cuff", shirt, V(0, -0.05f, 0), V(0.19f, 0.08f, 0.19f));
                Part(armR.transform, PrimitiveType.Sphere, "hand", skin, V(0, -0.54f, 0), V(0.2f, 0.2f, 0.2f));
                // 精修服饰：垫肩/口袋/补丁/腰带金扣/驼背
                Material shirtD = Mat("shirtD_" + d.id, ShirtColor(d.id) * 0.78f);
                Part(t, PrimitiveType.Sphere, "shoulderL", shirt, V(-0.36f, 1.38f, 0), V(0.23f, 0.2f, 0.23f));
                Part(t, PrimitiveType.Sphere, "shoulderR", shirt, V(0.36f, 1.38f, 0), V(0.23f, 0.2f, 0.23f));
                Part(t, PrimitiveType.Cube, "pocket", shirtD, V(-0.15f, 1.16f, 0.215f), V(0.11f, 0.09f, 0.03f));
                Part(t, PrimitiveType.Cube, "patch", shirtD, V(0.15f, 0.95f, 0.225f), V(0.12f, 0.1f, 0.03f), V(0, 0, 8));
                Part(t, PrimitiveType.Cube, "belt", black, V(0, 0.74f, 0), V(0.58f, 0.09f, 0.4f));
                Part(t, PrimitiveType.Cube, "buckle", Mat("gold", new Color(0.9f, 0.75f, 0.25f)), V(0, 0.74f, 0.21f), V(0.09f, 0.06f, 0.03f));
                Part(t, PrimitiveType.Sphere, "hump", shirtD, V(0, 1.34f, -0.22f), V(0.38f, 0.32f, 0.24f));
                // 大头：颅 + 下巴 + 鼻 + 耳 + 头发 + 滑稽五官
                var head = Pivot(t, "Head", V(0, 1.66f, 0));
                Part(head.transform, PrimitiveType.Sphere, "skull", skin, Vector3.zero, V(0.58f, 0.54f, 0.52f));
                Part(head.transform, PrimitiveType.Cube, "jaw", skin, V(0, -0.24f, 0.08f), V(0.34f, 0.18f, 0.3f));
                Part(head.transform, PrimitiveType.Cube, "nose", skin, V(0, -0.03f, 0.27f), V(0.09f, 0.1f, 0.08f));
                Part(head.transform, PrimitiveType.Sphere, "earL", skin, V(-0.3f, 0.02f, 0), V(0.09f, 0.11f, 0.07f));
                Part(head.transform, PrimitiveType.Sphere, "earR", skin, V(0.3f, 0.02f, 0), V(0.09f, 0.11f, 0.07f));
                if (d.id != "tank" && d.prop != "bucket" && d.prop != "helmet")
                {
                    Part(head.transform, PrimitiveType.Cube, "hair1", hair, V(-0.08f, 0.28f, 0.05f), V(0.06f, 0.14f, 0.06f), V(0, 0, 15));
                    Part(head.transform, PrimitiveType.Cube, "hair2", hair, V(0.04f, 0.3f, 0.02f), V(0.06f, 0.16f, 0.06f), V(0, 0, -8));
                    Part(head.transform, PrimitiveType.Cube, "hair3", hair, V(0.14f, 0.26f, 0.06f), V(0.05f, 0.12f, 0.05f), V(0, 0, -20));
                }
                Part(head.transform, PrimitiveType.Sphere, "eyeL", eyeW, V(-0.12f, 0.07f, 0.2f), V(0.12f, 0.12f, 0.08f));
                Part(head.transform, PrimitiveType.Sphere, "eyeR", eyeW, V(0.12f, 0.07f, 0.2f), V(0.12f, 0.12f, 0.08f));
                Part(head.transform, PrimitiveType.Sphere, "pupilL", black, V(-0.1f, 0.07f, 0.26f), V(0.05f, 0.05f, 0.04f));
                Part(head.transform, PrimitiveType.Sphere, "pupilR", black, V(0.14f, 0.07f, 0.26f), V(0.05f, 0.05f, 0.04f));
                Part(head.transform, PrimitiveType.Cube, "mouth", black, V(0, -0.18f, 0.24f), V(0.18f, 0.05f, 0.03f));
                Part(head.transform, PrimitiveType.Cube, "tooth", eyeW, V(0.04f, -0.14f, 0.25f), V(0.045f, 0.045f, 0.02f));
                // 精修五官：歪牙/眉毛/鼻孔/舌头
                Part(head.transform, PrimitiveType.Cube, "tooth2", eyeW, V(-0.05f, -0.145f, 0.25f), V(0.04f, 0.035f, 0.02f));
                Part(head.transform, PrimitiveType.Cube, "tongue", Mat("tongue_red", new Color(0.75f, 0.25f, 0.3f)), V(0.01f, -0.215f, 0.24f), V(0.1f, 0.03f, 0.03f));
                Part(head.transform, PrimitiveType.Cube, "browL", hair, V(-0.12f, 0.165f, 0.245f), V(0.13f, 0.035f, 0.03f), V(0, 0, 14));
                Part(head.transform, PrimitiveType.Cube, "browR", hair, V(0.12f, 0.165f, 0.245f), V(0.13f, 0.035f, 0.03f), V(0, 0, -14));
                Part(head.transform, PrimitiveType.Cube, "nostrilL", black, V(-0.02f, -0.055f, 0.31f), V(0.018f, 0.018f, 0.015f));
                Part(head.transform, PrimitiveType.Cube, "nostrilR", black, V(0.02f, -0.055f, 0.31f), V(0.018f, 0.018f, 0.015f));
                // 快尸金丝眼镜
                if (d.id == "runner")
                {
                    Material gold = Mat("gold", new Color(0.9f, 0.75f, 0.25f));
                    Part(head.transform, PrimitiveType.Cube, "glassL", gold, V(-0.12f, 0.07f, 0.28f), V(0.15f, 0.03f, 0.02f));
                    Part(head.transform, PrimitiveType.Cube, "glassR", gold, V(0.12f, 0.07f, 0.28f), V(0.15f, 0.03f, 0.02f));
                    Part(head.transform, PrimitiveType.Cube, "glassB", gold, V(0, 0.07f, 0.285f), V(0.1f, 0.02f, 0.015f));
                }
                // 类型特色头饰
                if (d.id == "runner")
                    Part(head.transform, PrimitiveType.Cube, "headband", Mat("band_red", new Color(0.85f, 0.2f, 0.15f)), V(0, 0.16f, 0), V(0.6f, 0.08f, 0.54f));
                var headCol = head.AddComponent<SphereCollider>();
                headCol.radius = 0.3f;
                head.AddComponent<HeadHit>();

                // 道具
                if (!string.IsNullOrEmpty(d.prop))
                {
                    var prop = Pivot(t, "Prop", V(0, 2.0f, 0));
                    BuildProp(prop.transform, d.prop);
                }

                // 根碰撞体（身体判定）
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = V(0, 0.85f, 0);
                cap.height = 1.45f;
                cap.radius = 0.26f;
                root.AddComponent<Zombie>();
                SetLayerRecursively(root, zombieLayer);
                SavePrefab(root, folder + "/" + d.id + ".prefab");
            }
            AssetDatabase.SaveAssets();
        }

        static Color ShirtColor(string id)
        {
            switch (id)
            {
                case "cone": return new Color(0.6f, 0.45f, 0.3f);
                case "bucket": return new Color(0.45f, 0.45f, 0.5f);
                case "runner": return new Color(0.75f, 0.7f, 0.55f);
                case "dancer": return new Color(0.85f, 0.5f, 0.7f);
                case "tank": return new Color(0.4f, 0.35f, 0.3f);
                default: return new Color(0.5f, 0.42f, 0.35f);
            }
        }

        static void BuildProp(Transform p, string prop)
        {
            switch (prop)
            {
                case "cone":
                    Part(p, PrimitiveType.Cube, "base", Mat("cone_orange", new Color(0.95f, 0.45f, 0.1f)), Vector3.zero, V(0.42f, 0.05f, 0.42f));
                    Part(p, PrimitiveType.Cube, "baseIn", Mat("cone_dark", new Color(0.8f, 0.35f, 0.08f)), V(0, 0.055f, 0), V(0.34f, 0.015f, 0.34f));
                    Part(p, PrimitiveType.Cylinder, "cone", Mat("cone_orange", new Color(0.95f, 0.45f, 0.1f)), V(0, 0.22f, 0), V(0.24f, 0.22f, 0.24f));
                    Part(p, PrimitiveType.Cylinder, "stripe", Mat("cream", new Color(0.98f, 0.94f, 0.85f)), V(0, 0.16f, 0), V(0.26f, 0.035f, 0.26f));
                    Part(p, PrimitiveType.Cylinder, "stripe2", Mat("cream", new Color(0.98f, 0.94f, 0.85f)), V(0, 0.3f, 0), V(0.2f, 0.03f, 0.2f));
                    Part(p, PrimitiveType.Sphere, "tip", Mat("cone_dark", new Color(0.8f, 0.35f, 0.08f)), V(0, 0.45f, 0), V(0.07f, 0.06f, 0.07f));
                    break;
                case "bucket":
                    Part(p, PrimitiveType.Cylinder, "bucket", Mat("bucket_gray", new Color(0.6f, 0.62f, 0.65f)), V(0, 0.1f, 0), V(0.36f, 0.17f, 0.36f));
                    Part(p, PrimitiveType.Cylinder, "rim", Mat("dark", new Color(0.2f, 0.2f, 0.22f)), V(0, 0.26f, 0), V(0.38f, 0.02f, 0.38f));
                    Part(p, PrimitiveType.Cylinder, "rimB", Mat("dark", new Color(0.2f, 0.2f, 0.22f)), V(0, -0.06f, 0), V(0.33f, 0.015f, 0.33f));
                    // 磕碰凹痕
                    Part(p, PrimitiveType.Cube, "dent1", Mat("bucket_dent", new Color(0.45f, 0.47f, 0.5f)), V(0.14f, 0.12f, 0.15f), V(0.07f, 0.05f, 0.02f), V(0, 35, 12));
                    Part(p, PrimitiveType.Cube, "dent2", Mat("bucket_dent", new Color(0.45f, 0.47f, 0.5f)), V(-0.16f, 0.04f, 0.12f), V(0.05f, 0.04f, 0.02f), V(0, -30, -8));
                    // 提手：双侧柱 + 顶梁
                    Part(p, PrimitiveType.Cube, "handleL", Mat("dark", new Color(0.2f, 0.2f, 0.22f)), V(-0.17f, 0.3f, 0), V(0.025f, 0.1f, 0.025f));
                    Part(p, PrimitiveType.Cube, "handleR", Mat("dark", new Color(0.2f, 0.2f, 0.22f)), V(0.17f, 0.3f, 0), V(0.025f, 0.1f, 0.025f));
                    Part(p, PrimitiveType.Cube, "handleT", Mat("dark", new Color(0.2f, 0.2f, 0.22f)), V(0, 0.36f, 0), V(0.36f, 0.03f, 0.03f));
                    break;
                case "paper":
                    p.localPosition = V(0.5f, 1.15f, 0.35f);
                    p.localRotation = Quaternion.Euler(-20, -15, 0);
                    Part(p, PrimitiveType.Cube, "paper", Mat("paper_white", new Color(0.95f, 0.93f, 0.85f)), Vector3.zero, V(0.38f, 0.3f, 0.025f));
                    Part(p, PrimitiveType.Cube, "headline", Mat("dark", new Color(0.2f, 0.2f, 0.2f)), V(0, 0.11f, 0.015f), V(0.32f, 0.05f, 0.006f));
                    Part(p, PrimitiveType.Cube, "photo", Mat("photo_gray", new Color(0.6f, 0.62f, 0.6f)), V(-0.09f, 0.02f, 0.015f), V(0.12f, 0.1f, 0.005f));
                    Part(p, PrimitiveType.Cube, "lines", Mat("dark", new Color(0.3f, 0.3f, 0.3f)), V(0.07f, 0.04f, 0.015f), V(0.16f, 0.02f, 0.006f));
                    Part(p, PrimitiveType.Cube, "lines2", Mat("dark", new Color(0.3f, 0.3f, 0.3f)), V(0.07f, 0f, 0.015f), V(0.16f, 0.02f, 0.006f));
                    Part(p, PrimitiveType.Cube, "lines3", Mat("dark", new Color(0.3f, 0.3f, 0.3f)), V(0.02f, -0.08f, 0.015f), V(0.26f, 0.02f, 0.006f));
                    Part(p, PrimitiveType.Cube, "lines4", Mat("dark", new Color(0.3f, 0.3f, 0.3f)), V(0.02f, -0.12f, 0.015f), V(0.26f, 0.02f, 0.006f));
                    break;
                case "tutu":
                    p.localPosition = V(0, 0.9f, 0);
                    Part(p, PrimitiveType.Cylinder, "tutu", Mat("tutu_pink", new Color(0.95f, 0.55f, 0.75f)), Vector3.zero, V(0.9f, 0.07f, 0.9f));
                    Part(p, PrimitiveType.Cylinder, "tutu2", Mat("tutu_pink2", new Color(0.9f, 0.45f, 0.68f)), V(0, 0.06f, 0), V(0.72f, 0.05f, 0.72f));
                    Part(p, PrimitiveType.Cylinder, "tutu3", Mat("tutu_pink", new Color(0.95f, 0.55f, 0.75f)), V(0, 0.11f, 0), V(0.55f, 0.04f, 0.55f));
                    Part(p, PrimitiveType.Cylinder, "waist", Mat("tutu_pink2", new Color(0.9f, 0.45f, 0.68f)), V(0, 0.15f, 0), V(0.42f, 0.05f, 0.42f));
                    Part(p, PrimitiveType.Sphere, "crown", Mat("star", new Color(1f, 0.85f, 0.3f), 0.4f, new Color(0.6f, 0.45f, 0.05f)), V(0, 1.18f, 0), V(0.2f, 0.13f, 0.2f));
                    // 皇冠尖齿
                    for (int i = -1; i <= 1; i++)
                        Part(p, PrimitiveType.Cube, "crownT" + i, Mat("star", new Color(1f, 0.85f, 0.3f), 0.4f, new Color(0.6f, 0.45f, 0.05f)), V(i * 0.08f, 1.3f, 0), V(0.05f, 0.08f, 0.05f));
                    break;
                case "helmet":
                    Part(p, PrimitiveType.Sphere, "helmet", Mat("helmet_dark", new Color(0.25f, 0.35f, 0.22f)), V(0, -0.02f, 0), V(0.64f, 0.42f, 0.6f));
                    Part(p, PrimitiveType.Cube, "stripe", Mat("gun_yellow", new Color(1f, 0.85f, 0.3f)), V(0, 0.13f, 0), V(0.07f, 0.13f, 0.52f));
                    Part(p, PrimitiveType.Cylinder, "brim", Mat("helmet_dark", new Color(0.25f, 0.35f, 0.22f)), V(0, -0.12f, 0), V(0.68f, 0.03f, 0.64f));
                    // 铆钉 + 下巴带
                    for (int i = 0; i < 4; i++)
                        Part(p, PrimitiveType.Sphere, "rivet" + i, Mat("gun_yellow", new Color(1f, 0.85f, 0.3f)),
                            V(Mathf.Cos(i * Mathf.PI / 2 + 0.6f) * 0.3f, -0.1f, Mathf.Sin(i * Mathf.PI / 2 + 0.6f) * 0.28f), V(0.045f, 0.045f, 0.045f));
                    Part(p, PrimitiveType.Cube, "strap", Mat("dark", new Color(0.2f, 0.2f, 0.22f)), V(0, -0.2f, 0.18f), V(0.04f, 0.14f, 0.03f));
                    break;
            }
        }

        static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursively(c.gameObject, layer);
        }
    }
}
