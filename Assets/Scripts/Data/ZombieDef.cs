using UnityEngine;

namespace BalconyDefense
{
    /// <summary>僵尸类型数据（AssetBuilder 按此目录程序化建模）。</summary>
    [System.Serializable]
    public class ZombieDef
    {
        public string id;
        public string displayName;
        public float hp = 100f;
        public float speed = 1.6f;      // 米/秒
        public float dps = 8f;          // 对护栏秒伤
        public int score = 10;
        public float scale = 1f;
        public Color skin = new Color(0.45f, 0.72f, 0.35f);
        public string prop = "";        // cone / bucket / paper / tutu / helmet

        public static ZombieDef[] Catalog()
        {
            return new ZombieDef[]
            {
                new ZombieDef{ id="normal", displayName="普通僵尸", hp=100, speed=1.2f, dps=8, score=10 },
                new ZombieDef{ id="cone", displayName="路障僵尸", hp=240, speed=1.05f, dps=10, score=25, prop="cone" },
                new ZombieDef{ id="bucket", displayName="铁桶僵尸", hp=480, speed=0.9f, dps=14, score=45, prop="bucket" },
                new ZombieDef{ id="runner", displayName="读报快尸", hp=80, speed=2.5f, dps=6, score=20, prop="paper",
                    skin=new Color(0.55f,0.78f,0.4f)},
                new ZombieDef{ id="dancer", displayName="芭蕾僵尸", hp=160, speed=1.5f, dps=10, score=30, prop="tutu",
                    skin=new Color(0.6f,0.8f,0.55f)},
                new ZombieDef{ id="tank", displayName="巨型胖尸", hp=1400, speed=0.6f, dps=30, score=120, scale=1.7f,
                    prop="helmet", skin=new Color(0.38f,0.62f,0.3f)},
            };
        }

        public static ZombieDef Get(string id)
        {
            foreach (var d in Catalog()) if (d.id == id) return d;
            return Catalog()[0];
        }
    }
}
