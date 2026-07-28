using System.Collections.Generic;
using UnityEngine;

namespace BalconyDefense
{
    /// <summary>
    /// 武器系统：数据驱动，支持连发/单发/霰弹/狙击开镜/加特林预热/
    /// 喷火持续灼烧/冰冻减速/榴弹抛射/激光穿透。手感 = 后坐 + 视角上抬 +
    /// 屏幕震动 + 枪口火光 + 曳光 + 命中反馈。
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        public static WeaponSystem I { get; private set; }

        PlayerController player;
        Transform socket;                 // 挂点在相机下
        WeaponDef[] catalog;
        readonly List<WeaponDef> unlocked = new List<WeaponDef>();
        readonly Dictionary<string, int[]> ammo = new Dictionary<string, int[]>(); // id -> [mag, reserve]
        readonly Dictionary<string, GameObject> views = new Dictionary<string, GameObject>();
        int current = -1;
        float fireTimer, reloadTimer, spinTimer, flameSfxTimer;
        bool reloading, zooming;
        float baseFov = 62f;
        Camera cam;
        ParticleSystem flamePs;
        Light flameLight;
        LineRenderer beam;
        float beamTimer, fovKick;

        public WeaponDef CurrentDef { get { return current >= 0 && current < unlocked.Count ? unlocked[current] : null; } }

        /// <summary>冒烟测试用：直接以当前武器开火一次。</summary>
        public void DebugFire()
        {
            var d = CurrentDef;
            if (d == null || !views.ContainsKey(d.id)) return;
            Fire(d, views[d.id].GetComponent<WeaponViewModel>());
        }

        /// <summary>冒烟测试用：瞄准指定世界坐标开火一次。</summary>
        public void DebugFireAt(Vector3 worldPos)
        {
            var d = CurrentDef;
            if (d == null || !views.ContainsKey(d.id)) return;
            cam.transform.rotation = Quaternion.LookRotation(worldPos - cam.transform.position);
            Fire(d, views[d.id].GetComponent<WeaponViewModel>());
        }

        void Awake()
        {
            I = this;
            player = GetComponent<PlayerController>();
            cam = GetComponentInChildren<Camera>();
            socket = new GameObject("WeaponSocket").transform;
            socket.SetParent(cam.transform, false);
            socket.localPosition = new Vector3(0.34f, -0.34f, 0.55f);
            socket.localRotation = Quaternion.identity;
            catalog = WeaponDef.Catalog();
            foreach (var d in catalog) ammo[d.id] = new int[] { d.magSize, d.reserveMax };
            // 激光束
            var beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(transform, false);
            beam = beamGo.AddComponent<LineRenderer>();
            beam.material = new Material(Shader.Find("Sprites/Default"));
            beam.startWidth = 0.06f; beam.endWidth = 0.02f;
            beam.positionCount = 2;
            beam.enabled = false;
            BuildFlameFX();
        }
        void OnDestroy() { if (I == this) I = null; }

        public void OnLevelStart(int levelNumber)
        {
            unlocked.Clear();
            foreach (var d in catalog) if (d.unlockLevel <= levelNumber) unlocked.Add(d);
            foreach (var kv in ammo) { var d = Find(kv.Key); kv.Value[0] = d.magSize; kv.Value[1] = d.reserveMax; }
            // 预实例化视模型
            foreach (var d in unlocked) EnsureView(d);
            // 先隐藏全部视图，避免重新开始时上一把武器残留（current=-1 时 Select 不会隐藏旧枪）
            foreach (var kv in views) if (kv.Value != null) kv.Value.SetActive(false);
            // 停止可能残留的喷火状态
            if (flamePs != null && flamePs.isPlaying) flamePs.Stop();
            if (flameLight != null) flameLight.enabled = false;
            reloading = false; reloadTimer = 0; spinTimer = 0; zooming = false;
            current = -1;
            Select(0);
            player.CenterView();
        }

        /// <summary>按波次解锁新武器，返回新解锁武器名（无则 null）。</summary>
        public string UnlockTier(int tier)
        {
            string names = null;
            foreach (var d in catalog)
            {
                if (d.unlockLevel != tier || unlocked.Contains(d)) continue;
                unlocked.Add(d);
                EnsureView(d);
                names = names == null ? d.displayName : names + "、" + d.displayName;
            }
            if (names != null) RefreshWeaponBar();
            return names;
        }

        WeaponDef Find(string id) { foreach (var d in catalog) if (d.id == id) return d; return catalog[0]; }

        public void RefillReserve(float frac)
        {
            foreach (var d in unlocked)
            {
                var a = ammo[d.id];
                a[1] = Mathf.Min(d.reserveMax, a[1] + Mathf.CeilToInt(d.reserveMax * frac));
            }
            RefreshAmmoUI();
        }

        void EnsureView(WeaponDef d)
        {
            if (views.ContainsKey(d.id)) return;
            var prefab = Resources.Load<GameObject>("Prefabs/Weapons/" + d.id);
            if (prefab == null) { Debug.LogError("缺少武器预制体: " + d.id); return; }
            var go = Instantiate(prefab, socket);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.SetActive(false);
            var vm = go.AddComponent<WeaponViewModel>();
            vm.Init(d);
            views[d.id] = go;
        }

        public void Select(int idx)
        {
            if (unlocked.Count == 0) return;
            idx = (idx + unlocked.Count) % unlocked.Count;
            if (idx == current) return;
            if (current >= 0 && views.ContainsKey(unlocked[current].id)) views[unlocked[current].id].SetActive(false);
            current = idx;
            var d = unlocked[current];
            var go = views[d.id];
            go.SetActive(true);
            go.GetComponent<WeaponViewModel>().OnDraw();
            reloading = false; reloadTimer = 0; spinTimer = 0;
            cam.fieldOfView = baseFov;
            AudioManager.I.Play("switch");
            RefreshAmmoUI();
            RefreshWeaponBar();
        }

        void RefreshAmmoUI()
        {
            var d = CurrentDef; if (d == null) return;
            var a = ammo[d.id];
            UIManager.I.SetAmmo(a[0], a[1] >= 900 ? -1 : a[1], d.displayName);
            // 属性面板：伤害 · 射速 · 弹匣（喷火器显示持续伤害）
            string dmg = d.mode == FireMode.Flame ? Mathf.RoundToInt(d.dps) + "/秒" : (d.pellets > 1 ? d.damage + "×" + d.pellets : Mathf.RoundToInt(d.damage).ToString());
            UIManager.I.SetWeaponStats("伤害 " + dmg + " · 射速 " + Mathf.RoundToInt(60f / d.fireInterval) + "/分 · 弹匣 " + d.magSize);
        }

        void RefreshWeaponBar()
        {
            var names = new string[unlocked.Count];
            for (int i = 0; i < unlocked.Count; i++) names[i] = unlocked[i].displayName;
            UIManager.I.SetWeaponBar(names, current);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing || CurrentDef == null)
            {
                if (flamePs != null && flamePs.isPlaying) flamePs.Stop();
                if (flameLight != null) flameLight.enabled = false;
                return;
            }
            var d = CurrentDef;
            var a = ammo[d.id];

            // 切换武器：数字键 + 滚轮
            for (int i = 0; i < unlocked.Count && i < 12; i++)
            {
                KeyCode k = i < 9 ? KeyCode.Alpha1 + i : (i == 9 ? KeyCode.Alpha0 : (i == 10 ? KeyCode.Minus : KeyCode.Equals));
                if (Input.GetKeyDown(k)) Select(i);
            }
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll > 0.01f) Select(current + 1);
            else if (scroll < -0.01f) Select(current - 1);

            // 开镜
            bool wantZoom = d.zoomFov > 0 && Input.GetMouseButton(1) && !reloading;
            if (wantZoom != zooming)
            {
                zooming = wantZoom;
                UIManager.I.SetCrosshairVisible(!zooming);
            }
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, (zooming ? d.zoomFov : baseFov) - fovKick, Time.deltaTime * 12f);
            fovKick = Mathf.Lerp(fovKick, 0, Time.deltaTime * 9f);
            var vm = views[d.id].GetComponent<WeaponViewModel>();
            vm.SetHidden(zooming);

            // 换弹
            if (reloading)
            {
                reloadTimer -= Time.deltaTime;
                if (reloadTimer <= 0)
                {
                    reloading = false;
                    int need = d.magSize - a[0];
                    int take = Mathf.Min(need, a[1]);
                    a[0] += take; a[1] -= take;
                    RefreshAmmoUI();
                }
                return;
            }
            if (Input.GetKeyDown(KeyCode.R) && a[0] < d.magSize && a[1] > 0) StartReload(d, vm);

            // 加特林预热
            bool trigger = d.auto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
            if (d.spinUp > 0)
            {
                if (trigger && a[0] > 0)
                {
                    spinTimer += Time.deltaTime;
                    vm.SetSpin(Mathf.Clamp01(spinTimer / d.spinUp));
                    if (spinTimer < d.spinUp) { trigger = false; if (!AudioManager.I.IsPlaying("spin")) AudioManager.I.Play("spin"); }
                }
                else { spinTimer = Mathf.Max(0, spinTimer - Time.deltaTime * 2f); vm.SetSpin(spinTimer / d.spinUp); }
            }

            fireTimer -= Time.deltaTime;
            if (trigger && fireTimer <= 0 && a[0] > 0)
            {
                fireTimer = d.fireInterval;
                Fire(d, vm);
                a[0]--;
                RefreshAmmoUI();
                if (a[0] <= 0 && a[1] > 0) StartReload(d, vm);
            }
            else if (d.mode == FireMode.Flame && flamePs.isPlaying && (!trigger || a[0] <= 0))
            {
                flamePs.Stop();
                flameLight.enabled = false;
            }

            if (beamTimer > 0) { beamTimer -= Time.deltaTime; if (beamTimer <= 0) beam.enabled = false; }
            if (boomSfxTimer > 0) boomSfxTimer -= Time.deltaTime;
        }

        void StartReload(WeaponDef d, WeaponViewModel vm)
        {
            reloading = true;
            reloadTimer = d.reloadTime;
            vm.OnReload(d.reloadTime);
            AudioManager.I.Play("reload");
        }

        void Fire(WeaponDef d, WeaponViewModel vm)
        {
            vm.OnFire(d.recoil);
            player.KickPitch += d.kick;
            fovKick = Mathf.Min(4f, fovKick + d.kick * 0.55f);
            CameraShake.I.Add(d.shake);
            Transform muzzle = vm.Muzzle;
            Effects.MuzzleFlash(muzzle, d.tracerColor);
            AudioManager.I.Play(d.sfxShot);
            // 武器专属开火特效
            switch (d.id)
            {
                case "pistol": case "smg": case "rifle": case "lmg": case "minigun": case "vulcan":
                    Effects.ShellEject(muzzle.position, vm.transform.right);
                    break;
                case "sniper":
                    Effects.ShellEject(muzzle.position, vm.transform.right);
                    Effects.SmokePuff(muzzle.position + cam.transform.forward * 0.3f);
                    break;
                case "shotgun":
                    Effects.SmokePuff(muzzle.position + cam.transform.forward * 0.2f);
                    break;
                case "phone":
                    Effects.RingFlash(muzzle.position + cam.transform.forward * 0.3f);
                    break;
            }

            switch (d.mode)
            {
                case FireMode.Hitscan:
                    ShootRay(d, muzzle, 1, false);
                    break;
                case FireMode.Spread:
                    ShootRay(d, muzzle, d.pellets, false);
                    break;
                case FireMode.Beam:
                    if (d.id == "laser") ShootRay(d, muzzle, 1, true);
                    else { ShootRay(d, muzzle, 1, false); }
                    ShowBeam(muzzle.position, lastHitPoint, d.tracerColor);
                    break;
                case FireMode.Projectile:
                    Projectile.Launch(muzzle.position, AimDir(0.5f), d);
                    break;
                case FireMode.Flame:
                    FlameTick(d, muzzle);
                    break;
            }
        }

        Vector3 AimDir(float spreadDeg)
        {
            var dir = cam.transform.forward;
            if (spreadDeg > 0)
            {
                float s = spreadDeg * (zooming ? 0.25f : 1f);
                dir = Quaternion.Euler(Random.Range(-s, s), Random.Range(-s, s), 0) * dir;
            }
            return dir;
        }

        Vector3 lastHitPoint;
        static int hitMask = -1;

        static int HitMask
        {
            get
            {
                if (hitMask == -1)
                {
                    int z = LayerMask.NameToLayer("Zombie");
                    int g = LayerMask.NameToLayer("Ground");
                    hitMask = 0;
                    if (z >= 0) hitMask |= 1 << z;
                    if (g >= 0) hitMask |= 1 << g;
                    if (hitMask == 0) hitMask = Physics.DefaultRaycastLayers;
                }
                return hitMask;
            }
        }

        void ShootRay(WeaponDef d, Transform muzzle, int pellets, bool pierce)
        {
            int maxTargets = pierce ? 4 : 3;   // 子弹穿透：最多贯穿 3 个僵尸（激光 4 个）
            for (int p = 0; p < pellets; p++)
            {
                Vector3 dir = AimDir(d.spreadDeg);
                Ray ray = new Ray(cam.transform.position, dir);
                Vector3 end = ray.origin + dir * d.range;
                var hits = Physics.RaycastAll(ray, d.range, HitMask);
                System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
                int n = 0;
                foreach (var h in hits)
                {
                    if (ApplyHit(h, d, muzzle))
                    {
                        end = h.point;
                        if (++n >= maxTargets) break;   // 穿透上限，停在该目标处
                    }
                    else { end = h.point; break; }      // 命中地面：子弹被挡下
                }
                lastHitPoint = end;
                if (d.mode != FireMode.Beam) Effects.Tracer(muzzle.position, end, d.tracerColor);
                else if (pellets == 1) lastHitPoint = end;
            }
        }

        bool ApplyHit(RaycastHit h, WeaponDef d, Transform muzzle)
        {
            var head = h.collider.GetComponent<HeadHit>();
            var z = head != null ? head.owner : h.collider.GetComponentInParent<Zombie>();
            if (z == null || z.Dead)
            {
                Effects.Impact(h.point, h.normal, d.tracerColor);
                Effects.DustBurst(h.point);                 // 打在地上：尘土飞扬
                if (d.aoe > 0) Splash(h.point, d, null);   // 爆裂弹落地也炸
                return false;
            }
            bool isHead = head != null;
            z.TakeDamage(d.damage, isHead, h.point);
            if (d.slowFactor > 0) { z.ApplySlow(d.slowFactor, d.slowTime); Effects.FrostBurst(h.point); }
            if (d.stunChance > 0 && Random.value < d.stunChance) { z.ApplyStun(1.6f); Effects.RingFlash(h.point); }
            if (d.aoe > 0) Splash(h.point, d, z);          // 爆裂弹命中爆炸
            UIManager.I.Hitmarker(isHead);
            return true;
        }

        float boomSfxTimer;

        /// <summary>爆裂弹：小范围爆炸，对周围僵尸溅射伤害（直接命中的目标除外）。</summary>
        void Splash(Vector3 pos, WeaponDef d, Zombie direct)
        {
            Effects.Explosion(pos, 1.6f);
            if (boomSfxTimer <= 0) { boomSfxTimer = 0.14f; AudioManager.I.Play("explosion", 0.5f); }
            var gm = GameManager.I;
            if (gm == null) return;
            var snapshot = gm.Alive.ToArray();
            foreach (var z in snapshot)
            {
                if (z == null || z.Dead || z == direct) continue;
                float dist = Vector3.Distance(pos, z.transform.position + Vector3.up * 1f);
                if (dist > d.aoe) continue;
                float fall = 1f - dist / d.aoe;
                z.TakeDamage(d.damage * (0.25f + 0.45f * fall), false, z.transform.position + Vector3.up * 1.1f);
            }
        }

        void FlameTick(WeaponDef d, Transform muzzle)
        {
            if (!flamePs.isPlaying) flamePs.Play();
            flameLight.enabled = true;
            flamePs.transform.position = muzzle.position;
            flamePs.transform.rotation = Quaternion.LookRotation(cam.transform.forward);
            flameLight.transform.position = muzzle.position + cam.transform.forward;
            flameSfxTimer -= Time.deltaTime;
            if (flameSfxTimer <= 0) { flameSfxTimer = 0.4f; AudioManager.I.Play("shot_flame"); }
            // 锥形范围伤害
            Vector3 fwd = cam.transform.forward;
            foreach (var z in GameManager.I.Alive)
            {
                if (z == null || z.Dead) continue;
                Vector3 to = z.transform.position + Vector3.up * 1.1f - cam.transform.position;
                float dist = to.magnitude;
                if (dist > d.range) continue;
                if (Vector3.Angle(fwd, to) > 26f) continue;
                z.TakeDamage(d.dps * d.fireInterval, false, z.transform.position + Vector3.up * 1.2f);
                z.ApplyBurn(d.burnTime);
                if (Random.value < 0.3f) UIManager.I.Hitmarker(false);
            }
        }

        void ShowBeam(Vector3 from, Vector3 to, Color c)
        {
            beam.enabled = true;
            beamTimer = 0.08f;
            beam.startColor = c; beam.endColor = c;
            beam.SetPosition(0, from);
            beam.SetPosition(1, to);
        }

        void BuildFlameFX()
        {
            var go = new GameObject("FlameFX");
            go.transform.SetParent(transform, false);
            flamePs = go.AddComponent<ParticleSystem>();
            var main = flamePs.main;
            main.startLifetime = 0.5f;
            main.startSpeed = 9f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.25f, 0.02f));
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = flamePs.emission;
            em.rateOverTime = 90f;
            var shape = flamePs.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f; shape.radius = 0.15f;
            var col = flamePs.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.material = new Material(Shader.Find("Sprites/Default"));
            flamePs.Stop();
            var lgo = new GameObject("FlameLight");
            lgo.transform.SetParent(transform, false);
            flameLight = lgo.AddComponent<Light>();
            flameLight.type = LightType.Point;
            flameLight.color = new Color(1f, 0.5f, 0.15f);
            flameLight.range = 9f; flameLight.intensity = 2.4f;
            flameLight.enabled = false;
        }
    }
}
