using UnityEngine;

namespace BalconyDefense
{
    /// <summary>榴弹投射物：抛物线飞行，落地/命中爆炸，范围伤害 + 掀飞。</summary>
    public class Projectile : MonoBehaviour
    {
        WeaponDef def;
        Vector3 vel;
        float life = 5f;

        public static void Launch(Vector3 pos, Vector3 dir, WeaponDef d)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Grenade";
            go.transform.localScale = Vector3.one * 0.22f;
            go.transform.position = pos + dir * 0.4f;
            var r = go.GetComponent<Renderer>();
            r.material = new Material(Shader.Find("Standard")) { color = new Color(0.9f, 0.15f, 0.15f) };
            var col = go.GetComponent<SphereCollider>();
            col.isTrigger = true;
            var p = go.AddComponent<Projectile>();
            p.def = d;
            p.vel = dir * d.projSpeed + Vector3.up * 2.5f;
            AudioManager.I.Play("shot_grenade");
        }

        void Update()
        {
            life -= Time.deltaTime;
            vel.y -= 16f * Time.deltaTime;
            Vector3 step = vel * Time.deltaTime;
            // 命中检测
            if (Physics.SphereCast(transform.position, 0.12f, step.normalized, out RaycastHit h, step.magnitude + 0.05f))
            {
                Explode();
                return;
            }
            transform.position += step;
            transform.Rotate(400f * Time.deltaTime, 0, 0);
            if (transform.position.y <= 0.1f || life <= 0) Explode();
        }

        void Explode()
        {
            Effects.Explosion(transform.position, def.aoe);
            CameraShake.I.Add(0.45f);
            AudioManager.I.Play("explosion");
            var gm = GameManager.I;
            if (gm != null)
            {
                var snapshot = gm.Alive.ToArray();
                foreach (var z in snapshot)
                {
                    if (z == null || z.Dead) continue;
                    float dist = Vector3.Distance(transform.position, z.transform.position);
                    if (dist > def.aoe) continue;
                    float fall = 1f - dist / def.aoe;
                    z.TakeDamage(def.damage * (0.4f + 0.6f * fall), false, z.transform.position + Vector3.up);
                    Vector3 dir = (z.transform.position - transform.position).normalized;
                    z.Launch(dir * 3f * fall + Vector3.up * 5f * fall);
                }
            }
            Destroy(gameObject);
        }
    }
}
