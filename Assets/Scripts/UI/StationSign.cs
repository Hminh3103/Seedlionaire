using Seedlionaire.Core;
using Seedlionaire.Processing;
using Seedlionaire.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Bảng tên nổi trên mỗi trạm: tên công đoạn, cấp hiện tại, lượng mè đang chờ, tốc độ máy.
    /// Luôn xoay về phía người chơi.
    /// </summary>
    public class StationSign : MonoBehaviour
    {
        [SerializeField] StageId stage;
        [SerializeField] bool showInput = true;
        [SerializeField] float scale = 0.0022f;

        Text title, body;
        Transform cam;
        float refresh;

        void Start()
        {
            var canvasGo = new GameObject("SignCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)canvasGo.transform;
            rt.sizeDelta = new Vector2(520, 200);
            rt.localScale = Vector3.one * scale;

            var bg = UIFactory.NewImage("Bg", rt, new Color(0.2f, 0.13f, 0.07f, 0.75f), UIFactory.Rounded);
            bg.rectTransform.Stretch();
            title = UIFactory.NewText("Title", rt, 52, new Color(1f, 0.9f, 0.6f));
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(-20, 70));
            body = UIFactory.NewText("Body", rt, 36, Color.white);
            body.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(0, -32), new Vector2(-20, -80));
            Loc.LanguageChanged += ForceRefresh;
        }

        void OnDestroy() => Loc.LanguageChanged -= ForceRefresh;
        void ForceRefresh() => refresh = 0f;

        void LateUpdate()
        {
            if (cam == null) { var c = Camera.main; if (c != null) cam = c.transform; else return; }
            Vector3 dir = transform.position - cam.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);

            refresh -= Time.deltaTime;
            if (refresh > 0f || title == null) return;
            refresh = 0.25f;

            var up = UpgradeState.Instance;
            var line = ProductionLine.Instance;
            int lv = up != null ? up.Level(stage) : 0;
            title.text = Loc.Get("stage_" + stage.ToString().ToLowerInvariant()) + " · " + Loc.Get(LevelNameKey(stage, lv));
            string text = "";
            if (showInput && line != null && stage != StageId.Harvest)
                text = Loc.Get("sign_waiting", NumberFormat.Short(line.InputOf(stage)));
            if (up != null && up.IsAutomated(stage))
            {
                if (text.Length > 0) text += "\n";
                text += Loc.Get("sign_auto", NumberFormat.Short(up.AutoRate(stage)), up.Units(stage));
            }
            body.text = text;
        }

        public static string LevelNameKey(StageId s, int level) =>
            level == 0 ? "level_hand" : $"lv_{s.ToString().ToLowerInvariant()}_{level}";
    }
}
