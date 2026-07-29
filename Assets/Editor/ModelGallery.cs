using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BalconyDefense.EditorTools
{
    /// <summary>模型画廊：把每个预制体单独渲染成 PNG，用于目检建模质量。</summary>
    public static class ModelGallery
    {
        static string OutDir { get { return Path.Combine(Directory.GetCurrentDirectory(), "gallery"); } }

        public static void Run()
        {
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sunGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.75f, 0.8f, 0.9f);

            var camGo = new GameObject("Cam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
            cam.fieldOfView = 40f;

            foreach (var d in WeaponDef.Catalog())
                ShootOne(cam, "Assets/Resources/Prefabs/Weapons/" + d.id + ".prefab", "w_" + d.id,
                    new Vector3(0.55f, 0.3f, -0.85f), new Vector3(0f, 0.02f, 0.15f));
            foreach (var d in ZombieDef.Catalog())
                ShootOne(cam, "Assets/Resources/Prefabs/Zombies/" + d.id + ".prefab", "z_" + d.id,
                    new Vector3(1.7f, 1.9f, 2.7f), new Vector3(0f, 1.0f, 0f));
            string[] props = { "tree", "bush", "mushroom", "cloud", "lamp", "hydrant", "mailbox", "pot", "apple", "flower_red", "flower_yellow" };
            foreach (var p in props)
                ShootOne(cam, "Assets/Resources/Prefabs/Props/" + p + ".prefab", "p_" + p,
                    new Vector3(3.2f, 2.6f, 4.2f), new Vector3(0f, 1.6f, 0f));
            Debug.Log("=== GALLERY DONE ===");
        }

        static void ShootOne(Camera cam, string prefabPath, string name, Vector3 camPos, Vector3 lookAt)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (p == null) { Debug.LogWarning("GALLERY missing " + prefabPath); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
            // 按包围盒自适应取景
            var bounds = CalcBounds(go);
            float radius = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
            cam.transform.position = bounds.center + (camPos - lookAt).normalized * radius * 2.6f;
            cam.transform.LookAt(bounds.center);
            var rt = new RenderTexture(900, 600, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(900, 600, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 900, 600), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
            Debug.Log("GALLERY " + name);
        }

        static Bounds CalcBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
