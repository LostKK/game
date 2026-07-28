using UnityEngine;

namespace BalconyDefense
{
    /// <summary>第一人称视模型动画：呼吸摆动、行走晃动、开火后坐、换弹下沉、加特林枪管旋转。</summary>
    public class WeaponViewModel : MonoBehaviour
    {
        WeaponDef def;
        Transform muzzle;
        Transform barrels;       // 加特林 "Barrels"
        Vector3 basePos;
        float kickBack, bobT, reloadDip, spin, drawT;
        bool hidden;

        public Transform Muzzle { get { return muzzle == null ? transform : muzzle; } }

        public void Init(WeaponDef d)
        {
            def = d;
            muzzle = transform.Find("Muzzle");
            barrels = transform.Find("Barrels");
            basePos = transform.localPosition;
        }

        public void OnDraw() { drawT = 0.25f; kickBack = 0; reloadDip = 0; }
        public void OnFire(float recoil) { kickBack = Mathf.Min(0.16f, kickBack + recoil * 0.06f); }
        public void OnReload(float time) { reloadDip = 1f; }
        public void SetSpin(float s) { spin = s; }
        public void SetHidden(bool h) { if (hidden == h) return; hidden = h; foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = !h; }

        void Update()
        {
            float dt = Time.deltaTime;
            // 呼吸/移动摆动
            bobT += dt * 2.1f;
            Vector3 bob = new Vector3(Mathf.Sin(bobT) * 0.006f, Mathf.Sin(bobT * 2f) * 0.008f, 0);
            // 鼠标惯性摆动
            float mx = Input.GetAxis("Mouse X"), my = Input.GetAxis("Mouse Y");
            sway = Vector2.Lerp(sway, new Vector2(-mx, -my) * 0.01f, dt * 8f);
            // 后坐回复
            kickBack = Mathf.Lerp(kickBack, 0, dt * 9f);
            // 换弹下沉
            reloadDip = Mathf.Max(0, reloadDip - dt * 1.2f);
            float dip = reloadDip > 0 ? Mathf.Sin(Mathf.Clamp01(reloadDip) * Mathf.PI) * 0.22f : 0;
            // 抽出动画
            drawT = Mathf.Max(0, drawT - dt);
            float drawDip = drawT > 0 ? drawT * 1.6f : 0;

            transform.localPosition = basePos + bob + new Vector3(sway.x, sway.y - dip - drawDip, kickBack);
            transform.localRotation = Quaternion.Euler(kickBack * 55f - dip * 60f, sway.x * 30f, sway.x * 20f);

            if (barrels != null && spin > 0.01f)
                barrels.Rotate(0, 0, spin * 1500f * dt, Space.Self);
        }

        Vector2 sway;
    }
}
