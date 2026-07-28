using System.Collections.Generic;
using UnityEngine;

namespace BalconyDefense
{
    /// <summary>特效中枢：绿色浆液、曳光、枪口火光、爆炸、命中火花。全部运行时程序化生成并复用。</summary>
    public static class Effects
    {
        static Texture2D softTex;
        static Material particleMat;
        static Transform root;

        static void EnsureInit()
        {
            if (root != null) return;
            root = new GameObject("[Effects]").transform;
            // 柔和圆点粒子贴图
            softTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                    float a = Mathf.Clamp01(1f - d);
                    softTex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            softTex.Apply();
            particleMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = softTex };
        }

        // ---------- 浆液/火花爆发 ----------
        public static void GooBurst(Vector3 pos, float scale, Color color)
        {
            EnsureInit();
            Burst(pos, scale, color, 14, 4.5f, 0.55f, 0.16f, true);
        }

        public static void Impact(Vector3 pos, Vector3 normal, Color color)
        {
            EnsureInit();
            Burst(pos + normal * 0.05f, 0.5f, color, 6, 3f, 0.3f, 0.09f, false);
        }

        /// <summary>子弹入土：草皮碎屑 + 扬尘。</summary>
        public static void DustBurst(Vector3 pos)
        {
            EnsureInit();
            Burst(pos + Vector3.up * 0.06f, 0.8f, new Color(0.72f, 0.62f, 0.42f), 10, 4f, 0.5f, 0.13f, true);
            Burst(pos + Vector3.up * 0.1f, 0.6f, new Color(0.65f, 0.68f, 0.55f), 6, 1.8f, 0.8f, 0.22f, false);
        }

        static void Burst(Vector3 pos, float scale, Color color, int count, float speed, float life, float size, bool gravity)
        {
            var go = new GameObject("burst");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = life;
            main.startSpeed = speed * scale;
            main.startSize = size * scale * 3f;
            main.startColor = color;
            main.gravityModifier = gravity ? 1.2f : 0.2f;
            main.maxParticles = count + 4;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().material = particleMat;
            ps.Play();
            Object.Destroy(go, life + 0.3f);
        }

        // ---------- 彗星式弹道（弹头飞行 + 拖尾） ----------
        class Comet
        {
            public LineRenderer lr;
            public Vector3 from, to;
            public float t, dur, streak;
            public bool active;
        }
        static readonly List<Comet> comets = new List<Comet>();
        static CometDriver driver;

        public static void Tracer(Vector3 from, Vector3 to, Color color)
        {
            EnsureInit();
            if (driver == null) driver = new GameObject("CometDriver").AddComponent<CometDriver>();
            Comet c = null;
            foreach (var x in comets) if (!x.active) { c = x; break; }
            if (c == null)
            {
                c = new Comet();
                var go = new GameObject("comet");
                go.transform.SetParent(root, false);
                c.lr = go.AddComponent<LineRenderer>();
                c.lr.material = particleMat;
                c.lr.positionCount = 2;
                comets.Add(c);
            }
            c.from = from; c.to = to;
            float dist = Vector3.Distance(from, to);
            c.dur = Mathf.Clamp(dist / 220f, 0.015f, 0.3f);  // 弹速约 220 米/秒（视觉）
            c.streak = Mathf.Min(4f, dist * 0.3f);
            c.t = 0;
            c.active = true;
            c.lr.enabled = true;
            c.lr.startWidth = 0.1f;
            c.lr.endWidth = 0.03f;
            c.lr.startColor = new Color(1f, 1f, 1f, 1f);
            c.lr.endColor = new Color(color.r, color.g, color.b, 0.6f);
            c.lr.SetPosition(0, from);
            c.lr.SetPosition(1, from);
        }

        class CometDriver : MonoBehaviour
        {
            void Update()
            {
                foreach (var c in comets)
                {
                    if (!c.active) continue;
                    c.t += Time.deltaTime;
                    float k = Mathf.Clamp01(c.t / c.dur);
                    Vector3 head = Vector3.Lerp(c.from, c.to, k);
                    Vector3 tail = Vector3.Lerp(c.from, c.to, Mathf.Clamp01(k - c.streak / Mathf.Max(0.01f, Vector3.Distance(c.from, c.to))));
                    c.lr.SetPosition(0, tail);
                    c.lr.SetPosition(1, head);
                    if (k >= 1f)
                    {
                        c.active = false;
                        StartCoroutine(FadeOut(c.lr, 0.06f));
                    }
                }
            }

            System.Collections.IEnumerator FadeOut(LineRenderer lr, float dur)
            {
                yield return new WaitForSeconds(dur);
                if (lr != null) lr.enabled = false;
            }
        }

        // ---------- 爆头特效（红金爆裂 + 红色闪光） ----------
        public static void HeadshotPop(Vector3 pos)
        {
            EnsureInit();
            Burst(pos, 1.3f, new Color(1f, 0.25f, 0.1f), 18, 6f, 0.6f, 0.2f, true);
            Burst(pos, 1.0f, new Color(1f, 0.85f, 0.2f), 12, 4.5f, 0.5f, 0.15f, false);
            var go = new GameObject("hsflash");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.3f, 0.1f);
            l.range = 9f;
            l.intensity = 4f;
            Object.Destroy(go, 0.15f);
        }

        // ---------- 自拍闪光灯（白色环形爆闪） ----------
        public static void RingFlash(Vector3 pos)
        {
            EnsureInit();
            Burst(pos, 1.2f, Color.white, 16, 3f, 0.25f, 0.2f, false);
            var go = new GameObject("ringflash");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Color.white;
            l.range = 12f;
            l.intensity = 6f;
            Object.Destroy(go, 0.12f);
        }

        // ---------- 冰霜迸溅（寒冰枪命中） ----------
        public static void FrostBurst(Vector3 pos)
        {
            EnsureInit();
            Burst(pos, 0.9f, new Color(0.6f, 0.9f, 1f), 12, 3.5f, 0.5f, 0.15f, false);
            Burst(pos, 0.6f, Color.white, 8, 2.5f, 0.6f, 0.12f, false);
        }

        // ---------- 弹壳抛射 ----------
        public static void ShellEject(Vector3 pos, Vector3 right)
        {
            EnsureInit();
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "shell";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(root, true);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.025f, 0.05f, 0.025f);
            go.GetComponent<Renderer>().material = new Material(Shader.Find("Standard")) { color = new Color(0.9f, 0.75f, 0.3f) };
            var s = go.AddComponent<Shell>();
            s.vel = right * Random.Range(0.8f, 1.4f) + Vector3.up * Random.Range(1.5f, 2.2f);
            s.angVel = Random.Range(400f, 900f);
            Object.Destroy(go, 1.2f);
        }

        class Shell : MonoBehaviour
        {
            public Vector3 vel;
            public float angVel;
            void Update()
            {
                vel.y -= 9f * Time.deltaTime;
                transform.position += vel * Time.deltaTime;
                transform.Rotate(angVel * Time.deltaTime, angVel * 0.7f * Time.deltaTime, 0);
            }
        }

        // ---------- 枪口烟雾（狙击/霰弹） ----------
        public static void SmokePuff(Vector3 pos)
        {
            EnsureInit();
            var go = new GameObject("smoke");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.2f;
            main.startSpeed = 0.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startColor = new Color(0.85f, 0.85f, 0.85f, 0.5f);
            main.gravityModifier = -0.15f;  // 缓缓上升
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 1f) },
                      new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().material = particleMat;
            ps.Play();
            Object.Destroy(go, 1.5f);
        }

        // ---------- 火焰附着（燃烧的僵尸） ----------
        public static void AttachFlame(Transform target, float dur)
        {
            EnsureInit();
            if (target == null) return;
            var existing = target.Find("burnfx");
            if (existing != null) { var ps0 = existing.GetComponent<ParticleSystem>(); if (ps0 != null) { var m0 = ps0.main; m0.startLifetime = 0.4f; } return; }
            var go = new GameObject("burnfx");
            go.transform.SetParent(target, false);
            go.transform.localPosition = Vector3.up * 1.2f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.4f;
            main.startSpeed = 1.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.1f), new Color(1f, 0.3f, 0.02f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 24f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;
            go.GetComponent<ParticleSystemRenderer>().material = particleMat;
            ps.Play();
            Object.Destroy(go, dur + 0.5f);
        }

        // ---------- 击杀闪光 ----------
        public static void DeathFlash(Vector3 pos)
        {
            EnsureInit();
            var go = new GameObject("deathflash");
            go.transform.SetParent(root, false);
            go.transform.position = pos + Vector3.up * 1.2f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.5f, 1f, 0.4f);
            l.range = 8f;
            l.intensity = 3f;
            Object.Destroy(go, 0.18f);
        }

        // ---------- 枪口火光 ----------
        public static void MuzzleFlash(Transform muzzle, Color color)
        {
            EnsureInit();
            var go = new GameObject("flash");
            go.transform.SetParent(root, false);
            go.transform.position = muzzle.position + muzzle.forward * 0.08f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = 4f;
            l.intensity = 2.2f;
            // 星芒粒子
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.09f;
            main.startSpeed = 0.5f;
            main.startSize = 0.14f;
            main.startColor = new Color(1f, 0.9f, 0.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });
            go.GetComponent<ParticleSystemRenderer>().material = particleMat;
            ps.Play();
            Object.Destroy(go, 0.12f);
        }

        // ---------- 爆炸 ----------
        public static void Explosion(Vector3 pos, float radius)
        {
            EnsureInit();
            Burst(pos, 2.2f, new Color(1f, 0.6f, 0.15f), 30, 7f, 0.7f, 0.35f, true);
            Burst(pos, 1.6f, new Color(1f, 0.9f, 0.4f), 16, 4f, 0.4f, 0.3f, false);
            Burst(pos + Vector3.up * 0.5f, 2.5f, new Color(0.25f, 0.22f, 0.2f), 12, 3f, 1.1f, 0.4f, true);
            var go = new GameObject("explight");
            go.transform.SetParent(root, false);
            go.transform.position = pos + Vector3.up;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.6f, 0.2f);
            l.range = radius * 2.5f;
            l.intensity = 5f;
            Object.Destroy(go, 0.25f);
            // 地面焦痕
            var scorch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scorch.name = "scorch";
            scorch.transform.SetParent(root, true);
            scorch.transform.position = new Vector3(pos.x, 0.02f, pos.z);
            scorch.transform.localScale = new Vector3(radius * 0.7f, 0.01f, radius * 0.7f);
            Object.Destroy(scorch.GetComponent<Collider>());
            scorch.GetComponent<Renderer>().material = new Material(Shader.Find("Standard")) { color = new Color(0.12f, 0.1f, 0.09f) };
            Object.Destroy(scorch, 12f);
        }
    }
}
