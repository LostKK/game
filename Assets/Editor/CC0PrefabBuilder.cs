using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BalconyDefense.EditorTools
{
    /// <summary>
    /// CC0 专业资产（Quaternius Zombie Apocalypse Kit）→ 游戏预制体构建器。
    /// 僵尸：保留蒙皮骨骼与 17 组动画，自动生成 AnimatorController（Walk/Crawl 移动、
    /// Punch 攻击、Death 死亡、HitReact 受击），挂 HeadHit 到头骨、CapsuleCollider 到根。
    /// 武器：FBX 归一化为枪口朝 +Z 的视模型预制体，自动放 Muzzle 挂点。
    /// </summary>
    public static class CC0PrefabBuilder
    {
        const string CC0Root = "Assets/Models/CC0";

        /// <summary>僵尸 id → CC0 模型名；cone/bucket 复用 Basic 并加 Blender 帽子。</summary>
        static readonly Dictionary<string, string> ZombieMap = new Dictionary<string, string>
        {
            { "normal", "Zombie_Basic" },
            { "cone",   "Zombie_Basic" },
            { "bucket", "Zombie_Basic" },
            { "dancer", "Zombie_Arm" },
            { "runner", "Zombie_Ribcage" },
            { "tank",   "Zombie_Chubby" },
        };

        static readonly string[] CC0WeaponIds = { "pistol", "rifle", "shotgun", "smg" };

        /// <summary>视模型目标长度（米），按真实枪械比例。</summary>
        static readonly Dictionary<string, float> WeaponLen = new Dictionary<string, float>
        {
            { "pistol", 0.34f }, { "smg", 0.55f }, { "rifle", 0.8f }, { "shotgun", 0.85f },
        };

        public static void BuildCC0All(string zombieOut, string weaponOut, int zombieLayer)
        {
            PrepareImporters();
            int z = 0, w = 0;
            foreach (var kv in ZombieMap)
                if (BuildCC0Zombie(kv.Key, kv.Value, zombieOut, zombieLayer)) z++;
            foreach (var id in CC0WeaponIds)
                if (BuildCC0Weapon(id, weaponOut)) w++;
            AssetDatabase.SaveAssets();
            Debug.Log("=== CC0 预制体构建完成：僵尸 " + z + " / 武器 " + w + " ===");
        }

        /// <summary>确保 FBX 导入为 Generic 骨骼动画，材质内嵌。</summary>
        static void PrepareImporters()
        {
            foreach (var f in AssetDatabase.FindAssets("t:Model", new[] { CC0Root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(f);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                bool dirty = false;
                if (imp.animationType != ModelImporterAnimationType.Generic)
                { imp.animationType = ModelImporterAnimationType.Generic; dirty = true; }
                if (!imp.importAnimation) { imp.importAnimation = true; dirty = true; }
                if (imp.materialName != ModelImporterMaterialName.BasedOnModelNameAndMaterialName)
                { imp.materialName = ModelImporterMaterialName.BasedOnModelNameAndMaterialName; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }

        // ---------------- 僵尸 ----------------

        static bool BuildCC0Zombie(string id, string modelName, string outDir, int zombieLayer)
        {
            string fbxPath = CC0Root + "/Zombies/" + modelName + ".fbx";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) { Debug.LogError("[CC0] 找不到 " + fbxPath); return false; }

            var root = new GameObject(id);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                // Quaternius 僵尸高约 1.74m，放大到游戏内体型
                float modelScale = (id == "tank" ? 1.5f : 1.2f);
                model.transform.localScale = Vector3.one * modelScale;

                var anim = model.GetComponent<Animator>();
                if (anim == null) anim = model.AddComponent<Animator>();
                anim.applyRootMotion = false;
                anim.runtimeAnimatorController = BuildController(modelName, fbxPath);
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // 编辑器内采样走路动画第 0 帧：骨骼归位后才能正确放置头碰撞体与帽子
                // （FBX 静置时骨骼全在原点，运行时由 Animator 驱动；Armature 节点带 ×100 缩放）
                var clips = LoadClips(fbxPath);
                var moveClip = FindClip(clips, "Walk") ?? FindClip(clips, "Crawl") ?? FindClip(clips, "Idle");
                bool sampled = moveClip != null;
                if (sampled)
                {
                    AnimationMode.StartAnimationMode();
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(model, moveClip, 0f);
                    AnimationMode.EndSampling();
                }

                // 头骨挂 HeadHit（Ribcage 等爬行躯干僵尸没有 Head，用躯干骨替代）
                var head = FindDeep(model.transform, "Head") ?? FindDeep(model.transform, "Body") ?? FindDeep(model.transform, "Hips");
                if (head == null) { Debug.LogError("[CC0] " + modelName + " 缺少可用头部骨骼"); Object.DestroyImmediate(root); return false; }
                var headCol = head.gameObject.AddComponent<SphereCollider>();
                // 骨骼世界缩放 ≈ modelScale×100，半径要除以骨骼缩放才等于 0.25m
                headCol.radius = 0.25f / Mathf.Max(head.lossyScale.x, 0.0001f);
                head.gameObject.AddComponent<HeadHit>();

                // cone / bucket：把 Blender 僵尸的帽子挂到头骨上
                if (id == "cone" || id == "bucket") AttachHat(id, head, modelScale);

                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 1.0f, 0);
                cap.height = 1.9f;
                cap.radius = 0.38f;
                root.AddComponent<Zombie>();
                SetLayerRecursively(root, zombieLayer);
                PrefabUtility.SaveAsPrefabAsset(root, outDir + "/" + id + ".prefab");
                if (sampled) AnimationMode.StopAnimationMode();   // 预制体已保存姿态，再退出采样
                return true;
            }
            finally
            {
                if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>调试：打印预制体层级/位置/缩放。</summary>
        [MenuItem("Balcony Defense/Dump CC0 Prefabs")]
        public static void DumpPrefabs()
        {
            foreach (var id in new[] { "cone", "bucket" })
            {
                var p = PrefabUtility.LoadPrefabContents("Assets/Resources/Prefabs/Zombies/" + id + ".prefab");
                DumpNode(p.transform, 0);
                PrefabUtility.UnloadPrefabContents(p);
            }
        }

        static void DumpNode(Transform t, int depth)
        {
            Debug.Log(string.Format("[DUMP] {0}{1} pos={2} scale={3} mesh={4}",
                new string(' ', depth * 2), t.name, t.localPosition, t.localScale,
                t.GetComponent<MeshFilter>() != null));
            foreach (Transform c in t) DumpNode(c, depth + 1);
        }

        /// <summary>从 Blender 版僵尸 FBX 提取帽子（Visual/Prop 下的网格）挂到头骨。
        /// 调用时骨骼已被动画采样归位：世界空间放置 + SetParent 自动换算局部变换。</summary>
        static void AttachHat(string id, Transform headBone, float modelScale)
        {
            var tmp = new GameObject("hat_tmp");
            try
            {
                bool ok = BlenderPrefabBuilder.BuildNormalized("Assets/Models/Zombies/" + id + ".fbx", tmp);
                if (!ok) return;
                var prop = tmp.transform.Find("Visual/Prop");
                if (prop == null || prop.childCount == 0) return;
                // 世界空间把头饰放到头顶（骨骼此时处于走路第 0 帧的真实位置）
                var hatHolder = new GameObject("Hat");
                hatHolder.transform.position = headBone.position + new Vector3(0f, 0.28f, 0.05f);
                hatHolder.transform.rotation = Quaternion.identity;
                // SetParent(true) 自动把局部位置/缩放换算到骨骼空间（含 Armature ×100）
                hatHolder.transform.SetParent(headBone, true);
                var kids = new List<Transform>();
                foreach (Transform c in prop) kids.Add(c);
                foreach (var c in kids) c.SetParent(hatHolder.transform, false);
            }
            finally { Object.DestroyImmediate(tmp); }
        }

        /// <summary>每个僵尸模型一个 Controller：移动/攻击/死亡/受击。</summary>
        static RuntimeAnimatorController BuildController(string modelName, string fbxPath)
        {
            string ctrlPath = "Assets/Models/CC0/Zombies/" + modelName + ".controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null) return existing;

            var clips = LoadClips(fbxPath);
            AnimationClip move = FindClip(clips, "Walk") ?? FindClip(clips, "Crawl") ?? FindClip(clips, "Run");
            AnimationClip attack = FindClip(clips, "Punch") ?? FindClip(clips, "Idle_Attack") ?? move;
            AnimationClip death = FindClip(clips, "Death") ?? move;
            AnimationClip hit = FindClip(clips, "HitReact");
            if (move == null) { Debug.LogError("[CC0] " + modelName + " 没有可用动画"); return null; }

            SetLoop(move, true); SetLoop(attack, true);
            if (hit != null) SetLoop(hit, false);
            SetLoop(death, false);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var stMove = sm.AddState("Move"); stMove.motion = move;
            var stAttack = sm.AddState("Attack"); stAttack.motion = attack;
            var stDeath = sm.AddState("Death"); stDeath.motion = death;
            sm.defaultState = stMove;

            var t1 = stMove.AddTransition(stAttack);
            t1.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            t1.hasExitTime = false; t1.duration = 0.15f;
            var t2 = stAttack.AddTransition(stMove);
            t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Attack");
            t2.hasExitTime = false; t2.duration = 0.2f;
            var t3 = sm.AddAnyStateTransition(stDeath);
            t3.AddCondition(AnimatorConditionMode.If, 0, "Die");
            t3.hasExitTime = false; t3.duration = 0.1f; t3.canTransitionToSelf = false;
            if (hit != null)
            {
                var stHit = sm.AddState("Hit"); stHit.motion = hit;
                var t4 = sm.AddAnyStateTransition(stHit);
                t4.AddCondition(AnimatorConditionMode.If, 0, "Hit");
                t4.hasExitTime = false; t4.duration = 0.05f; t4.canTransitionToSelf = false;
                var t5 = stHit.AddTransition(stMove);
                t5.hasExitTime = true; t5.exitTime = 0.85f; t5.duration = 0.15f;
            }
            return ctrl;
        }

        static List<AnimationClip> LoadClips(string fbxPath)
        {
            var list = new List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                var c = o as AnimationClip;
                if (c != null && !c.name.StartsWith("__preview__")) list.Add(c);
            }
            return list;
        }

        static AnimationClip FindClip(List<AnimationClip> clips, string key)
        {
            foreach (var c in clips)
                if (c.name.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0) return c;
            return null;
        }

        /// <summary>设置动画剪辑循环（写入 FBX 内嵌剪辑的导入设置）。</summary>
        static void SetLoop(AnimationClip clip, bool loop)
        {
            var so = new SerializedObject(clip);
            var p = so.FindProperty("m_AnimationClipSettings.m_LoopTime");
            if (p != null && p.boolValue != loop) { p.boolValue = loop; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        // ---------------- 武器 ----------------

        static bool BuildCC0Weapon(string id, string outDir)
        {
            string file = char.ToUpper(id[0]) + id.Substring(1) + ".fbx"; // Pistol/Rifle/Shotgun/SMG
            if (id == "smg") file = "SMG.fbx";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CC0Root + "/Weapons/" + file);
            if (fbx == null) { Debug.LogError("[CC0] 找不到武器 " + file); return false; }

            var root = new GameObject(id);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;

                // 量包围盒：把最长轴旋转到 +Z（枪口方向），并缩放到目标长度
                // Quaternius 枪械 FBX 长轴为 Y、枪口在 -Y、枪身顶部朝 +Z：
                // Euler(-90,0,0) 映射 -Y→+Z（枪口朝前）、+Z→+Y（顶部朝上）
                Bounds b = CalcBounds(model.transform);
                var e = b.extents;
                var rot = Quaternion.identity;
                if (e.y >= e.x && e.y >= e.z) rot = Quaternion.Euler(-90f, 0, 0);       // 长轴 Y → Z
                else if (e.x >= e.z) rot = Quaternion.Euler(0, -90f, 0);                // 长轴 X → Z
                model.transform.localRotation = rot;
                b = CalcBounds(model.transform);
                float len = Mathf.Max(b.size.x, b.size.y, b.size.z);
                float s = WeaponLen[id] / Mathf.Max(len, 0.001f);
                model.transform.localScale = Vector3.one * s;
                b = CalcBounds(model.transform);
                // 居中：枪身中心对齐挂点，略下沉让准心不被挡
                model.transform.localPosition = -b.center + new Vector3(0.02f, 0.05f, 0);

                b = CalcBounds(model.transform);
                var muzzle = new GameObject("Muzzle").transform;
                muzzle.SetParent(root.transform, false);
                muzzle.localPosition = new Vector3(b.center.x, b.center.y + b.extents.y * 0.3f, b.max.z);
                muzzle.localRotation = Quaternion.identity;

                PrefabUtility.SaveAsPrefabAsset(root, outDir + "/" + id + ".prefab");
                return true;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Bounds CalcBounds(Transform t)
        {
            var rends = t.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return new Bounds(t.position, Vector3.one * 0.1f);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------------- 工具 ----------------

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursively(c.gameObject, layer);
        }
    }
}
