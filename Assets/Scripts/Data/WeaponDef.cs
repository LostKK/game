using UnityEngine;

namespace BalconyDefense
{
    public enum FireMode { Hitscan, Spread, Projectile, Flame, Beam }

    /// <summary>标准化武器数据定义（数据驱动，AssetBuilder 按此目录生成模型预制体）。</summary>
    [System.Serializable]
    public class WeaponDef
    {
        public string id;
        public string displayName;
        public FireMode mode;
        public bool auto = true;
        public float damage = 20f;
        public float fireInterval = 0.12f;   // 每发间隔（秒）
        public float spreadDeg = 1.2f;
        public float range = 120f;
        public int pellets = 1;              // 霰弹用
        public int magSize = 30;
        public int reserveMax = 210;
        public float reloadTime = 1.6f;
        public float recoil = 0.6f;          // 视觉后坐
        public float kick = 0.15f;           // 视角上抬（度）
        public float shake = 0.05f;          // 屏幕震动强度
        public float spinUp = 0f;            // 加特林预热（秒）
        public float projSpeed = 0f;         // 投射物速度
        public float aoe = 0f;               // 爆炸半径
        public float dps = 0f;               // 喷火器持续伤害
        public float burnTime = 0f;          // 点燃时长
        public float slowFactor = 0f;        // 冰冻减速比
        public float slowTime = 0f;
        public float stunChance = 0f;        // 手机闪光眩晕概率
        public float zoomFov = 0f;           // 狙击开镜
        public Color tracerColor = new Color(1f, 0.85f, 0.3f);
        public string sfxShot = "shot_pistol";
        public int unlockLevel = 1;          // 第几关解锁

        public static WeaponDef[] Catalog()
        {
            return new WeaponDef[]
            {
                new WeaponDef{ id="pistol", displayName="玩具手枪", mode=FireMode.Hitscan, auto=false,
                    damage=36, fireInterval=0.24f, spreadDeg=0.8f, magSize=12, reserveMax=999,
                    reloadTime=1.1f, recoil=0.7f, kick=0.9f, shake=0.1f, sfxShot="shot_pistol", unlockLevel=1,
                    tracerColor=new Color(1f,0.9f,0.4f)},
                new WeaponDef{ id="phone", displayName="自拍手机", mode=FireMode.Hitscan, auto=false,
                    damage=22, fireInterval=0.5f, spreadDeg=0.5f, magSize=8, reserveMax=64,
                    reloadTime=1.4f, recoil=0.5f, kick=0.5f, shake=0.07f, stunChance=0.45f,
                    sfxShot="shot_phone", unlockLevel=1, tracerColor=new Color(0.9f,0.95f,1f)},
                new WeaponDef{ id="smg", displayName="豌豆冲锋枪", mode=FireMode.Hitscan, auto=true,
                    damage=20, fireInterval=0.085f, spreadDeg=2.2f, magSize=36, reserveMax=288,
                    reloadTime=1.5f, recoil=0.5f, kick=0.55f, shake=0.09f, sfxShot="shot_smg", unlockLevel=1,
                    tracerColor=new Color(0.6f,1f,0.4f)},
                new WeaponDef{ id="rifle", displayName="胡萝卜步枪", mode=FireMode.Hitscan, auto=true,
                    damage=34, fireInterval=0.13f, spreadDeg=1.1f, magSize=30, reserveMax=240,
                    reloadTime=1.7f, recoil=0.75f, kick=0.85f, shake=0.12f, sfxShot="shot_rifle", unlockLevel=2,
                    tracerColor=new Color(1f,0.7f,0.25f)},
                new WeaponDef{ id="shotgun", displayName="蘑菇霰弹枪", mode=FireMode.Spread, auto=false,
                    damage=16, pellets=9, fireInterval=0.8f, spreadDeg=6.5f, range=55f, magSize=6, reserveMax=48,
                    reloadTime=2.2f, recoil=1.8f, kick=2.4f, shake=0.3f, sfxShot="shot_shotgun", unlockLevel=2,
                    tracerColor=new Color(1f,0.6f,0.5f)},
                new WeaponDef{ id="lmg", displayName="向日葵机枪", mode=FireMode.Hitscan, auto=true,
                    damage=28, fireInterval=0.1f, spreadDeg=2.6f, magSize=80, reserveMax=320,
                    reloadTime=2.8f, recoil=0.9f, kick=0.75f, shake=0.14f, sfxShot="shot_lmg", unlockLevel=3,
                    tracerColor=new Color(1f,0.95f,0.3f)},
                new WeaponDef{ id="sniper", displayName="玉米狙击炮", mode=FireMode.Hitscan, auto=false,
                    damage=220, fireInterval=1.3f, spreadDeg=0.05f, range=300f, magSize=5, reserveMax=35,
                    reloadTime=2.4f, recoil=2.8f, kick=3.4f, shake=0.4f, zoomFov=22f, sfxShot="shot_sniper",
                    unlockLevel=3, tracerColor=new Color(0.5f,0.9f,1f)},
                new WeaponDef{ id="minigun", displayName="坚果加特林", mode=FireMode.Hitscan, auto=true,
                    damage=18, fireInterval=0.05f, spreadDeg=3.2f, magSize=200, reserveMax=600,
                    reloadTime=3.4f, recoil=0.6f, kick=0.45f, shake=0.16f, spinUp=0.9f, sfxShot="shot_minigun",
                    unlockLevel=4, tracerColor=new Color(1f,0.5f,0.2f)},
                new WeaponDef{ id="flamer", displayName="辣椒喷火器", mode=FireMode.Flame, auto=true,
                    dps=75, burnTime=2.5f, range=18f, magSize=100, reserveMax=400, reloadTime=2.4f,
                    fireInterval=0.05f, recoil=0.25f, kick=0.15f, shake=0.08f, sfxShot="shot_flame",
                    unlockLevel=4, tracerColor=new Color(1f,0.45f,0.1f)},
                new WeaponDef{ id="freezer", displayName="寒冰射线枪", mode=FireMode.Beam, auto=true,
                    damage=14, fireInterval=0.09f, spreadDeg=0.4f, magSize=60, reserveMax=300,
                    reloadTime=1.9f, recoil=0.25f, kick=0.22f, shake=0.06f, slowFactor=0.45f, slowTime=1.6f,
                    sfxShot="shot_freeze", unlockLevel=5, tracerColor=new Color(0.4f,0.85f,1f)},
                new WeaponDef{ id="grenade", displayName="樱桃榴弹炮", mode=FireMode.Projectile, auto=false,
                    damage=130, aoe=6.5f, projSpeed=26f, fireInterval=0.9f, magSize=4, reserveMax=24,
                    reloadTime=2.6f, recoil=2.0f, kick=2.6f, shake=0.35f, sfxShot="shot_grenade",
                    unlockLevel=5, tracerColor=new Color(1f,0.3f,0.3f)},
                new WeaponDef{ id="laser", displayName="星星激光枪", mode=FireMode.Beam, auto=true,
                    damage=42, fireInterval=0.14f, spreadDeg=0.1f, range=200f, magSize=40, reserveMax=200,
                    reloadTime=2.0f, recoil=0.55f, kick=0.5f, shake=0.09f, sfxShot="shot_laser",
                    unlockLevel=5, tracerColor=new Color(1f,0.3f,0.9f)},
                new WeaponDef{ id="vulcan", displayName="火神加特林", mode=FireMode.Hitscan, auto=true,
                    damage=46, fireInterval=0.045f, spreadDeg=2.6f, magSize=300, reserveMax=900,
                    reloadTime=4.2f, recoil=0.8f, kick=0.55f, shake=0.2f, spinUp=1.1f, aoe=2.2f,
                    sfxShot="shot_vulcan", unlockLevel=6, tracerColor=new Color(1f,0.35f,0.1f)},
            };
        }
    }
}
