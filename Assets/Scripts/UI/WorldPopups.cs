using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    public enum PopupStyle { Normal, Good, Great, Warning }

    /// <summary>
    /// Chữ nổi lên tại một điểm trong thế giới rồi bay lên và mờ dần ("Hoàn hảo! +3.000đ").
    /// </summary>
    public class WorldPopups : MonoBehaviour
    {
        class Item { public Text text; public Vector3 world; public float age; public float life; }

        static WorldPopups instance;
        readonly List<Item> items = new();
        readonly Stack<Text> pool = new();
        RectTransform layer;

        public static void Show(Vector3 worldPos, string message, PopupStyle style = PopupStyle.Normal)
        {
            if (instance == null)
            {
                var go = new GameObject("WorldPopups");
                instance = go.AddComponent<WorldPopups>();
            }
            instance.Add(worldPos, message, style);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void Awake()
        {
            layer = UIFactory.NewRect("Popups", UIRoot.Canvas.transform).Stretch();
        }

        void Add(Vector3 worldPos, string message, PopupStyle style)
        {
            Text t = pool.Count > 0 ? pool.Pop() : CreateText();
            t.gameObject.SetActive(true);
            t.text = message;
            t.fontSize = style == PopupStyle.Great ? 46 : 36;
            t.color = style switch
            {
                PopupStyle.Good => new Color(0.75f, 1f, 0.55f),
                PopupStyle.Great => new Color(1f, 0.85f, 0.25f),
                PopupStyle.Warning => new Color(1f, 0.55f, 0.45f),
                _ => Color.white,
            };
            items.Add(new Item { text = t, world = worldPos, age = 0f, life = style == PopupStyle.Great ? 2f : 1.5f });
        }

        Text CreateText()
        {
            var t = UIFactory.NewText("Popup", layer, 36, Color.white);
            t.rectTransform.sizeDelta = new Vector2(700, 140);
            UIFactory.AddOutline(t, new Color(0.15f, 0.08f, 0.02f, 0.9f), 2.5f);
            return t;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                it.age += Time.unscaledDeltaTime;
                float k = it.age / it.life;
                if (k >= 1f || cam == null)
                {
                    it.text.gameObject.SetActive(false);
                    pool.Push(it.text);
                    items.RemoveAt(i);
                    continue;
                }
                Vector3 p = cam.WorldToScreenPoint(it.world + Vector3.up * (k * 0.35f));
                bool visible = p.z > 0f;
                it.text.enabled = visible;
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, p, null, out Vector2 local);
                it.text.rectTransform.anchoredPosition = local;
                float pop = k < 0.1f ? Mathf.Lerp(0.6f, 1.15f, k / 0.1f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.1f) / 0.1f));
                it.text.rectTransform.localScale = Vector3.one * pop;
                var c = it.text.color; c.a = k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
                it.text.color = c;
            }
        }
    }
}
