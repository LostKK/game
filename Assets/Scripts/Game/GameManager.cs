using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BalconyDefense
{
    public enum GameState { Menu, Playing, Paused, LevelComplete, GameOver, ChapterComplete }

    /// <summary>章节流程、波次生成、房屋生命、计分与武器解锁的中枢。</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Header("战场边界")]
        public float spawnZ = 58f;
        public float attackZ = 9f;
        public float laneHalfWidth = 7.5f;

        public GameState State { get; private set; } = GameState.Menu;
        public LevelDef[] Chapter { get; private set; }
        public int LevelIndex { get; private set; }
        public int HouseHp { get; private set; }
        public int HouseHpMax { get; private set; }
        public int Score { get; private set; }
        public int Kills { get; private set; }
        public int WaveIndex { get; private set; } = -1;
        public int WaveCount { get { return CurrentLevel == null ? 0 : CurrentLevel.waves.Count; } }
        public LevelDef CurrentLevel { get { return Chapter == null || LevelIndex >= Chapter.Length ? null : Chapter[LevelIndex]; } }
        public bool WaveInProgress { get; private set; }
        public float HpScale { get { return CurrentLevel == null ? 1f : CurrentLevel.hpScale; } }
        public float SpeedScale { get { return CurrentLevel == null ? 1f : CurrentLevel.speedScale; } }

        readonly List<Zombie> alive = new List<Zombie>();
        Coroutine waveRoutine;
        GameObject[] zombiePrefabs; // 与 ZombieDef.Catalog 顺序一致
        int highestUnlocked;        // 已解锁到的关卡数（内存内，单章节流程）

        void Awake()
        {
            I = this;
            Chapter = ChapterData.Build();
            zombiePrefabs = new GameObject[ZombieDef.Catalog().Length];
            var defs = ZombieDef.Catalog();
            for (int i = 0; i < defs.Length; i++)
                zombiePrefabs[i] = Resources.Load<GameObject>("Prefabs/Zombies/" + defs[i].id);
            highestUnlocked = PlayerPrefs.GetInt("bd_unlocked", 1);
        }

        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // 冒烟测试机器人仅在开发版/编辑器中响应 -bdautotest 启动参数
            if (System.Environment.CommandLine.Contains("-bdautotest") || System.Environment.CommandLine.Contains("-bdqa"))
                gameObject.AddComponent<AutoTester>();
#endif
        }

        public int HighestUnlocked { get { return highestUnlocked; } }

        // ---------- 流程 ----------
        public void StartLevel(int index)
        {
            LevelIndex = Mathf.Clamp(index, 0, Chapter.Length - 1);
            HouseHpMax = CurrentLevel.houseHp;
            HouseHp = HouseHpMax;
            Score = 0; Kills = 0; WaveIndex = -1; WaveInProgress = false;
            ClearField();
            State = GameState.Playing;
            UIManager.I.ShowHUD();
            UIManager.I.SetHp(1f);
            UIManager.I.SetScore(0, 0);
            WeaponSystem.I.OnLevelStart(999);   // 测试版本：开局解锁全部武器
            waveRoutine = StartCoroutine(RunLevel());
        }

        IEnumerator RunLevel()
        {
            UIManager.I.ShowBanner(CurrentLevel.name + "\n" + CurrentLevel.intro, 3.2f);
            yield return new WaitForSeconds(3.4f);
            for (WaveIndex = 0; WaveIndex < CurrentLevel.waves.Count; WaveIndex++)
            {
                WaveInProgress = true;
                var wave = CurrentLevel.waves[WaveIndex];
                UIManager.I.SetWave(WaveIndex + 1, WaveCount);
                UIManager.I.ShowBanner("第 " + (WaveIndex + 1) + " / " + WaveCount + " 波", 1.6f);
                // 按波次解锁新武器
                string newWeapons = WeaponSystem.I.UnlockTier(WaveIndex + 1);
                if (newWeapons != null)
                {
                    yield return new WaitForSeconds(1.8f);
                    UIManager.I.ShowBanner("新武器解锁：" + newWeapons, 2.4f);
                    AudioManager.I.Play("level_win", 0.6f);
                    yield return new WaitForSeconds(2.6f);
                }
                AudioManager.I.Play("wave_start");
                // 生成
                foreach (var e in wave.entries)
                    for (int i = 0; i < e.count; i++)
                    {
                        SpawnZombie(e.zombieId);
                        yield return new WaitForSeconds(e.interval * Random.Range(0.7f, 1.3f));
                    }
                // 等待清空
                while (alive.Count > 0) yield return new WaitForSeconds(0.4f);
                WaveInProgress = false;
                if (WaveIndex < WaveCount - 1)
                {
                    UIManager.I.ShowBanner("波次清空！补充弹药…", 2f);
                    WeaponSystem.I.RefillReserve(0.5f);
                    yield return new WaitForSeconds(wave.restAfter);
                }
            }
            LevelComplete();
        }

        void LevelComplete()
        {
            State = GameState.LevelComplete;
            highestUnlocked = Mathf.Max(highestUnlocked, Mathf.Min(LevelIndex + 2, Chapter.Length));
            PlayerPrefs.SetInt("bd_unlocked", highestUnlocked);
            float hpRatio = (float)HouseHp / HouseHpMax;
            int stars = hpRatio > 0.8f ? 3 : hpRatio > 0.45f ? 2 : 1;
            AudioManager.I.Play("level_win");
            bool last = LevelIndex >= Chapter.Length - 1;
            if (last) State = GameState.ChapterComplete;
            UIManager.I.ShowLevelComplete(stars, Score, Kills, last);
        }

        public void NextLevel()
        {
            if (LevelIndex + 1 < Chapter.Length) StartLevel(LevelIndex + 1);
            else ToMenu();
        }

        public void RetryLevel() { StartLevel(LevelIndex); }

        public void ToMenu()
        {
            State = GameState.Menu;
            ClearField();
            if (waveRoutine != null) StopCoroutine(waveRoutine);
            Time.timeScale = 1f;
            UIManager.I.ShowMenu();
        }

        public void Pause(bool p)
        {
            if (State != GameState.Playing && State != GameState.Paused) return;
            State = p ? GameState.Paused : GameState.Playing;
            Time.timeScale = p ? 0f : 1f;
            UIManager.I.SetPauseVisible(p);
        }

        // ---------- 战场 ----------
        /// <summary>QA 拍照：血量拉满防失守，并可清空场上僵尸。</summary>
        public void DebugGodMode()
        {
            HouseHp = HouseHpMax = 999999;
            var copy = new List<Zombie>(alive);
            foreach (var z in copy) if (z != null) Destroy(z.gameObject);
            alive.Clear();
        }

        /// <summary>QA 拍照：在指定位置生成指定类型僵尸。</summary>
        public Zombie DebugSpawnAt(string id, Vector3 pos)
        {
            int idx = 0; var defs = ZombieDef.Catalog();
            for (int i = 0; i < defs.Length; i++) if (defs[i].id == id) idx = i;
            var prefab = zombiePrefabs[idx];
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, Quaternion.Euler(0, 180f, 0));
            var z = go.GetComponent<Zombie>();
            z.Init(defs[idx], this);
            alive.Add(z);
            return z;
        }

        void SpawnZombie(string id)
        {
            int idx = 0; var defs = ZombieDef.Catalog();
            for (int i = 0; i < defs.Length; i++) if (defs[i].id == id) idx = i;
            var prefab = zombiePrefabs[idx];
            if (prefab == null) { Debug.LogError("缺少僵尸预制体: " + id); return; }
            float lane = Mathf.Round(Random.Range(-2f, 2f)) * 3.2f + Random.Range(-0.9f, 0.9f);
            lane = Mathf.Clamp(lane, -laneHalfWidth, laneHalfWidth);
            var go = Instantiate(prefab, new Vector3(lane, 0f, spawnZ + Random.Range(-2f, 4f)), Quaternion.Euler(0, 180f, 0));
            var z = go.GetComponent<Zombie>();
            z.Init(defs[idx], this);
            alive.Add(z);
        }

        public void OnZombieDied(Zombie z, int score)
        {
            alive.Remove(z);
            Kills++; Score += score;
            UIManager.I.SetScore(Score, Kills);
        }

        public void OnZombieRemoved(Zombie z) { alive.Remove(z); }

        public void DamageHouse(int dmg)
        {
            if (State != GameState.Playing) return;
            HouseHp = Mathf.Max(0, HouseHp - dmg);
            UIManager.I.SetHp((float)HouseHp / HouseHpMax);
            CameraShake.I.Add(0.25f);
            AudioManager.I.Play("house_hit");
            if (HouseHp <= 0) GameOver();
        }

        void GameOver()
        {
            State = GameState.GameOver;
            if (waveRoutine != null) StopCoroutine(waveRoutine);
            AudioManager.I.Play("level_lose");
            UIManager.I.ShowGameOver(Score, WaveIndex + 1, WaveCount);
        }

        void ClearField()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
                if (alive[i] != null) Destroy(alive[i].gameObject);
            alive.Clear();
        }

        public Zombie NearestZombie(Vector3 pos, float maxDist)
        {
            Zombie best = null; float bd = maxDist;
            foreach (var z in alive)
            {
                if (z == null || z.Dead) continue;
                float d = Vector3.Distance(pos, z.transform.position);
                if (d < bd) { bd = d; best = z; }
            }
            return best;
        }

        public List<Zombie> Alive { get { return alive; } }

        /// <summary>是否有僵尸正在啃咬护栏（用于 HUD 红色警报）。</summary>
        public bool AnyAttacking
        {
            get
            {
                foreach (var z in alive)
                    if (z != null && z.IsAttacking) return true;
                return false;
            }
        }
    }
}
