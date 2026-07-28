using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BalconyDefense
{
    /// <summary>世界空间飘字伤害数字。</summary>
    public class DamageText : MonoBehaviour
    {
        static Canvas worldCanvas;
        static Font font;
        float t;
        Text text;
        float scale;

        public static void Spawn(Vector3 pos, string content, Color color, float scale = 1f)
        {
            if (worldCanvas == null)
            {
                var cgo = new GameObject("[WorldCanvas]");
                worldCanvas = cgo.AddComponent<Canvas>();
                worldCanvas.renderMode = RenderMode.WorldSpace;
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            var go = new GameObject("dmg");
            go.transform.SetParent(worldCanvas.transform, false);
            go.transform.position = pos + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0f, 0.25f), 0);
            go.transform.localScale = Vector3.one * 0.024f * scale;
            var dt = go.AddComponent<DamageText>();
            dt.scale = scale;
            dt.text = go.AddComponent<Text>();
            dt.text.font = font;
            dt.text.text = content;
            dt.text.color = color;
            dt.text.fontSize = 60;
            dt.text.fontStyle = FontStyle.Bold;
            dt.text.alignment = TextAnchor.MiddleCenter;
            dt.text.horizontalOverflow = HorizontalWrapMode.Overflow;
            dt.text.verticalOverflow = VerticalWrapMode.Overflow;
            var ol = go.AddComponent<Outline>();   // 黑描边，亮背景下也清晰
            ol.effectColor = new Color(0, 0, 0, 0.9f);
            ol.effectDistance = new Vector2(2.5f, -2.5f);
            dt.t = 1.1f;
        }

        void Update()
        {
            t -= Time.deltaTime;
            if (t <= 0) { Destroy(gameObject); return; }
            transform.position += Vector3.up * Time.deltaTime * 1.2f;
            var cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            var c = text.color;
            c.a = Mathf.Clamp01(t / 0.5f);
            text.color = c;
        }
    }
}
