using System.Collections;
using UnityEngine;

namespace BalconyDefense
{
    /// <summary>
    /// 僵尸：程序化行走/攻击动画（四肢摆动、摇头晃脑），支持灼烧/冰冻/眩晕，
    /// 死亡带滑稽旋转飞抛效果与绿色浆液迸溅。
    /// </summary>
    public class Zombie : MonoBehaviour
    {
        public bool Dead { get; private set; }

        ZombieDef def;
        GameManager gm;
        float hp, hpMax;
        float speedMul = 1f;
        float slowTimer, burnTimer, stunTimer;
        float burnTick;
        bool attacking;
        float animT;
        float baseSpeed;
        Renderer[] rends;
        Transform armL, armR, legL, legR, head, propT;
        MaterialPropertyBlock mpb;
        Color skinColor;
        float wobbleSeed;
        Transform hpBar, hpFillRoot;
        Renderer hpFill;
        Animator anim;   // CC0 骨骼动画（存在时替代程序化四肢摆动）
        static Material hpBgM, hpGreenM, hpYellowM, hpRedM;

        static void EnsureHpMats()
        {
            if (hpBgM != null) return;
            var sh = Shader.Find("Sprites/Default");
            hpBgM = new Material(sh) { color = new Color(0f, 0f, 0f, 0.65f) };
            hpGreenM = new Material(sh) { color = new Color(0.3f, 0.9f, 0.3f) };
            hpYellowM = new Material(sh) { color = new Color(1f, 0.85f, 0.2f) };
            hpRedM = new Material(sh) { color = new Color(1f, 0.28f, 0.2f) };
        }

        /// <summary>头顶血条：黑底 + 左锚定填充，绿→黄→红，始终面向相机。</summary>
        void BuildHpBar()
        {
            EnsureHpMats();
            hpBar = new GameObject("HPBar").transform;
            hpBar.SetParent(transform, false);
            hpBar.localPosition = new Vector3(0, 2.4f, 0);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bg.GetComponent<Collider>());
            bg.name = "bg";
            bg.transform.SetParent(hpBar, false);
            bg.transform.localScale = new Vector3(0.95f, 0.14f, 1f);
            bg.GetComponent<Renderer>().sharedMaterial = hpBgM;
            hpFillRoot = new GameObject("fillRoot").transform;
            hpFillRoot.SetParent(hpBar, false);
            hpFillRoot.localPosition = new Vector3(-0.45f, 0, -0.01f);
            var fq = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(fq.GetComponent<Collider>());
            fq.name = "fill";
            fq.transform.SetParent(hpFillRoot, false);
            fq.transform.localPosition = new Vector3(0.45f, 0, 0);
            fq.transform.localScale = new Vector3(0.9f, 0.09f, 1f);
            hpFill = fq.GetComponent<Renderer>();
            hpFill.sharedMaterial = hpGreenM;
        }

        void LateUpdate()
        {
            if (hpBar == null) return;
            if (Dead) { if (hpBar.gameObject.activeSelf) hpBar.gameObject.SetActive(false); return; }
            var cam = Camera.main;
            if (cam != null) hpBar.rotation = Quaternion.LookRotation(hpBar.position - cam.transform.position);
            float r = HpRatio;
            hpFillRoot.localScale = new Vector3(Mathf.Max(r, 0.0001f), 1f, 1f);
            hpFill.sharedMaterial = r > 0.5f ? hpGreenM : (r > 0.25f ? hpYellowM : hpRedM);
        }

        public void Init(ZombieDef d, GameManager manager)
        {
            def = d; gm = manager;
            hpMax = hp = d.hp * manager.HpScale;
            baseSpeed = d.speed * manager.SpeedScale;
            transform.localScale = Vector3.one * d.scale;
            skinColor = d.skin;
            rends = GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
            armL = transform.Find("Visual/ArmL"); armR = transform.Find("Visual/ArmR");
            legL = transform.Find("Visual/LegL"); legR = transform.Find("Visual/LegR");
            head = transform.Find("Visual/Head");
            propT = transform.Find("Visual/Prop");
            if (propT == null) propT = FindDeep(transform, "Hat");   // CC0 版帽子挂头骨
            wobbleSeed = Random.Range(0f, 100f);
            anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.applyRootMotion = false;
            var hh = GetComponentInChildren<HeadHit>();
            if (hh != null) hh.owner = this;
            BuildHpBar();
        }

        void Update()
        {
            if (Dead) return;
            if (gm == null || gm.State != GameState.Playing) return;

            // 绝对不变式优先于一切状态（含眩晕）：活体僵尸永不越过攻击线
            var pc = transform.position;
            if (pc.z < gm.attackZ) { pc.z = gm.attackZ; transform.position = pc; }

            // 状态计时（结束时还原染色）
            if (slowTimer > 0) { slowTimer -= Time.deltaTime; if (slowTimer <= 0) RefreshTint(); }
            if (stunTimer > 0) { stunTimer -= Time.deltaTime; DoStunSpin(); return; }
            if (burnTimer > 0)
            {
                burnTimer -= Time.deltaTime;
                if (burnTimer <= 0) RefreshTint();
                burnTick -= Time.deltaTime;
                if (burnTick <= 0)
                {
                    burnTick = 0.5f;
                    ApplyDamage(9f, false, transform.position + Vector3.up * 1.2f, true);
                    if (Dead) return;
                }
            }

            float speed = baseSpeed * (slowTimer > 0 ? 0.5f : 1f) * speedMul;
            var p = transform.position;
            if (p.z > gm.attackZ)
            {
                attacking = false;
                p.z -= speed * Time.deltaTime;
                // 芭蕾僵尸走 S 形，快尸直直冲
                if (def.id == "dancer") p.x += Mathf.Sin(Time.time * 2.2f + wobbleSeed) * Time.deltaTime * 1.6f;
                // 硬性规则：任何情况下活体僵尸不得越过攻击线（否则会被炸进阳台下方死角）
                if (p.z < gm.attackZ) p.z = gm.attackZ;
                transform.position = p;
            }
            else
            {
                // 绝对不变式：无论被何种方式推过攻击线，立即拉回栅栏前
                if (p.z < gm.attackZ) { p.z = gm.attackZ; transform.position = p; }
                attacking = true;
                clawTimer -= Time.deltaTime;
                if (clawTimer <= 0)
                {
                    clawTimer = 1f;
                    gm.DamageHouse(Mathf.RoundToInt(def.dps));
                    Effects.GooBurst(transform.position + Vector3.up * 1.4f + Vector3.back * 0.4f, 0.5f, new Color(0.8f,0.6f,0.3f));
                }
            }
            Animate(speed);
        }

        float clawTimer, flinch;

        void Animate(float speed)
        {
            // CC0 骨骼动画僵尸：由 AnimatorController 驱动，这里只同步状态
            if (anim != null)
            {
                anim.SetBool("Attack", attacking);
                anim.speed = attacking ? 1.15f : Mathf.Clamp(0.7f + speed * 0.25f, 0.7f, 1.8f);
                return;
            }
            animT += Time.deltaTime * (attacking ? 6f : 4f + speed);
            float swing = Mathf.Sin(animT);
            float amp = attacking ? 55f : 32f;
            if (armL != null) armL.localRotation = Quaternion.Euler(attacking ? -70f + swing * 25f : -62f + swing * 8f, 0, 6f);
            if (armR != null) armR.localRotation = Quaternion.Euler(attacking ? -70f - swing * 25f : -62f - swing * 8f, 0, -6f);
            if (!attacking)
            {
                if (legL != null) legL.localRotation = Quaternion.Euler(swing * amp, 0, 0);
                if (legR != null) legR.localRotation = Quaternion.Euler(-swing * amp, 0, 0);
            }
            else
            {
                if (legL != null) legL.localRotation = Quaternion.identity;
                if (legR != null) legR.localRotation = Quaternion.identity;
            }
            // 摇头晃脑 + 上下颠
            if (head != null)
            {
                head.localRotation = Quaternion.Euler(Mathf.Sin(animT * 0.5f) * 7f, Mathf.Sin(animT * 0.33f + wobbleSeed) * 10f, Mathf.Sin(animT * 0.7f) * 6f);
                head.localPosition = headBase + Vector3.up * Mathf.Abs(Mathf.Sin(animT * 0.5f)) * 0.04f;
            }
            bodyBob = Mathf.Abs(Mathf.Sin(animT * 0.5f)) * (attacking ? 0.02f : 0.06f);
            flinch = Mathf.Max(0, flinch - Time.deltaTime * 4f);
            visRoot.localPosition = new Vector3(0, bodyBob, 0);
            visRoot.localRotation = Quaternion.Euler(-flinch * 14f, 0, flinch * Mathf.Sin(animT * 3f) * 6f);
        }

        Vector3 headBase;
        float bodyBob;
        Transform visRoot;

        void Awake() { visRoot = transform.Find("Visual"); }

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

        void Start()
        {
            if (head != null) headBase = head.localPosition;
            if (visRoot == null) visRoot = transform;
        }

        void DoStunSpin()
        {
            if (head != null) head.Rotate(0, 360f * Time.deltaTime, 0, Space.Self);
            transform.Rotate(0, 180f * Time.deltaTime, 0, Space.World);
            transform.rotation = Quaternion.Euler(0, transform.rotation.eulerAngles.y, 0);
        }

        /// <summary>受击入口。返回是否命中。</summary>
        public void TakeDamage(float dmg, bool isHead, Vector3 hitPoint)
        {
            if (Dead) return;
            ApplyDamage(dmg * (isHead ? 2f : 1f), isHead, hitPoint, false);
        }

        void ApplyDamage(float dmg, bool isHead, Vector3 hitPoint, bool silent)
        {
            hp -= dmg;
            if (!silent)
            {
                flinch = 1f;  // 受击后仰（纯视觉，不改变位置）
                Effects.GooBurst(hitPoint, isHead ? 1.1f : 0.75f, new Color(0.35f, 0.75f, 0.25f));
                DamageText.Spawn(hitPoint + Vector3.up * 0.3f, Mathf.RoundToInt(dmg).ToString(), isHead ? new Color(1f, 0.35f, 0.2f) : Color.white, isHead ? 1.4f : 1f);
                AudioManager.I.PlayAt(isHead ? "hit_head" : "hit_flesh", hitPoint);
            }
            Flash(silent ? new Color(1f, 0.5f, 0.2f) : Color.white);
            if (!silent && anim != null && Random.value < 0.35f) anim.SetTrigger("Hit");
            if (hp <= 0) Die(isHead);
        }

        Coroutine flashCo;

        void Flash(Color c)
        {
            if (flashCo != null) StopCoroutine(flashCo);
            flashCo = StartCoroutine(FlashRoutine(c));
        }

        IEnumerator FlashRoutine(Color c)
        {
            SetTint(c);
            yield return new WaitForSeconds(0.07f);
            flashCo = null;
            RefreshTint();
        }

        /// <summary>按当前状态刷新染色：冰冻蓝 / 灼烧橙 / 正常（清除覆盖，还原模型本色）。</summary>
        void RefreshTint()
        {
            if (flashCo != null) return;   // 闪白期间不打扰
            if (slowTimer > 0) SetTint(new Color(0.65f, 0.88f, 1f));
            else if (burnTimer > 0) SetTint(new Color(1f, 0.75f, 0.45f));
            else ClearTint();
        }

        void SetTint(Color c)
        {
            if (rends == null) return;
            mpb.SetColor("_Color", c);
            foreach (var r in rends) if (r != null) r.SetPropertyBlock(mpb);
        }

        void ClearTint()
        {
            if (rends == null) return;
            foreach (var r in rends) if (r != null) r.SetPropertyBlock(null);
        }

        public void ApplyBurn(float time)
        {
            burnTimer = Mathf.Max(burnTimer, time);
            RefreshTint();
            Effects.AttachFlame(transform, burnTimer);
        }
        public void ApplySlow(float factor, float time) { slowTimer = Mathf.Max(slowTimer, time); RefreshTint(); }
        public void ApplyStun(float time) { if (!Dead) { stunTimer = Mathf.Max(stunTimer, time); AudioManager.I.PlayAt("stun", transform.position); } }

        /// <summary>爆炸掀飞。</summary>
        public void Launch(Vector3 force)
        {
            if (Dead) return;
            ApplyDamage(40f, false, transform.position + Vector3.up, true);
            if (!Dead) StartCoroutine(TumbleRoutine(force, false));
        }

        void Die(bool headshot)
        {
            Dead = true;
            int gain = def.score + (headshot ? 5 : 0);
            gm.OnZombieDied(this, gain);
            // 击杀反馈：爆浆 + 死亡闪光 + 得分飘字（爆头额外提示）
            Effects.GooBurst(transform.position + Vector3.up * 1.1f, 2.4f, new Color(0.3f, 0.75f, 0.2f));
            Effects.GooBurst(transform.position + Vector3.up * 0.5f, 1.4f, new Color(0.5f, 0.85f, 0.3f));
            Effects.DeathFlash(transform.position);
            DamageText.Spawn(transform.position + Vector3.up * 2.1f, "+" + gain, new Color(1f, 0.9f, 0.3f), 1.5f);
            if (headshot)
                Effects.HeadshotPop(transform.position + Vector3.up * 1.66f * def.scale);
            AudioManager.I.PlayAt("zombie_die", transform.position, 1f);
            // 帽子道具飞出去
            if (propT != null) StartCoroutine(PropFly(propT));
            if (anim != null)
            {
                // 骨骼动画版：播 Death 动画 → 倒地后沉入地面
                anim.SetTrigger("Die");
                foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
                StartCoroutine(SinkRoutine(1.5f));
            }
            else
                StartCoroutine(TumbleRoutine(new Vector3(Random.Range(-1f, 1f), Random.Range(3.5f, 5.5f), Random.Range(2f, 4f)), true));
        }

        /// <summary>骨骼僵尸死亡收尾：等动画倒地 → 下沉消失。</summary>
        IEnumerator SinkRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            float t = 0;
            while (t < 0.9f)
            {
                t += Time.deltaTime;
                transform.position += Vector3.down * Time.deltaTime * 1.3f;
                yield return null;
            }
            Destroy(gameObject);
        }

        IEnumerator PropFly(Transform prop)
        {
            prop.SetParent(null);
            Vector3 v = new Vector3(Random.Range(-2f, 2f), 6f, Random.Range(-1f, 3f));
            float av = Random.Range(300f, 720f);
            float t = 0;
            while (t < 1.6f && prop != null)
            {
                t += Time.deltaTime;
                v.y -= 14f * Time.deltaTime;
                prop.position += v * Time.deltaTime;
                prop.Rotate(av * Time.deltaTime, 0, av * 0.6f * Time.deltaTime);
                if (prop.position.y < 0.05f) { v.y = Mathf.Abs(v.y) * 0.4f; prop.position = new Vector3(prop.position.x, 0.05f, prop.position.z); }
                yield return null;
            }
            if (prop != null) Destroy(prop.gameObject);
        }

        IEnumerator TumbleRoutine(Vector3 v, bool fatal)
        {
            var cols = GetComponentsInChildren<Collider>();
            if (fatal) foreach (var c in cols) c.enabled = false;
            float av = Random.Range(180f, 420f) * (Random.value > 0.5f ? 1 : -1);
            float t = 0, dur = fatal ? 1.4f : 0.9f;
            while (t < dur)
            {
                t += Time.deltaTime;
                v.y -= 12f * Time.deltaTime;
                var p = transform.position + v * Time.deltaTime;
                if (p.y < 0f) { p.y = 0f; v.y = Mathf.Abs(v.y) * 0.3f; v.x *= 0.6f; v.z *= 0.6f; }
                // 被炸飞也不得越过攻击线（在栅栏处弹回）
                if (gm != null && p.z < gm.attackZ) { p.z = gm.attackZ; v.z = Mathf.Abs(v.z) * 0.4f; }
                transform.position = p;
                transform.Rotate(av * Time.deltaTime, 0, av * 0.3f * Time.deltaTime, Space.World);
                yield return null;
            }
            if (fatal)
            {
                // 沉入地面消失
                t = 0;
                while (t < 0.8f)
                {
                    t += Time.deltaTime;
                    transform.position += Vector3.down * Time.deltaTime * 1.2f;
                    yield return null;
                }
                Destroy(gameObject);
            }
            else
            {
                transform.rotation = Quaternion.Euler(0, 180f, 0);
            }
        }

        void OnDestroy()
        {
            if (gm != null && !Dead) gm.OnZombieRemoved(this);
        }

        public float HpRatio { get { return hpMax <= 0 ? 0 : hp / hpMax; } }
        public bool IsAttacking { get { return attacking && !Dead; } }
    }
}
