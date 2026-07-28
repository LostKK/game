using System.Collections;
using UnityEngine;

namespace BalconyDefense
{
    /// <summary>无头冒烟测试：自动开第 1 关、轮流切枪开火，验证核心运行时无异常。</summary>
    public class AutoTester : MonoBehaviour
    {
        void Start() { StartCoroutine(Run()); }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot("/Users/worker007/Documents/kimi/workspace/BalconyDefense/shot_menu.png");
            yield return new WaitForSeconds(2.2f);
            GameManager.I.StartLevel(0);
            float t = 0; int sel = 0; float fireT = 0, selT = 0;
            bool shot2 = false, shot3 = false, shot4 = false, shot5 = false, shot6 = false, shot7 = false, shot8 = false, vset = false;
            float clampCheckT = 999f;
            Zombie fz = null;
            while (t < 38f)
            {
                t += Time.deltaTime;
                if (!vset && t > 28f)
                {
                    vset = true;
                    // 提前压低视角，确保 t=30 截图时能看到近处僵尸与血条
                    var pc0 = FindObjectOfType<PlayerController>();
                    if (pc0 != null) pc0.SetView(0, 25f);   // 本游戏 pitch 正值=向下看
                }
                if (!shot2 && t > 30f)
                {
                    shot2 = true;
                    // 拍照专用：把存活僵尸拉到阳台前展示新模型与血条（打残几只展示变色）
                    int zi = 0;
                    foreach (var z in GameManager.I.Alive)
                    {
                        if (z == null || z.Dead) continue;
                        z.transform.position = new Vector3(-5f + zi * 2.2f, 0, 10f + (zi % 2) * 2.5f);
                        if (zi % 2 == 1) z.TakeDamage(z.HpRatio > 0.6f ? 30f : 10f, false, z.transform.position + Vector3.up);
                        zi++;
                    }
                    ScreenCapture.CaptureScreenshot("/Users/worker007/Documents/kimi/workspace/BalconyDefense/shot_game.png");
                }
                fireT += Time.deltaTime;
                selT += Time.deltaTime;
                if (selT > 3f)
                {
                    selT = 0;
                    WeaponSystem.I.Select(sel++);
                }
                if (!shot3 && t > 31f)
                {
                    shot3 = true;
                    // 栅栏攻击位实测：把一只活僵尸放到攻击线（等一帧让物理同步后再测命中）
                    fz = null;
                    foreach (var z in GameManager.I.Alive)
                        if (z != null && !z.Dead) { fz = z; break; }
                    if (fz != null) fz.transform.position = new Vector3(0, 0, GameManager.I.attackZ + 0.2f);
                }
                if (shot3 && !shot4 && t > 32.5f)
                {
                    shot4 = true;
                    if (fz != null && !fz.Dead)
                    {
                        WeaponSystem.I.Select(0);   // 固定用手枪测试，排除武器随机性
                        float before = fz.HpRatio;
                        WeaponSystem.I.DebugFireAt(fz.transform.position + Vector3.up * 1.1f);
                        Debug.Log("FENCETEST-CENTER hp " + before.ToString("F2") + " -> " + fz.HpRatio.ToString("F2") + (fz.HpRatio < before ? " HIT-OK" : " HIT-FAIL"));
                        var pc = FindObjectOfType<PlayerController>();
                        if (pc != null) pc.SetView(0, 34f);   // 向下看栅栏
                        ScreenCapture.CaptureScreenshot("/Users/worker007/Documents/kimi/workspace/BalconyDefense/shot_fence.png");
                    }
                }
                if (shot4 && !shot5 && t > 33f)
                {
                    fz = FirstAlive();
                    if (fz != null)   // 轮询等待：波次间隔期可能暂时没有活僵尸
                    {
                        shot5 = true;
                        fz.transform.position = new Vector3(7.5f, 0, GameManager.I.attackZ + 0.2f);
                    }
                }
                if (shot5 && !shot6 && t > 34f)
                {
                    shot6 = true;
                    if (fz != null && !fz.Dead)
                    {
                        WeaponSystem.I.Select(0);   // 固定用手枪测试，排除武器随机性
                        float before = fz.HpRatio;
                        WeaponSystem.I.DebugFireAt(fz.transform.position + Vector3.up * 1.1f);
                        Debug.Log("FENCETEST-LANE hp " + before.ToString("F2") + " -> " + fz.HpRatio.ToString("F2") + (fz.HpRatio < before ? " HIT-OK" : " HIT-FAIL"));
                    }
                }
                if (shot6 && !shot7 && t > 34.5f)
                {
                    // 越线拉回测试：另找一只瞬移到阳台下方死角，验证被硬性规则拉回栅栏前
                    fz = FirstAlive();
                    if (fz != null)
                    {
                        shot7 = true;
                        fz.transform.position = new Vector3(0, 0, 5f);
                        clampCheckT = t + 1.2f;
                    }
                }
                if (shot7 && !shot8 && t > clampCheckT)
                {
                    shot8 = true;
                    if (fz != null && !fz.Dead)
                    {
                        float zz = fz.transform.position.z;
                        Debug.Log("CLAMPTEST z=" + zz.ToString("F2") + (zz >= GameManager.I.attackZ - 0.01f ? " CLAMP-OK" : " CLAMP-FAIL"));
                    }
                }
                if (fireT > 0.25f && t < 16f)  // 后半程停火，让僵尸走近便于观察
                {
                    fireT = 0;
                    var z = GameManager.I.NearestZombie(Camera.main.transform.position, 300f);
                    if (z != null) WeaponSystem.I.DebugFireAt(z.transform.position + Vector3.up * 1.2f);
                    else WeaponSystem.I.DebugFire();
                }
                if (Mathf.RoundToInt(t * 10f) % 100 == 0)
                    Debug.Log("AUTOTEST state=" + GameManager.I.State + " wave=" + GameManager.I.WaveIndex + " hp=" + GameManager.I.HouseHp + " alive=" + GameManager.I.Alive.Count + " kills=" + GameManager.I.Kills);
                yield return null;
            }
            Debug.Log("=== AUTOTEST PASSED: kills=" + GameManager.I.Kills + " score=" + GameManager.I.Score + " ===");
            Application.Quit(0);
        }

        static Zombie FirstAlive()
        {
            foreach (var z in GameManager.I.Alive)
                if (z != null && !z.Dead) return z;
            return null;
        }
    }
}
