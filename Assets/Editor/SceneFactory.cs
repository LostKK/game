using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BalconyDefense.EditorTools
{
    /// <summary>场景工厂：PvZ 风小院战场 + 二楼阳台 + 玩家装备 + 管理器，保存 Chapter1.unity。</summary>
    public static class SceneFactory
    {
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        public static void BuildScene(string scenePath, int groundLayer)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- 光照/氛围 ----------
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -25f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.8f, 0.9f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.7f, 0.85f, 0.95f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 200f;

            var env = new GameObject("Environment").transform;

            // ---------- 大地 ----------
            Ground(env, "Ground", new Color(0.42f, 0.7f, 0.3f), V(0, -0.51f, 30), V(90, 1, 130), groundLayer);

            // 棋盘草坪（PvZ 致敬）
            Material g1 = PrefabFactory.Mat("grass1", new Color(0.45f, 0.76f, 0.32f));
            Material g2 = PrefabFactory.Mat("grass2", new Color(0.38f, 0.66f, 0.27f));
            int ti = 0;
            for (int x = -5; x <= 5; x++)
                for (int z = 0; z < 17; z++)
                {
                    var tile = PrefabFactory.Part(env, PrimitiveType.Cube, "tile" + (ti++),
                        (x + z) % 2 == 0 ? g1 : g2, V(x * 2f, 0.02f, 7f + z * 2f), V(2f, 0.06f, 2f));
                    tile.layer = groundLayer;
                }
            // 街道
            Ground(env, "SidewalkA", new Color(0.75f, 0.74f, 0.7f), V(0, 0.03f, 42.5f), V(60, 0.08f, 5f), groundLayer);
            Ground(env, "Road", new Color(0.32f, 0.33f, 0.36f), V(0, 0.02f, 50f), V(60, 0.06f, 10f), groundLayer);
            Ground(env, "SidewalkB", new Color(0.75f, 0.74f, 0.7f), V(0, 0.03f, 57.5f), V(60, 0.08f, 5f), groundLayer);
            for (int i = -9; i <= 9; i++)  // 车道虚线
                PrefabFactory.Part(env, PrimitiveType.Cube, "dash" + i,
                    PrefabFactory.Mat("dash", new Color(0.95f, 0.85f, 0.3f)), V(i * 3.2f, 0.06f, 50f), V(1.6f, 0.02f, 0.25f));

            // ---------- 自家房子 + 二楼阳台 ----------
            Material cream = PrefabFactory.Mat("wall_cream", new Color(0.96f, 0.9f, 0.78f));
            Material wood = PrefabFactory.Mat("wood", new Color(0.6f, 0.42f, 0.28f));
            Material roofM = PrefabFactory.Mat("roof_red", new Color(0.8f, 0.3f, 0.22f));
            // 立面（玩家在二楼，室内不可见）
            PrefabFactory.Part(env, PrimitiveType.Cube, "Facade", cream, V(0, 4f, -2.4f), V(13f, 8f, 0.5f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "Roof", roofM, V(0, 8.4f, -0.5f), V(14f, 0.4f, 6f), V(8f, 0, 0));
            // 立面窗户（二楼阳台两侧 + 一楼）
            Material winM = PrefabFactory.Mat("window", new Color(0.55f, 0.8f, 0.95f), 0.5f);
            Material frameM = PrefabFactory.Mat("frame", Color.white);
            foreach (var wx in new[] { -4.2f, 4.2f })
            {
                PrefabFactory.Part(env, PrimitiveType.Cube, "WinF" + wx, frameM, V(wx, 5.6f, -2.1f), V(1.8f, 2.2f, 0.15f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "WinG" + wx, winM, V(wx, 5.6f, -2.05f), V(1.5f, 1.9f, 0.15f));
            }
            foreach (var wx in new[] { -4.2f, 0f, 4.2f })
            {
                PrefabFactory.Part(env, PrimitiveType.Cube, "WinF1" + wx, frameM, V(wx, 1.8f, -2.1f), V(1.6f, 2f, 0.15f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "WinG1" + wx, winM, V(wx, 1.8f, -2.05f), V(1.3f, 1.7f, 0.15f));
            }
            // 阳台地面（无围栏设计，视野开阔；边缘仅保留低矮踢脚线）
            PrefabFactory.Part(env, PrimitiveType.Cube, "BalconyFloor", wood, V(0, 3.92f, 0.6f), V(10f, 0.25f, 5.6f));
            Material railM = PrefabFactory.Mat("rail", Color.white);
            PrefabFactory.Part(env, PrimitiveType.Cube, "EdgeTrim", railM, V(0, 4.1f, 3.35f), V(10f, 0.12f, 0.1f));
            // 玻璃护栏：齐腰高、全透明——玩家贴在阳台边可直视楼下，无视线死角
            Material glass = PrefabFactory.TransparentMat("glass", new Color(0.75f, 0.92f, 1f, 0.18f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "GlassRail", glass, V(0, 4.5f, 3.42f), V(9.6f, 0.9f, 0.05f));
            for (int i = -4; i <= 4; i++)
                PrefabFactory.Part(env, PrimitiveType.Cube, "RailPost" + i, railM, V(i * 1.2f, 4.5f, 3.44f), V(0.06f, 0.95f, 0.07f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "RailTop", railM, V(0, 4.97f, 3.42f), V(9.8f, 0.07f, 0.09f));
            // 阳台地板木纹
            Material woodD = PrefabFactory.Mat("wood_dark", new Color(0.5f, 0.34f, 0.22f));
            for (int i = -3; i <= 3; i++)
                PrefabFactory.Part(env, PrimitiveType.Cube, "Plank" + i, woodD, V(i * 1.35f, 4.05f, 0.6f), V(0.05f, 0.01f, 5.5f));
            // ---------- 房屋精修：大门/门廊/百叶窗/窗台/屋脊/烟囱/壁灯 ----------
            Material doorM = PrefabFactory.Mat("door_main", new Color(0.55f, 0.3f, 0.18f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "DoorFrame", frameM, V(0, 1.7f, -2.12f), V(1.7f, 2.9f, 0.18f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "Door", doorM, V(0, 1.62f, -2.04f), V(1.35f, 2.6f, 0.14f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "DoorPanel1", woodD, V(0, 2.2f, -1.96f), V(0.95f, 0.8f, 0.04f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "DoorPanel2", woodD, V(0, 1.15f, -1.96f), V(0.95f, 0.8f, 0.04f));
            PrefabFactory.Part(env, PrimitiveType.Sphere, "Knob", PrefabFactory.Mat("gold", new Color(0.9f, 0.75f, 0.25f)), V(0.5f, 1.6f, -1.93f), V(0.09f, 0.09f, 0.09f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "Doormat", PrefabFactory.Mat("mat_red", new Color(0.7f, 0.25f, 0.2f)), V(0, 0.06f, -1.2f), V(1.6f, 0.05f, 1f));
            // 门廊柱 + 壁灯
            foreach (var px in new[] { -1.8f, 1.8f })
            {
                PrefabFactory.Part(env, PrimitiveType.Cube, "PorchCol" + px, frameM, V(px, 1.9f, -1.0f), V(0.18f, 3.8f, 0.18f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "LanternArm" + px, PrefabFactory.Mat("dark", new Color(0.15f, 0.13f, 0.12f)), V(px * 0.65f, 2.6f, -2.05f), V(0.06f, 0.06f, 0.3f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "Lantern" + px, PrefabFactory.Mat("lantern_glow", new Color(1f, 0.85f, 0.5f), 0.3f, new Color(1f, 0.8f, 0.4f)), V(px * 0.65f, 2.45f, -1.92f), V(0.16f, 0.22f, 0.16f));
            }
            // 百叶窗 + 窗台（二楼两窗 + 一楼三窗）
            Material shutM = PrefabFactory.Mat("shutter", new Color(0.35f, 0.55f, 0.4f));
            foreach (var wx in new[] { -4.2f, 4.2f })
            {
                PrefabFactory.Part(env, PrimitiveType.Cube, "ShutL2" + wx, shutM, V(wx - 1.15f, 5.6f, -2.08f), V(0.42f, 2.2f, 0.1f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "ShutR2" + wx, shutM, V(wx + 1.15f, 5.6f, -2.08f), V(0.42f, 2.2f, 0.1f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "Sill2" + wx, frameM, V(wx, 4.42f, -1.95f), V(2f, 0.12f, 0.35f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "Cross2v" + wx, frameM, V(wx, 5.6f, -2.0f), V(0.08f, 1.9f, 0.1f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "Cross2h" + wx, frameM, V(wx, 5.6f, -2.0f), V(1.5f, 0.08f, 0.1f));
            }
            foreach (var wx in new[] { -4.2f, 0f, 4.2f })
            {
                if (wx == 0f) continue;  // 中间是大门
                PrefabFactory.Part(env, PrimitiveType.Cube, "ShutL1" + wx, shutM, V(wx - 1.05f, 1.8f, -2.08f), V(0.38f, 2f, 0.1f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "ShutR1" + wx, shutM, V(wx + 1.05f, 1.8f, -2.08f), V(0.38f, 2f, 0.1f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "Sill1" + wx, frameM, V(wx, 0.72f, -1.95f), V(1.8f, 0.12f, 0.35f));
            }
            // 屋脊 + 烟囱
            PrefabFactory.Part(env, PrimitiveType.Cube, "Ridge", PrefabFactory.Mat("roof_ridge", new Color(0.65f, 0.22f, 0.16f)), V(0, 8.75f, -0.5f), V(14.2f, 0.25f, 0.5f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "Chimney", PrefabFactory.Mat("brick", new Color(0.7f, 0.35f, 0.28f)), V(4.6f, 9.3f, -1.2f), V(0.9f, 1.6f, 0.9f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "ChimneyCap", PrefabFactory.Mat("dark", new Color(0.15f, 0.13f, 0.12f)), V(4.6f, 10.15f, -1.2f), V(1.1f, 0.15f, 1.1f));
            // 阳台花盆（放在地面两侧，不挡视线）
            for (int i = 0; i < 2; i++)
            {
                float px = i == 0 ? -4.2f : 4.2f;
                PrefabFactory.Part(env, PrimitiveType.Cylinder, "Pot" + i, PrefabFactory.Mat("pot", new Color(0.75f, 0.4f, 0.25f)), V(px, 4.25f, -1.2f), V(0.35f, 0.2f, 0.35f));
                PrefabFactory.Part(env, PrimitiveType.Sphere, "Bloom" + i, PrefabFactory.Mat(i == 1 ? "flower_yellow" : "flower_red", i == 1 ? new Color(1f, 0.85f, 0.3f) : new Color(0.95f, 0.35f, 0.4f)), V(px, 4.6f, -1.2f), V(0.3f, 0.3f, 0.3f));
            }

            // ---------- 院墙栅栏 ----------
            Material fenceM = PrefabFactory.Mat("fence", new Color(0.95f, 0.95f, 0.92f));
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 22; i++)
                {
                    float z = 6.5f + i * 1.6f;
                    PrefabFactory.Part(env, PrimitiveType.Cube, "Picket" + side + "_" + i, fenceM, V(side * 11f, 0.6f, z), V(0.12f, 1.2f, 0.25f));
                    if (i % 5 == 0)
                        PrefabFactory.Part(env, PrimitiveType.Cube, "RailH" + side + "_" + i, fenceM, V(side * 11f, 0.9f, z + 4f), V(0.08f, 0.12f, 8f));
                }
            // 前院矮栅栏（僵尸的攻击目标：停在栅栏前啃咬，PvZ 式草坪防线）
            for (int i = -13; i <= 13; i++)
            {
                float fx = i * 0.8f;
                PrefabFactory.Part(env, PrimitiveType.Cube, "FrontPicket" + i, fenceM, V(fx, 0.45f, 8.6f), V(0.14f, 0.9f, 0.1f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "FrontTip" + i, fenceM, V(fx, 0.95f, 8.6f), V(0.16f, 0.12f, 0.12f), V(0, 0, 45));
            }
            PrefabFactory.Part(env, PrimitiveType.Cube, "FrontRailT", fenceM, V(0, 0.62f, 8.6f), V(21.4f, 0.1f, 0.07f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "FrontRailB", fenceM, V(0, 0.28f, 8.6f), V(21.4f, 0.1f, 0.07f));

            // ---------- 对面房屋（装饰） ----------
            BuildNeighborHouse(env, -14f, 66f, PrefabFactory.Mat("house_pink", new Color(0.95f, 0.7f, 0.72f)), roofM);
            BuildNeighborHouse(env, 0f, 68f, PrefabFactory.Mat("house_blue", new Color(0.6f, 0.78f, 0.92f)), PrefabFactory.Mat("roof_blue", new Color(0.35f, 0.5f, 0.75f)));
            BuildNeighborHouse(env, 14f, 66f, PrefabFactory.Mat("house_yellow", new Color(0.98f, 0.88f, 0.55f)), roofM);

            // ---------- 树木/花/白云/信箱 ----------
            BuildTree(env, -14f, 14f);
            BuildTree(env, 14f, 26f);
            BuildTree(env, -15f, 34f);
            var rng = new System.Random(9);
            for (int i = 0; i < 16; i++)
            {
                float fx = (float)(rng.NextDouble() * 20 - 10), fz = 8f + (float)rng.NextDouble() * 30f;
                PrefabFactory.Part(env, PrimitiveType.Cube, "stem" + i, PrefabFactory.Mat("leaf", new Color(0.3f, 0.6f, 0.25f)), V(fx, 0.15f, fz), V(0.05f, 0.3f, 0.05f));
                PrefabFactory.Part(env, PrimitiveType.Sphere, "fl" + i, PrefabFactory.Mat(i % 2 == 0 ? "flower_red" : "flower_yellow", i % 2 == 0 ? new Color(0.95f, 0.35f, 0.4f) : new Color(1f, 0.85f, 0.3f)), V(fx, 0.35f, fz), V(0.18f, 0.18f, 0.18f));
            }
            Material cloudM = PrefabFactory.Mat("cloud", new Color(1f, 1f, 1f));
            for (int i = 0; i < 5; i++)
            {
                float cx = -25f + i * 12f, cy = 22f + (i % 3) * 4f, cz = 45f + i * 8f;
                var croot = new GameObject("Cloud" + i).transform;
                croot.SetParent(env, false);
                for (int k = 0; k < 4; k++)
                    PrefabFactory.Part(croot, PrimitiveType.Sphere, "puff" + k, cloudM,
                        V(cx + k * 1.6f - 2.4f, cy + (k % 2) * 0.7f, cz), V(3f - k * 0.3f, 1.6f, 2f));
            }
            // 信箱
            PrefabFactory.Part(env, PrimitiveType.Cube, "MailPost", wood, V(10.5f, 0.6f, 41f), V(0.12f, 1.2f, 0.12f));
            PrefabFactory.Part(env, PrimitiveType.Cube, "MailBox", PrefabFactory.Mat("mail", new Color(0.85f, 0.25f, 0.25f)), V(10.5f, 1.35f, 41f), V(0.5f, 0.35f, 0.7f));

            // ---------- 庭院精修：石板路/灌木/蘑菇/树果 ----------
            Material stone = PrefabFactory.Mat("stone", new Color(0.8f, 0.78f, 0.72f));
            for (int i = 0; i < 7; i++)
                PrefabFactory.Part(env, PrimitiveType.Cube, "Path" + i, stone, V((i % 2 == 0 ? -0.35f : 0.35f), 0.07f, 7.5f - i * 1.5f), V(1.1f, 0.05f, 0.9f), V(0, (i % 3 - 1) * 6f, 0));
            Material bushM = PrefabFactory.Mat("bush", new Color(0.25f, 0.55f, 0.22f));
            foreach (var bx in new[] { -5.6f, -2.8f, 2.8f, 5.6f })
            {
                PrefabFactory.Part(env, PrimitiveType.Sphere, "Bush" + bx, bushM, V(bx, 0.5f, -0.6f), V(1.1f, 0.85f, 0.9f));
                PrefabFactory.Part(env, PrimitiveType.Sphere, "BushTop" + bx, bushM, V(bx + 0.3f, 0.85f, -0.55f), V(0.6f, 0.5f, 0.5f));
            }
            foreach (var (mx, mz) in new[] { (-8.5f, 12f), (9f, 18f), (-9.2f, 24f) })
            {
                PrefabFactory.Part(env, PrimitiveType.Cylinder, "MushStem" + mx, PrefabFactory.Mat("cream", new Color(0.98f, 0.94f, 0.85f)), V(mx, 0.15f, mz), V(0.12f, 0.15f, 0.12f));
                PrefabFactory.Part(env, PrimitiveType.Sphere, "MushCap" + mx, PrefabFactory.Mat("mush_red", new Color(0.85f, 0.25f, 0.2f)), V(mx, 0.38f, mz), V(0.36f, 0.2f, 0.36f));
            }
            Material appleM = PrefabFactory.Mat("apple", new Color(0.9f, 0.2f, 0.15f));
            var appleSpots = new[] { (-14f, 14f), (14f, 26f), (-15f, 34f) };
            for (int ti2 = 0; ti2 < appleSpots.Length; ti2++)
                for (int k = 0; k < 3; k++)
                    PrefabFactory.Part(env, PrimitiveType.Sphere, "Apple" + ti2 + "_" + k, appleM,
                        V(appleSpots[ti2].Item1 + Mathf.Cos(k * 2.1f + ti2) * 1.2f, 3.4f + (k % 2) * 0.7f, appleSpots[ti2].Item2 + Mathf.Sin(k * 2.1f + ti2) * 1.2f),
                        V(0.18f, 0.18f, 0.18f));

            // ---------- 街道精修：斑马线/路灯/消防栓/井盖 ----------
            for (int i = -3; i <= 3; i++)
                PrefabFactory.Part(env, PrimitiveType.Cube, "Zebra" + i, PrefabFactory.Mat("zebra", new Color(0.92f, 0.92f, 0.9f)), V(i * 1.3f, 0.055f, 50f), V(0.7f, 0.02f, 8.6f));
            Material poleM = PrefabFactory.Mat("pole", new Color(0.3f, 0.32f, 0.35f));
            Material lampGlow = PrefabFactory.Mat("lamp_glow", new Color(1f, 0.95f, 0.7f), 0.3f, new Color(1f, 0.9f, 0.5f));
            foreach (var lx in new[] { -10f, 10f })
            {
                PrefabFactory.Part(env, PrimitiveType.Cylinder, "LampPole" + lx, poleM, V(lx, 2.5f, 44.5f), V(0.14f, 2.5f, 0.14f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "LampArm" + lx, poleM, V(lx * 0.96f, 4.9f, 45.3f), V(0.1f, 0.1f, 1.8f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "LampHead" + lx, lampGlow, V(lx * 0.96f, 4.75f, 46.2f), V(0.35f, 0.3f, 0.5f));
            }
            PrefabFactory.Part(env, PrimitiveType.Cylinder, "Hydrant", PrefabFactory.Mat("hyd_red", new Color(0.85f, 0.2f, 0.15f)), V(8.5f, 0.45f, 42.5f), V(0.28f, 0.45f, 0.28f));
            PrefabFactory.Part(env, PrimitiveType.Sphere, "HydrantTop", PrefabFactory.Mat("hyd_red", new Color(0.85f, 0.2f, 0.15f)), V(8.5f, 0.95f, 42.5f), V(0.24f, 0.18f, 0.24f));
            PrefabFactory.Part(env, PrimitiveType.Cylinder, "HydrantCap", PrefabFactory.Mat("gold", new Color(0.9f, 0.75f, 0.25f)), V(8.5f, 0.55f, 42.5f), V(0.32f, 0.06f, 0.32f));
            PrefabFactory.Part(env, PrimitiveType.Cylinder, "Manhole", PrefabFactory.Mat("manhole", new Color(0.35f, 0.36f, 0.4f)), V(-3f, 0.06f, 52f), V(0.9f, 0.02f, 0.9f));

            // ---------- 天空精修：太阳/光晕/飞鸟 ----------
            Material sunM = PrefabFactory.Mat("sun", new Color(1f, 0.92f, 0.5f), 0.2f, new Color(1f, 0.9f, 0.45f));
            Material haloM = PrefabFactory.TransparentMat("halo", new Color(1f, 0.95f, 0.7f, 0.25f));
            PrefabFactory.Part(env, PrimitiveType.Sphere, "SunHalo", haloM, V(-28f, 32f, 95f), V(11f, 11f, 11f));
            PrefabFactory.Part(env, PrimitiveType.Sphere, "Sun", sunM, V(-28f, 32f, 95f), V(6.5f, 6.5f, 6.5f));
            Material birdM = PrefabFactory.Mat("bird", new Color(0.25f, 0.22f, 0.2f));
            var birds = new[] { (8f, 26f, 60f), (12f, 28f, 66f), (5f, 29f, 70f), (-6f, 27f, 64f) };
            for (int i = 0; i < birds.Length; i++)
            {
                PrefabFactory.Part(env, PrimitiveType.Cube, "BirdL" + i, birdM, V(birds[i].Item1 - 0.25f, birds[i].Item2, birds[i].Item3), V(0.5f, 0.05f, 0.14f), V(0, 0, 22f));
                PrefabFactory.Part(env, PrimitiveType.Cube, "BirdR" + i, birdM, V(birds[i].Item1 + 0.25f, birds[i].Item2, birds[i].Item3), V(0.5f, 0.05f, 0.14f), V(0, 0, -22f));
            }

            // ---------- 玩家（站在阳台边缘，视线无遮挡） ----------
            var player = new GameObject("Player");
            player.transform.position = V(0, 5.55f, 3.15f);
            player.AddComponent<PlayerController>();
            player.AddComponent<WeaponSystem>();
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = Vector3.zero;
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.8f, 0.98f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraShake>();

            // ---------- 管理器 ----------
            var mgr = new GameObject("[Managers]");
            mgr.AddComponent<GameManager>();
            mgr.AddComponent<UIManager>();
            mgr.AddComponent<AudioManager>();

            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log("场景已生成: " + scenePath);
        }

        static void Ground(Transform parent, string name, Color c, Vector3 pos, Vector3 scale, int layer)
        {
            var g = PrefabFactory.Part(parent, PrimitiveType.Cube, name, PrefabFactory.Mat(name, c), pos, scale);
            g.layer = layer;
        }

        static void BuildNeighborHouse(Transform parent, float x, float z, Material wall, Material roof)
        {
            PrefabFactory.Part(parent, PrimitiveType.Cube, "NH" + x, wall, V(x, 3.2f, z), V(9f, 6.4f, 7f));
            PrefabFactory.Part(parent, PrimitiveType.Cube, "NR" + x, roof, V(x, 6.9f, z), V(10f, 1.2f, 8f));
            Material winM = PrefabFactory.Mat("window", new Color(0.55f, 0.8f, 0.95f), 0.5f);
            foreach (var wx in new[] { -2.2f, 2.2f })
                PrefabFactory.Part(parent, PrimitiveType.Cube, "NW" + x + "_" + wx, winM, V(x + wx, 3.8f, z - 3.6f), V(1.6f, 1.8f, 0.2f));
            PrefabFactory.Part(parent, PrimitiveType.Cube, "ND" + x, PrefabFactory.Mat("door", new Color(0.5f, 0.32f, 0.2f)), V(x, 1.3f, z - 3.6f), V(1.3f, 2.6f, 0.2f));
        }

        static void BuildTree(Transform parent, float x, float z)
        {
            Material trunk = PrefabFactory.Mat("trunk", new Color(0.45f, 0.3f, 0.18f));
            Material leaf = PrefabFactory.Mat("leaf", new Color(0.3f, 0.6f, 0.25f));
            PrefabFactory.Part(parent, PrimitiveType.Cylinder, "TT" + x + z, trunk, V(x, 1.5f, z), V(0.5f, 1.5f, 0.5f));
            PrefabFactory.Part(parent, PrimitiveType.Sphere, "TL" + x + z + "_1", leaf, V(x, 3.8f, z), V(3.4f, 2.8f, 3.4f));
            PrefabFactory.Part(parent, PrimitiveType.Sphere, "TL" + x + z + "_2", leaf, V(x + 1f, 4.6f, z + 0.5f), V(2.2f, 1.8f, 2.2f));
            PrefabFactory.Part(parent, PrimitiveType.Sphere, "TL" + x + z + "_3", leaf, V(x - 1.1f, 4.4f, z - 0.4f), V(2f, 1.6f, 2f));
        }
    }
}
