using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>Thông báo nhỏ ở góc trái màn hình ("Mở khóa: Máy đập!"), tự biến mất.</summary>
    public class Toasts : MonoBehaviour
    {
        static Toasts instance;
        RectTransform column;
        readonly List<(RectTransform rt, CanvasGroup g, float age, float life)> items = new();

        public static void Show(string message, float seconds = 4f)
        {
            if (instance == null) instance = new GameObject("Toasts").AddComponent<Toasts>();
            instance.Add(message, seconds);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void Awake()
        {
            column = UIFactory.NewRect("Toasts", UIRoot.Canvas.transform);
            column.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -110), new Vector2(560, 600));
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
        }

        void Add(string message, float seconds)
        {
            var bg = UIFactory.NewImage("Toast", column, new Color(0.2f, 0.13f, 0.07f, 0.85f), UIFactory.Rounded);
            var fitter = bg.gameObject.AddComponent<VerticalLayoutGroup>();
            fitter.padding = new RectOffset(18, 18, 10, 10);
            fitter.childControlHeight = true;
            fitter.childControlWidth = true;
            var t = UIFactory.NewText("Text", bg.transform, 28, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleLeft);
            t.text = message;
            var g = bg.gameObject.AddComponent<CanvasGroup>();
            items.Add((bg.rectTransform, g, 0f, seconds));
            if (items.Count > 5) { Destroy(items[0].rt.gameObject); items.RemoveAt(0); }
        }

        void Update()
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                it.age += Time.unscaledDeltaTime;
                items[i] = it;
                it.g.alpha = Mathf.Clamp01(Mathf.Min(it.age * 4f, it.life - it.age));
                if (it.age >= it.life) { Destroy(it.rt.gameObject); items.RemoveAt(i); }
            }
        }
    }
}
