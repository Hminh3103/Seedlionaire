using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Tạo Canvas chung cho mọi giao diện (bằng code, khỏi phải kéo thả trong Editor).
    /// Các script UI khác gọi UIRoot.Canvas để lấy chỗ đặt giao diện.
    /// </summary>
    public static class UIRoot
    {
        static Canvas canvas;
        static Font font;

        public static Canvas Canvas
        {
            get
            {
                if (canvas == null) Create();
                return canvas;
            }
        }

        public static RectTransform Rect => (RectTransform)Canvas.transform;

        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.Load<Font>("Fonts/GameFont");
                    if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return font;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { canvas = null; font = null; }

        static void Create()
        {
            var go = new GameObject("UI Canvas");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
        }
    }
}
