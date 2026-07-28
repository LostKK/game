using System.Collections.Generic;
using UnityEngine;

namespace BalconyDefense
{
    [System.Serializable]
    public class WaveEntry { public string zombieId; public int count; public float interval = 1.4f; }

    [System.Serializable]
    public class WaveDef { public List<WaveEntry> entries = new List<WaveEntry>(); public float restAfter = 6f; }

    [System.Serializable]
    public class LevelDef
    {
        public string name;
        public string intro;
        public float hpScale = 1f;
        public float speedScale = 1f;
        public int houseHp = 100;
        public List<WaveDef> waves = new List<WaveDef>();
    }

    /// <summary>后院保卫战：单关卡 7 波，难度循序渐进；武器按波次逐步解锁。</summary>
    public static class ChapterData
    {
        public static LevelDef[] Build()
        {
            return new LevelDef[]
            {
                new LevelDef{ name="后院保卫战", houseHp=150, hpScale=1.1f, speedScale=1.0f,
                    intro="僵尸大军来串门了！守住二楼阳台，新武器会随波次陆续送到。",
                    waves={
                        W(E("normal",5,2.0f)),                                              // 1 热身
                        W(E("normal",7,1.6f), E("cone",3,2.2f)),                            // 2 路障登场
                        W(E("cone",5,1.8f), E("runner",4,1.2f)),                            // 3 快尸突袭
                        W(E("bucket",4,2.2f), E("runner",5,1.0f), E("normal",6,1.4f)),      // 4 铁桶阵
                        W(E("dancer",5,1.4f), E("bucket",5,1.8f), E("cone",5,1.4f)),        // 5 广场舞之乱
                        W(E("bucket",6,1.5f), E("dancer",6,1.0f), E("runner",6,0.9f), E("tank",1,6f)),   // 6 重装推进
                        W(E("normal",12,0.8f), E("cone",8,1.1f), E("bucket",8,1.3f), E("dancer",8,0.9f), E("tank",2,9f)),   // 7 最终决战
                    } },
            };
        }

        static WaveDef W(params WaveEntry[] es) { var w = new WaveDef(); w.entries.AddRange(es); return w; }
        static WaveEntry E(string id, int n, float iv) { return new WaveEntry{ zombieId=id, count=n, interval=iv }; }
    }
}
