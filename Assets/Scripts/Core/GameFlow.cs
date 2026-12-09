using System;
using Seedlionaire.Economy;
using Seedlionaire.Processing;
using Seedlionaire.UI;
using Seedlionaire.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Điều phối chung: màn hình bắt đầu, tải/lưu game, tính bù lúc vắng mặt, tự động lưu, đoạn kết 1 tỷ gói.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        [SerializeField] bool showTitle = true;

        RectTransform titleRoot, endingRoot;
        float autosaveTimer;
        bool started;
        bool endingSeen;
        double playSeconds;

        void Start()
        {
            var save = SaveSystem.Read();
            if (save != null) Apply(save);

            var w = Wallet.Instance;
            if (w != null) w.GoalJustReached += OnGoalReached;
            PauseMenu.SaveAndQuitRequested += Save;

            if (showTitle) ShowTitle(save != null);
            else Begin(save);
        }

        void OnDestroy() => PauseMenu.SaveAndQuitRequested -= Save;

        void Update()
        {
            if (!started) return;
            playSeconds += Time.unscaledDeltaTime;
            autosaveTimer += Time.unscaledDeltaTime;
            float interval = Wallet.Instance != null ? Wallet.Instance.Config.autosaveSeconds : 30f;
            if (autosaveTimer >= interval) { autosaveTimer = 0f; Save(); }
        }

        void OnApplicationQuit() { if (started) Save(); }

        void OnApplicationPause(bool paused) { if (paused && started) Save(); }

        // ---- Lưu / tải ----

        void Apply(SaveData s)
        {
            Wallet.Instance?.Load(s.money, s.packagesSold, s.handPacked, s.spilledGrams, s.lifetimeMoney);
            UpgradeState.Instance?.Load(s.levels, s.units, s.brandLevel);
            ProductionLine.Instance?.LoadBuffers(s.buffers);
            Buyer.Instance?.Load(s.orderIndex, s.orderProgress);
            endingSeen = s.endingSeen;
            playSeconds = s.playSeconds;
        }

        public void Save()
        {
            var w = Wallet.Instance;
            var up = UpgradeState.Instance;
            if (w == null || up == null) return;
            SaveSystem.Write(new SaveData
            {
                money = w.Money,
                packagesSold = w.PackagesSold,
                handPacked = w.HandPackedCount,
                spilledGrams = w.SeedsSpilledGrams,
                lifetimeMoney = w.LifetimeMoney,
                levels = up.SaveLevels(),
                units = up.SaveUnits(),
                brandLevel = up.BrandLevel,
                buffers = ProductionLine.Instance != null ? ProductionLine.Instance.SaveBuffers() : null,
                endingSeen = endingSeen,
                orderIndex = Buyer.Instance != null ? Buyer.Instance.OrderIndex : 0,
                orderProgress = Buyer.Instance != null ? Buyer.Instance.OrderProgress : 0,
                playSeconds = playSeconds,
            });
        }

        void Begin(SaveData save)
        {
            started = true;
            if (save == null || save.savedUtcTicks <= 0) return;

            // Tính bù: dây chuyền chạy tiếp khi vắng mặt (giới hạn số giờ, hiệu suất giảm).
            var cfg = Wallet.Instance.Config;
            double away = (DateTime.UtcNow - new DateTime(save.savedUtcTicks, DateTimeKind.Utc)).TotalSeconds;
            if (away < 30) return;
            double capped = Math.Min(away, cfg.offlineCapHours * 3600d);
            double before = Wallet.Instance.Money;
            double packs = ProductionLine.Instance != null ? ProductionLine.Instance.SimulateOffline(capped, cfg.offlineEfficiency) : 0;
            if (packs >= 1)
            {
                double money = Wallet.Instance.Money - before;
                ShowMessage(Loc.Get("welcome_back_title"),
                    Loc.Get("welcome_back_body", NumberFormat.Duration(away), NumberFormat.Short(packs), NumberFormat.Money(money)));
            }
        }

        // ---- Màn hình bắt đầu ----

        void ShowTitle(bool hasSave)
        {
            PlayerFocus.Push();
            titleRoot = UIFactory.NewRect("Title", UIRoot.Canvas.transform).Stretch();
            var bg = UIFactory.NewImage("Bg", titleRoot, new Color(0.98f, 0.86f, 0.55f, 0.92f));
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;

            var title = UIFactory.NewText("Name", titleRoot, 120, new Color(0.45f, 0.22f, 0.08f));
            title.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 250), new Vector2(1600, 180));
            title.gameObject.AddComponent<LocalizedText>().Set("game_title");
            UIFactory.AddOutline(title, new Color(1f, 1f, 1f, 0.6f), 4f);

            var tagline = UIFactory.NewText("Tagline", titleRoot, 40, new Color(0.4f, 0.25f, 0.12f));
            tagline.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 130), new Vector2(1400, 80));
            tagline.gameObject.AddComponent<LocalizedText>().Set("game_tagline");

            float y = 0;
            if (hasSave)
            {
                var cont = UIFactory.NewButton("Continue", titleRoot, "", () => StartGame(false), 40);
                cont.GetComponent<RectTransform>().Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(520, 96));
                cont.Label().gameObject.AddComponent<LocalizedText>().Set("btn_continue");
                y -= 120;
            }
            var fresh = UIFactory.NewButton("New", titleRoot, "", () => StartGame(true), 40);
            fresh.GetComponent<RectTransform>().Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(520, 96));
            fresh.Label().gameObject.AddComponent<LocalizedText>().Set(hasSave ? "btn_new_game" : "btn_play");
            if (hasSave) fresh.GetComponent<Image>().color = new Color(0.75f, 0.55f, 0.4f);
            y -= 120;

            var lang = UIFactory.NewButton("Lang", titleRoot, "", () =>
            {
                int i = Array.IndexOf(Loc.Languages, Loc.Language);
                Loc.Language = Loc.Languages[(i + 1) % Loc.Languages.Length];
            }, 32);
            lang.GetComponent<RectTransform>().Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(400, 76));
            lang.Label().gameObject.AddComponent<LocalizedText>().Set("btn_language");
            lang.GetComponent<Image>().color = UIFactory.Green;
            y -= 100;

            var guide = UIFactory.NewButton("Guide", titleRoot, "", () => GuideScreen.Show(), 32);
            guide.GetComponent<RectTransform>().Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(400, 76));
            guide.Label().gameObject.AddComponent<LocalizedText>().Set("btn_guide");
            guide.GetComponent<Image>().color = new Color(0.4f, 0.6f, 0.8f);

            var controls = UIFactory.NewText("Controls", titleRoot, 28, new Color(0.35f, 0.22f, 0.1f));
            controls.rectTransform.Place(new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(1700, 140));
            controls.gameObject.AddComponent<LocalizedText>().Set("controls_help");
        }

        void StartGame(bool fresh)
        {
            SaveData save = null;
            if (fresh)
            {
                if (SaveSystem.HasSave) SaveSystem.Delete();
                Apply(new SaveData());
            }
            else save = SaveSystem.Read();

            if (titleRoot != null)
            {
                Destroy(titleRoot.gameObject);
                titleRoot = null;
                PlayerFocus.Pop();
            }
            Begin(save);
            // Game mới: mở hướng dẫn, đóng lại thì nhắc mẹo ngắn.
            if (fresh) GuideScreen.Show(() => Toasts.Show(Loc.Get("tutorial_start"), 9f));
        }

        // ---- Thông báo, đoạn kết ----

        void ShowMessage(string title, string body)
        {
            PlayerFocus.Push();
            var root = UIFactory.NewRect("Message", UIRoot.Canvas.transform).Stretch();
            var dim = UIFactory.NewImage("Dim", root, new Color(0, 0, 0, 0.5f));
            dim.rectTransform.Stretch();
            dim.raycastTarget = true;
            var panel = UIFactory.NewImage("Panel", root, UIFactory.Panel, UIFactory.Rounded);
            panel.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000, 520));
            var t = UIFactory.NewText("Title", panel.transform, 52, UIFactory.Ink);
            t.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(-60, 80));
            t.text = title;
            var b = UIFactory.NewText("Body", panel.transform, 32, new Color(0.3f, 0.22f, 0.14f));
            b.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(-100, -260));
            b.text = body;
            var ok = UIFactory.NewButton("Ok", panel.transform, Loc.Get("btn_ok"), () => { Destroy(root.gameObject); PlayerFocus.Pop(); }, 34);
            ok.GetComponent<RectTransform>().Place(new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 30), new Vector2(360, 86));
        }

        void OnGoalReached()
        {
            if (endingSeen) return;
            endingSeen = true;
            Save();
            Invoke(nameof(ShowEnding), 1.5f);
        }

        void ShowEnding()
        {
            var w = Wallet.Instance;
            PlayerFocus.Push();
            Sfx.PlayUI("ending");
            endingRoot = UIFactory.NewRect("Ending", UIRoot.Canvas.transform).Stretch();
            var bg = UIFactory.NewImage("Bg", endingRoot, new Color(0.99f, 0.85f, 0.4f, 0.97f));
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;
            var title = UIFactory.NewText("Title", endingRoot, 96, new Color(0.45f, 0.2f, 0.05f));
            title.rectTransform.Place(new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -80), new Vector2(1600, 140));
            title.text = Loc.Get("ending_title");
            var body = UIFactory.NewText("Body", endingRoot, 36, new Color(0.3f, 0.18f, 0.08f));
            body.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(1400, 560));
            body.text = Loc.Get("ending_body", NumberFormat.Duration(playSeconds), NumberFormat.Short(w.HandPackedCount),
                NumberFormat.Short(w.SeedsSpilledGrams / 1000d), NumberFormat.Money(w.LifetimeMoney));
            var cont = UIFactory.NewButton("Continue", endingRoot, Loc.Get("btn_keep_playing"), () =>
            {
                Destroy(endingRoot.gameObject);
                PlayerFocus.Pop();
            }, 40);
            cont.GetComponent<RectTransform>().Place(new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 80), new Vector2(560, 100));
            var confetti = FindAnyObjectByType<Confetti>();
            if (confetti != null) confetti.Burst();
        }

        /// <summary>Cho kiểm thử trong Editor: hiện đoạn kết ngay.</summary>
        public void DebugShowEnding() => ShowEnding();
    }
}
