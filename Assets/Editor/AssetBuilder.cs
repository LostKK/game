using System.IO;
using UnityEditor;
using UnityEngine;

namespace BalconyDefense.EditorTools
{
    /// <summary>
    /// 资产流水线总控：图层 → 材质 → 音频 → 武器预制体 → 僵尸预制体 → 场景。
    /// 菜单：Balcony Defense / Build All Assets
    /// </summary>
    public static class AssetBuilder
    {
        const string MaterialsDir = "Assets/Materials";
        const string AudioDir = "Assets/Resources/Audio";
        const string WeaponDir = "Assets/Resources/Prefabs/Weapons";
        const string ZombieDir = "Assets/Resources/Prefabs/Zombies";
        const string PropDir = "Assets/Resources/Prefabs/Props";
        const string SceneDir = "Assets/Scenes";
        const string ScenePath = "Assets/Scenes/Chapter1.unity";

        [MenuItem("Balcony Defense/Build All Assets")]
        public static void BuildAll()
        {
            EnsureFolders();
            int zombieLayer = EnsureLayer("Zombie", 8);
            int groundLayer = EnsureLayer("Ground", 9);

            WavSynth.GenerateAll(AudioDir);
            AssetDatabase.Refresh();

            PrefabFactory.BuildAllWeapons(WeaponDir);
            PrefabFactory.BuildAllZombies(ZombieDir, zombieLayer);
            // Blender FBX 高精模型覆盖图元预制体（FBX 缺失时保留图元回退）
            BlenderPrefabBuilder.BuildAll(WeaponDir, ZombieDir, PropDir, zombieLayer);
            CC0PrefabBuilder.BuildCC0All(ZombieDir, WeaponDir, zombieLayer);
            SceneFactory.BuildScene(ScenePath, groundLayer);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("=== 阳台保卫战：全部资产生成完毕 ===");
        }

        static void EnsureFolders()
        {
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(AudioDir);
            Directory.CreateDirectory(WeaponDir);
            Directory.CreateDirectory(ZombieDir);
            Directory.CreateDirectory(PropDir);
            Directory.CreateDirectory(SceneDir);
            AssetDatabase.Refresh();
        }

        /// <summary>确保 TagManager 中存在指定层，返回层索引。</summary>
        static int EnsureLayer(string name, int preferred)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) { Debug.LogError("找不到 TagManager.asset"); return 0; }
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            for (int i = preferred; i < layers.arraySize; i++)
            {
                var el = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(el.stringValue))
                {
                    el.stringValue = name;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }
            Debug.LogError("没有可用图层槽位: " + name);
            return 0;
        }
    }
}
