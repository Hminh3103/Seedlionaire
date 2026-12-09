using Seedlionaire.Core;
using Seedlionaire.Input;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Menu tạm dừng (Esc): tiếp tục, đổi ngôn ngữ, độ nhạy chuột, âm lượng, rung màn hình, lưu và thoát.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool SuppressThisFrame;

        RectTransform root;
        IPlayerCommands commands;
        bool open;
        Text langLabel, shakeLabel, sensLabel, volLabel;
        Slider sens, vol;

        public static event System.Action SaveAndQuitRequested;

        void Awake()
        {
            Build();
            root.gameObject.SetActive(false);
        }

        void Start() => commands = FindAnyObjectByType<DesktopPlayerInput>();

        void LateUpdate()
        {
            if (SuppressThisFrame) { SuppressThisFrame = false; return; }
            if (commands == null || !commands.PausePressed) return;
            // Esc khi đang xem hướng dẫn thì chỉ đóng hướng dẫn.
            if (GuideScreen.IsOpen) { GuideScreen.Close(); return; }
            if (open) Close();
            else if (!PlayerFocus.InMenu) Open();
        }

        void Open()
        {
            open = true;
            root.SetAsLastSibling(); root.gameObject.SetActive(true);
            PlayerFocus.Push();
            Time.timeScale = 0f;
            RefreshLabels();
        }

        void Close()
        {
            open = false;
            root.gameObject.SetActive(false);
            PlayerFocus.Pop();
            Time.timeScale = 1f;
        }

        void OnDestroy() { if (open) Time.timeScale = 1f; }

        void Build()
        {
            root = UIFactory.NewRect("PauseMenu", UIRoot.Canvas.transform).Stretch();
            root.SetAsLastSibling();
            var dim = UIFactory.NewImage("Dim", root, new Color(0, 0, 0, 0.55f));
            dim.rectTransform.Stretch();
            dim.raycastTarget = true;

            var panel = UIFactory.NewImage("Panel", root, UIFactory.Panel, UIFactory.Rounded);
            panel.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(720, 910));
            var col = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(50, 50, 40, 40);
            col.spacing = 18;
            col.childControlHeight = false;
            col.childControlWidth = true;
            col.childForceExpandHeight = false;

            var title = UIFactory.NewText("Title", panel.transform, 56, UIFactory.Ink);
            title.rectTransform.sizeDelta = new Vector2(0, 80);
            title.gameObject.AddComponent<LocalizedText>().Set("pause_title");

            Sized(UIFactory.NewButton("Resume", panel.transform, "", Close, 32), "btn_resume");
            var langBtn = UIFactory.NewButton("Language", panel.transform, "", ToggleLanguage, 30);
            langBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 74);
            langLabel = langBtn.Label();

            sensLabel = UIFactory.NewText("SensLabel", panel.transform, 26, UIFactory.Ink);
            sensLabel.rectTransform.sizeDelta = new Vector2(0, 36);
            sens = MakeSlider(panel.transform, 0.03f, 0.4f, DesktopPlayerInput.LookSensitivity, v =>
            {
                DesktopPlayerInput.LookSensitivity = v;
                PlayerPrefs.SetFloat("look_sensitivity", v);
                RefreshLabels();
            });

            volLabel = UIFactory.NewText("VolLabel", panel.transform, 26, UIFactory.Ink);
            volLabel.rectTransform.sizeDelta = new Vector2(0, 36);
            vol = MakeSlider(panel.transform, 0f, 1f, Sfx.MasterVolume, v =>
            {
                Sfx.MasterVolume = v;
                AudioListener.volume = v;
                PlayerPrefs.SetFloat("sfx_volume", v);
                RefreshLabels();
            });

            var guideBtn = UIFactory.NewButton("Guide", panel.transform, "", () => GuideScreen.Show(), 30);
            Sized(guideBtn, "btn_guide");
            guideBtn.GetComponent<Image>().color = new Color(0.4f, 0.6f, 0.8f);

            var shakeBtn = UIFactory.NewButton("Shake", panel.transform, "", ToggleShake, 28);
            shakeBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 66);
            shakeLabel = shakeBtn.Label();

            var quit = UIFactory.NewButton("Quit", panel.transform, "", SaveAndQuit, 30);
            Sized(quit, "btn_save_quit");
            quit.GetComponent<Image>().color = new Color(0.8f, 0.4f, 0.35f);
        }

        static void Sized(Button b, string key)
        {
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 74);
            b.Label().gameObject.AddComponent<LocalizedText>().Set(key);
        }

        Slider MakeSlider(Transform parent, float min, float max, float value, System.Action<float> onChange)
        {
            var rt = UIFactory.NewRect("Slider", parent);
            rt.sizeDelta = new Vector2(0, 40);
            var bg = UIFactory.NewImage("Bg", rt, new Color(0.6f, 0.5f, 0.4f), UIFactory.Rounded);
            bg.rectTransform.Place(new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(0, 14));
            var fillArea = UIFactory.NewRect("FillArea", rt);
            fillArea.Place(new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(-20, 14));
            var fill = UIFactory.NewImage("Fill", fillArea, UIFactory.Accent, UIFactory.Rounded);
            fill.rectTransform.Stretch();
            var handleArea = UIFactory.NewRect("HandleArea", rt);
            handleArea.Stretch();
            handleArea.offsetMin = new Vector2(10, 0); handleArea.offsetMax = new Vector2(-10, 0);
            var handle = UIFactory.NewImage("Handle", handleArea, Color.white, UIFactory.Circle);
            handle.rectTransform.sizeDelta = new Vector2(36, 36);
            handle.raycastTarget = true;
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.minValue = min; s.maxValue = max; s.value = value;
            s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }

        void ToggleLanguage()
        {
            int i = System.Array.IndexOf(Loc.Languages, Loc.Language);
            Loc.Language = Loc.Languages[(i + 1) % Loc.Languages.Length];
            RefreshLabels();
        }

        void ToggleShake()
        {
            CameraShake.Strength = CameraShake.Strength > 0f ? 0f : 1f;
            PlayerPrefs.SetFloat("camera_shake", CameraShake.Strength);
            RefreshLabels();
        }

        void RefreshLabels()
        {
            langLabel.text = Loc.Get("btn_language");
            shakeLabel.text = Loc.Get(CameraShake.Strength > 0f ? "btn_shake_on" : "btn_shake_off");
            sensLabel.text = Loc.Get("label_sensitivity", (DesktopPlayerInput.LookSensitivity * 100f).ToString("0"));
            volLabel.text = Loc.Get("label_volume", (Sfx.MasterVolume * 100f).ToString("0"));
        }

        void SaveAndQuit()
        {
            Time.timeScale = 1f;
            SaveAndQuitRequested?.Invoke();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
