using System;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>Các hàm tạo nhanh phần tử giao diện bằng code.</summary>
    public static class UIFactory
    {
        public static readonly Color Ink = new(0.18f, 0.12f, 0.08f);
        public static readonly Color Cream = new(1f, 0.96f, 0.86f);
        public static readonly Color Panel = new(0.99f, 0.93f, 0.78f, 0.96f);
        public static readonly Color Accent = new(0.95f, 0.55f, 0.2f);
        public static readonly Color Green = new(0.45f, 0.72f, 0.3f);
        public static readonly Color Disabled = new(0.7f, 0.66f, 0.6f);

        static Sprite rounded, circle;

        /// <summary>Hình chữ nhật bo góc (vẽ bằng code, dùng kiểu 9-slice).</summary>
        public static Sprite Rounded => rounded ??= MakeRounded(64, 18);
        public static Sprite Circle => circle ??= MakeRounded(64, 32);

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
            return rt;
        }

        public static Image NewImage(string name, Transform parent, Color color, Sprite sprite = null)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null) { img.sprite = sprite; img.type = UnityEngine.UI.Image.Type.Sliced; }
            img.raycastTarget = false;
            return img;
        }

        public static Text NewText(string name, Transform parent, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UIRoot.Font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        public static Outline AddOutline(Graphic g, Color color, float distance = 2f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(distance, -distance);
            return o;
        }

        public static Button NewButton(string name, Transform parent, string label, Action onClick, int fontSize = 30)
        {
            var img = NewImage(name, parent, Accent, Rounded);
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.92f, 0.8f);
            colors.pressedColor = new Color(0.85f, 0.75f, 0.6f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.8f);
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                Seedlionaire.Core.Sfx.PlayUI("click");
                onClick?.Invoke();
            });
            var text = NewText("Label", img.transform, fontSize, Cream);
            text.rectTransform.Stretch(8f);
            text.text = label;
            AddOutline(text, new Color(0f, 0f, 0f, 0.25f), 1.5f);
            return btn;
        }

        public static Text Label(this Button b) => b.GetComponentInChildren<Text>();

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            float border = Mathf.Min(radius, size / 2 - 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }
    }
}
