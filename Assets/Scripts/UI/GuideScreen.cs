using System;
using Seedlionaire.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Màn hình hướng dẫn chơi, nhiều trang (Trước / Tiếp / Đóng).
    /// Tự hiện khi bắt đầu game mới; mở lại được ở màn hình bắt đầu và menu tạm dừng (Esc).
    /// Chữ nằm trong strings.txt, khóa guide_title_N / guide_body_N.
    /// </summary>
    public static class GuideScreen
    {
        /// <summary>Số trang = số khóa guide_title_N liên tiếp có trong bảng chữ.</summary>
        public static int PageCount
        {
            get
            {
                int n = 0;
                while (n < 50 && !Loc.Get("guide_title_" + (n + 1)).StartsWith("#")) n++;
                return Mathf.Max(1, n);
            }
        }

        static RectTransform root;
        static Text title, body, pageLabel;
        static Button prev, next;
        static int page;
        static Action onClosed;

        public static bool IsOpen => root != null;

        public static void Show(Action closed = null)
        {
            if (IsOpen) return;
            onClosed = closed;
            page = 0;
            PlayerFocus.Push();
            Build();
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        public static void Close()
        {
            if (!IsOpen) return;
            Loc.LanguageChanged -= Refresh;
            UnityEngine.Object.Destroy(root.gameObject);
            root = null;
            PlayerFocus.Pop();
            var cb = onClosed; onClosed = null;
            cb?.Invoke();
        }

        static void Go(int delta)
        {
            page = Mathf.Clamp(page + delta, 0, PageCount - 1);
            Sfx.PlayUI("click");
            Refresh();
        }

        static void Build()
        {
            root = UIFactory.NewRect("Guide", UIRoot.Canvas.transform).Stretch();
            root.SetAsLastSibling();
            var dim = UIFactory.NewImage("Dim", root, new Color(0, 0, 0, 0.6f));
            dim.rectTransform.Stretch();
            dim.raycastTarget = true;

            var panel = UIFactory.NewImage("Panel", root, UIFactory.Panel, UIFactory.Rounded);
            panel.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1440, 940));

            var header = UIFactory.NewText("Header", panel.transform, 30, UIFactory.Accent);
            header.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -26), new Vector2(-80, 44));
            header.gameObject.AddComponent<LocalizedText>().Set("guide_header");

            title = UIFactory.NewText("Title", panel.transform, 50, UIFactory.Ink);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -74), new Vector2(-80, 80));

            body = UIFactory.NewText("Body", panel.transform, 28, new Color(0.3f, 0.22f, 0.14f), TextAnchor.UpperLeft);
            body.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(0, 5), new Vector2(-140, -310));
            body.lineSpacing = 1.1f;
            // Chữ dài quá thì tự thu nhỏ cho vừa khung, không bị tràn.
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 20;
            body.resizeTextMaxSize = 28;

            pageLabel = UIFactory.NewText("Page", panel.transform, 28, new Color(0.45f, 0.35f, 0.25f));
            pageLabel.rectTransform.Place(new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 52), new Vector2(200, 50));

            prev = UIFactory.NewButton("Prev", panel.transform, "", () => Go(-1), 32);
            prev.GetComponent<RectTransform>().Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(50, 36), new Vector2(300, 84));
            prev.GetComponent<Image>().color = new Color(0.75f, 0.55f, 0.4f);

            next = UIFactory.NewButton("Next", panel.transform, "", () =>
            {
                if (page >= PageCount - 1) Close(); else Go(1);
            }, 32);
            next.GetComponent<RectTransform>().Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-50, 36), new Vector2(300, 84));

            var close = UIFactory.NewButton("Close", panel.transform, "✕", Close, 34);
            close.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(70, 70));
            close.GetComponent<Image>().color = new Color(0.8f, 0.4f, 0.35f);
        }

        static void Refresh()
        {
            if (!IsOpen) return;
            int n = page + 1;
            title.text = Loc.Get("guide_title_" + n);
            body.text = Loc.Get("guide_body_" + n);
            pageLabel.text = $"{n} / {PageCount}";
            prev.gameObject.SetActive(page > 0);
            prev.Label().text = Loc.Get("guide_prev");
            next.Label().text = Loc.Get(page >= PageCount - 1 ? "guide_done" : "guide_next");
        }
    }
}
