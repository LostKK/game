using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BalconyDefense
{
    /// <summary>运行时生成的全套 UI：主菜单（关卡选择）、HUD、暂停、过关/失败结算。</summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager I { get; private set; }

        static readonly Color Cream = new Color(1f, 0.96f, 0.84f);
        static readonly Color Leaf = new Color(0.42f, 0.68f, 0.26f);
        static readonly Color DeepLeaf = new Color(0.2f, 0.42f, 0.12f);
        static readonly Color Wood = new Color(0.55f, 0.4f, 0.28f);
        static readonly Color Ink = new Color(0.22f, 0.18f, 0.12f);

        Font font;
        Canvas canvas;
        // HUD
        GameObject hud, crosshair, hitmarker;
        Text hpText, ammoText, weaponText, waveText, scoreText, bannerText, attackWarn, statsText;
        GameObject weaponBar;
        Image hpFill;
        // Panels
        GameObject menuPanel, pausePanel, completePanel, overPanel;
        Text completeTitle, completeStats, overStats;
        GameObject nextBtn;
        float hitT;

        void Awake()
        {
            I = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildHUD();
            BuildMenu();
            BuildPause();
            BuildComplete();
            BuildGameOver();
            ShowMenu();
        }
        void OnDestroy() { if (I == this) I = null; }

        // ---------- 构建 ----------
        void BuildCanvas()
        {
            var go = new GameObject("[UI]");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            go.AddComponent<GraphicRaycaster>();
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        RectTransform Rt(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        GameObject Obj(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        Text Txt(string name, Transform parent, string content, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = Obj(name, parent);
            var t = go.AddComponent<Text>();
            t.font = font; t.text = content; t.fontSize = size; t.color = color;
            t.alignment = anchor; t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.45f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        Image Img(string name, Transform parent, Color color)
        {
            var go = Obj(name, parent);
            return go.AddComponent<Image>();
        }

        GameObject Btn(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            var go = Obj(name, parent);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var b = go.AddComponent<Button>();
            var cb = b.colors;
            cb.highlightedColor = bg * 1.15f;
            cb.pressedColor = bg * 0.85f;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            b.colors = cb;
            b.onClick.AddListener(onClick);
            b.onClick.AddListener(() => AudioManager.I.Play("click"));
            Rt(go, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var t = Txt("label", go.transform, label, 30, Cream);
            Rt(t.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return go;
        }

        GameObject Panel(string name, Color bg)
        {
            var go = Obj(name, canvas.transform);
            var img = go.AddComponent<Image>();
            img.color = bg;
            Rt(go, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return go;
        }

        // ---------- HUD ----------
        void BuildHUD()
        {
            hud = Obj("HUD", canvas.transform);
            Rt(hud, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 准星（白芯 + 黑描边，任何背景下都清晰）
            crosshair = Obj("Crosshair", hud.transform);
            Rt(crosshair, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56));
            foreach (var (n, p, s) in new[] {
                ("t", new Vector2(0, 15), new Vector2(4, 13)), ("b", new Vector2(0, -15), new Vector2(4, 13)),
                ("l", new Vector2(-15, 0), new Vector2(13, 4)), ("r", new Vector2(15, 0), new Vector2(13, 4)),
                ("dot", Vector2.zero, new Vector2(5, 5)) })
            {
                var sh = Img(n + "_sh", crosshair.transform, new Color(1, 1, 1, 0.85f));
                Rt(sh.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), p, s + new Vector2(3, 3));
                var c = Img(n, crosshair.transform, new Color(0.05f, 0.05f, 0.05f, 0.97f));
                Rt(c.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), p, s);
            }
            // 命中标记
            hitmarker = Obj("Hitmarker", hud.transform);
            Rt(hitmarker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46));
            var hmt = Txt("x", hitmarker.transform, "✕", 44, Color.white);
            Rt(hmt.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hitmarker.SetActive(false);

            // 波次/得分（左上）
            waveText = Txt("Wave", hud.transform, "", 30, Cream, TextAnchor.UpperLeft);
            Rt(waveText.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(600, 50));
            waveText.rectTransform.pivot = new Vector2(0, 1);
            scoreText = Txt("Score", hud.transform, "", 26, new Color(1f, 0.9f, 0.4f), TextAnchor.UpperLeft);
            Rt(scoreText.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -75), new Vector2(600, 40));
            scoreText.rectTransform.pivot = new Vector2(0, 1);

            // 护栏血条（左下）
            var hpBg = Img("HpBg", hud.transform, new Color(0, 0, 0, 0.55f));
            Rt(hpBg.gameObject, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 30), new Vector2(340, 34));
            hpBg.rectTransform.pivot = new Vector2(0, 0.5f);
            hpFill = Img("HpFill", hpBg.transform, Leaf);
            Rt(hpFill.gameObject, Vector2.zero, Vector2.one, new Vector2(3, 0), new Vector2(-6, -6));
            hpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            hpFill.type = Image.Type.Simple;
            hpText = Txt("HpLabel", hpBg.transform, "护栏", 22, Cream, TextAnchor.MiddleLeft);
            Rt(hpText.gameObject, Vector2.zero, Vector2.one, new Vector2(10, 0), Vector2.zero);

            // 弹药（右下）
            ammoText = Txt("Ammo", hud.transform, "", 52, Cream, TextAnchor.LowerRight);
            Rt(ammoText.gameObject, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 62), new Vector2(500, 70));
            ammoText.rectTransform.pivot = new Vector2(1, 0);
            weaponText = Txt("Weapon", hud.transform, "", 28, new Color(1f, 0.9f, 0.5f), TextAnchor.LowerRight);
            Rt(weaponText.gameObject, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 26), new Vector2(500, 40));
            weaponText.rectTransform.pivot = new Vector2(1, 0);

            // 横幅
            bannerText = Txt("Banner", hud.transform, "", 46, Cream);
            Rt(bannerText.gameObject, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1400, 160));
            bannerText.gameObject.SetActive(false);

            // 护栏受攻击红色警报（屏幕中下）
            attackWarn = Txt("AttackWarn", hud.transform, "⚠ 护栏遭到攻击！向下看！", 40, new Color(1f, 0.25f, 0.15f));
            Rt(attackWarn.gameObject, new Vector2(0.5f, 0.28f), new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(1000, 60));
            attackWarn.gameObject.SetActive(false);

            // 当前武器属性面板（右下，弹药上方）
            statsText = Txt("Stats", hud.transform, "", 22, new Color(1f, 1f, 1f, 0.85f), TextAnchor.LowerRight);
            Rt(statsText.gameObject, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 132), new Vector2(560, 30));
            statsText.rectTransform.pivot = new Vector2(1, 0);

            // 武器栏（底部中央，列出全部解锁武器与按键）
            weaponBar = Obj("WeaponBar", hud.transform);
            Rt(weaponBar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(1600, 46));

            var hint = Txt("Hint", hud.transform, "1~9/滚轮 切枪 · R 换弹 · 右键 瞄准(狙击) · Esc 暂停", 20, new Color(1, 1, 1, 0.5f));
            Rt(hint.gameObject, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(1200, 30));
        }

        // ---------- 菜单 ----------
        void BuildMenu()
        {
            menuPanel = Panel("Menu", new Color(0.13f, 0.28f, 0.1f, 0.92f));
            var title = Txt("Title", menuPanel.transform, "阳 台 保 卫 战", 96, new Color(1f, 0.95f, 0.6f));
            Rt(title.gameObject, new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(1200, 130));
            var sub = Txt("Sub", menuPanel.transform, "单关卡 · 七波守卫战  —  植物大战僵尸风第一人称射击", 30, Cream);
            Rt(sub.gameObject, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1400, 50));
            var buildTag = Txt("BuildTag", menuPanel.transform, "build " + Application.version, 16, new Color(1, 1, 1, 0.45f));
            Rt(buildTag.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-160, 14), new Vector2(300, 28));
            var help0 = Txt("Help", menuPanel.transform,
                "鼠标瞄准射击 · 数字键/滚轮切换武器 · R 换弹\n爆头造成双倍伤害！狙击枪右键开镜。击退每一波僵尸，守住二楼阳台！",
                24, new Color(1, 1, 1, 0.8f));
            Rt(help0.gameObject, new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.18f), Vector2.zero, new Vector2(1200, 90));
            RebuildMenuLocks();
        }

        void BuildLevelButtons()
        {
            var chapter = ChapterData.Build();
            int unlockedLv = GameManager.I == null ? 1 : GameManager.I.HighestUnlocked;
            for (int i = 0; i < chapter.Length; i++)
            {
                int idx = i;
                var b = Btn("Lv" + i, menuPanel.transform, chapter[i].name.Replace(" · ", "\n"),
                    new Vector2((i - (chapter.Length - 1) * 0.5f) * 280f, 60), new Vector2(250, 110), Leaf,
                    () => { if (GameManager.I != null) GameManager.I.StartLevel(idx); });
                var t = b.GetComponentInChildren<Text>();
                t.fontSize = 22;
                if (i + 1 > unlockedLv)
                {
                    b.GetComponent<Button>().interactable = false;
                    t.text = "🔒\n" + chapter[i].name;
                }
            }
        }

        void BuildPause()
        {
            pausePanel = Panel("Pause", new Color(0, 0, 0, 0.6f));
            var t = Txt("T", pausePanel.transform, "暂 停", 72, Cream);
            Rt(t.gameObject, new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(600, 100));
            Btn("Resume", pausePanel.transform, "继续战斗", new Vector2(0, 40), new Vector2(320, 70), Leaf, () => GameManager.I.Pause(false));
            Btn("Retry", pausePanel.transform, "重新开始", new Vector2(0, -60), new Vector2(320, 70), Wood, () => { Time.timeScale = 1f; GameManager.I.RetryLevel(); });
            Btn("Menu", pausePanel.transform, "回主菜单", new Vector2(0, -160), new Vector2(320, 70), DeepLeaf, () => GameManager.I.ToMenu());
            pausePanel.SetActive(false);
        }

        void BuildComplete()
        {
            completePanel = Panel("Complete", new Color(0.1f, 0.25f, 0.08f, 0.9f));
            completeTitle = Txt("T", completePanel.transform, "", 72, new Color(1f, 0.95f, 0.55f));
            Rt(completeTitle.gameObject, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1400, 100));
            completeStats = Txt("S", completePanel.transform, "", 34, Cream);
            Rt(completeStats.gameObject, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1000, 120));
            nextBtn = Btn("Next", completePanel.transform, "下一关 ▶", new Vector2(-180, -40), new Vector2(300, 76), Leaf, () => GameManager.I.NextLevel());
            Btn("Retry", completePanel.transform, "重打本关", new Vector2(180, -40), new Vector2(300, 76), Wood, () => GameManager.I.RetryLevel());
            Btn("Menu", completePanel.transform, "回主菜单", new Vector2(0, -150), new Vector2(300, 70), DeepLeaf, () => GameManager.I.ToMenu());
            completePanel.SetActive(false);
        }

        void BuildGameOver()
        {
            overPanel = Panel("GameOver", new Color(0.3f, 0.08f, 0.06f, 0.9f));
            var t = Txt("T", overPanel.transform, "阳台失守了…", 80, new Color(1f, 0.5f, 0.4f));
            Rt(t.gameObject, new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(900, 110));
            overStats = Txt("S", overPanel.transform, "", 32, Cream);
            Rt(overStats.gameObject, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(900, 80));
            Btn("Retry", overPanel.transform, "再守一次！", new Vector2(-170, -20), new Vector2(300, 76), Leaf, () => GameManager.I.RetryLevel());
            Btn("Menu", overPanel.transform, "回主菜单", new Vector2(170, -20), new Vector2(300, 76), DeepLeaf, () => GameManager.I.ToMenu());
            overPanel.SetActive(false);
        }

        // ---------- 接口 ----------
        void HideAll()
        {
            menuPanel.SetActive(false); pausePanel.SetActive(false);
            completePanel.SetActive(false); overPanel.SetActive(false);
            hud.SetActive(false);
        }

        public void ShowMenu() { HideAll(); menuPanel.SetActive(true); RebuildMenuLocks(); }
        public void ShowHUD() { HideAll(); hud.SetActive(true); }

        void RebuildMenuLocks()
        {
            // 重建关卡按钮以刷新锁定状态
            foreach (Transform c in menuPanel.transform) if (c.name.StartsWith("Lv")) Destroy(c.gameObject);
            BuildLevelButtons();
        }

        public void SetPauseVisible(bool v) { pausePanel.SetActive(v); }

        public void ShowLevelComplete(int stars, int score, int kills, bool chapterDone)
        {
            HideAll();
            completePanel.SetActive(true);
            completeTitle.text = chapterDone ? "🎉 第一章通关！🎉" : "关卡完成！\n" + new string('★', stars) + new string('☆', 3 - stars);
            completeStats.text = "得分 " + score + " · 击杀 " + kills + (chapterDone ? "\n后院恢复了宁静，感谢你的守护！" : "");
            nextBtn.SetActive(!chapterDone);
        }

        public void ShowGameOver(int score, int wave, int waveCount)
        {
            HideAll();
            overPanel.SetActive(true);
            overStats.text = "坚持到第 " + wave + " / " + waveCount + " 波 · 得分 " + score;
        }

        public void SetHp(float ratio)
        {
            hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);
            hpFill.color = ratio > 0.5f ? Leaf : (ratio > 0.25f ? new Color(1f, 0.7f, 0.2f) : new Color(0.9f, 0.25f, 0.15f));
        }

        public void SetScore(int score, int kills) { scoreText.text = "得分 " + score + "   击杀 " + kills; }
        public void SetWave(int w, int total) { waveText.text = "第 " + w + " / " + total + " 波"; }

        public void SetAmmo(int mag, int reserve, string weaponName)
        {
            ammoText.text = mag + " / " + (reserve < 0 ? "∞" : reserve.ToString());
            weaponText.text = weaponName;
        }

        public void SetCrosshairVisible(bool v) { crosshair.SetActive(v); }

        /// <summary>刷新武器栏：显示全部解锁武器名称与切换按键，高亮当前武器。</summary>
        public void SetWeaponBar(string[] names, int current)
        {
            foreach (Transform c in weaponBar.transform) Destroy(c.gameObject);
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" };
            float w = 150f;
            float x0 = -(names.Length - 1) * w * 0.5f;
            for (int i = 0; i < names.Length && i < keys.Length; i++)
            {
                bool cur = i == current;
                var bg = Img("w" + i, weaponBar.transform, cur ? Leaf : new Color(0, 0, 0, 0.45f));
                Rt(bg.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x0 + i * w, 0), new Vector2(w - 8, 40));
                var t = Txt("t", bg.transform, keys[i] + " " + names[i], 20, cur ? Cream : new Color(1, 1, 1, 0.75f));
                Rt(t.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
        }

        /// <summary>当前武器属性说明。</summary>
        public void SetWeaponStats(string stats) { statsText.text = stats; }

        public void Hitmarker(bool head)
        {
            hitmarker.SetActive(true);
            hitmarker.GetComponentInChildren<Text>().color = head ? new Color(1f, 0.3f, 0.15f) : Color.white;
            hitT = 0.12f;
        }

        Coroutine bannerCo;
        public void ShowBanner(string msg, float dur)
        {
            if (bannerCo != null) StopCoroutine(bannerCo);
            bannerCo = StartCoroutine(BannerRoutine(msg, dur));
        }

        IEnumerator BannerRoutine(string msg, float dur)
        {
            bannerText.gameObject.SetActive(true);
            bannerText.text = msg;
            bannerText.color = new Color(Cream.r, Cream.g, Cream.b, 0);
            float t = 0;
            while (t < 0.25f) { t += Time.deltaTime; Fade(t / 0.25f); yield return null; }
            yield return new WaitForSeconds(dur);
            t = 0;
            while (t < 0.4f) { t += Time.deltaTime; Fade(1 - t / 0.4f); yield return null; }
            bannerText.gameObject.SetActive(false);
            void Fade(float a) { bannerText.color = new Color(Cream.r, Cream.g, Cream.b, a); }
        }

        void Update()
        {
            if (hitT > 0)
            {
                hitT -= Time.deltaTime;
                if (hitT <= 0) hitmarker.SetActive(false);
            }
            // 护栏受攻击警报：红色脉冲闪烁
            if (attackWarn != null)
            {
                bool warn = GameManager.I != null && GameManager.I.State == GameState.Playing && GameManager.I.AnyAttacking;
                attackWarn.gameObject.SetActive(warn);
                if (warn)
                {
                    float a = 0.6f + 0.4f * Mathf.Sin(Time.time * 8f);
                    attackWarn.color = new Color(1f, 0.25f, 0.15f, a);
                }
            }
        }
    }
}
