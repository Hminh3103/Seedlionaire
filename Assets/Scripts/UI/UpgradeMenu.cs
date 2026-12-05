using Seedlionaire.Core;
using Seedlionaire.Economy;
using Seedlionaire.Input;
using Seedlionaire.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Bảng nâng cấp (phím Tab, hoặc bấm vào bảng gỗ trong nhà kho).
    /// Mỗi công đoạn một thẻ: cấp hiện tại, nút lên cấp, nút mua thêm máy. Thêm thẻ "Thương hiệu".
    /// </summary>
    public class UpgradeMenu : MonoBehaviour
    {
        public static UpgradeMenu Instance { get; private set; }

        class Card
        {
            public StageId stage;
            public Text title, current, next, units;
            public Button buy, expand;
        }

        RectTransform root;
        readonly Card[] cards = new Card[5];
        Text brandTitle, brandInfo, stats;
        Button brandBuy;
        IPlayerCommands commands;
        bool open;
        float refresh;

        public bool IsOpen => open;

        void Awake()
        {
            Instance = this;
            Build();
            root.gameObject.SetActive(false);
            Loc.LanguageChanged += () => refresh = 0f;
        }

        void Start()
        {
            commands = FindAnyObjectByType<DesktopPlayerInput>();
            if (UpgradeState.Instance != null) UpgradeState.Instance.Changed += () => refresh = 0f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (commands != null && commands.MenuPressed && (open || !PlayerFocus.InMenu)) Toggle();
            if (open && commands != null && commands.PausePressed) { Toggle(); PauseMenu.SuppressThisFrame = true; }
            if (!open) return;
            refresh -= Time.unscaledDeltaTime;
            if (refresh <= 0f) { refresh = 0.2f; Refresh(); }
        }

        public void Toggle()
        {
            open = !open;
            root.gameObject.SetActive(open);
            if (open) { root.SetAsLastSibling(); PlayerFocus.Push(); Refresh(); Sfx.PlayUI("menu_open"); }
            else { PlayerFocus.Pop(); Sfx.PlayUI("menu_close"); }
        }

        void Build()
        {
            root = UIFactory.NewRect("UpgradeMenu", UIRoot.Canvas.transform).Stretch();
            var dim = UIFactory.NewImage("Dim", root, new Color(0, 0, 0, 0.45f));
            dim.rectTransform.Stretch();
            dim.raycastTarget = true;

            var panel = UIFactory.NewImage("Panel", root, UIFactory.Panel, UIFactory.Rounded);
            panel.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1720, 900));

            var header = UIFactory.NewText("Header", panel.transform, 54, UIFactory.Ink);
            header.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(0, 70));
            header.gameObject.AddComponent<LocalizedText>().Set("upgrades_title");

            var close = UIFactory.NewButton("Close", panel.transform, "✕", Toggle, 36);
            close.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -18), new Vector2(64, 64));

            var grid = UIFactory.NewRect("Grid", panel.transform);
            grid.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(-60, -200));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(530, 320);
            layout.spacing = new Vector2(22, 22);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.childAlignment = TextAnchor.UpperCenter;

            for (int i = 0; i < 5; i++) cards[i] = BuildCard(grid, (StageId)i);
            BuildBrandCard(grid);

            stats = UIFactory.NewText("Stats", panel.transform, 26, new Color(0.35f, 0.25f, 0.15f), TextAnchor.MiddleLeft);
            stats.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(-80, 60));
        }

        Card BuildCard(Transform parent, StageId stage)
        {
            var c = new Card { stage = stage };
            var bg = UIFactory.NewImage("Card_" + stage, parent, new Color(1f, 0.98f, 0.92f), UIFactory.Rounded);
            var t = bg.transform;
            c.title = UIFactory.NewText("Title", t, 36, UIFactory.Ink, TextAnchor.MiddleLeft);
            c.title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -10), new Vector2(-40, 48));
            c.current = UIFactory.NewText("Current", t, 25, new Color(0.35f, 0.28f, 0.2f), TextAnchor.UpperLeft);
            c.current.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(-40, 60));
            c.next = UIFactory.NewText("Next", t, 24, new Color(0.25f, 0.4f, 0.2f), TextAnchor.UpperLeft);
            c.next.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -122), new Vector2(-40, 90));
            c.buy = UIFactory.NewButton("Buy", t, "", () => Buy(stage), 26);
            c.buy.GetComponent<RectTransform>().Place(new Vector2(0, 0), new Vector2(.6f, 0), new Vector2(0, 0), new Vector2(18, 16), new Vector2(-24, 70));
            c.expand = UIFactory.NewButton("Expand", t, "", () => Expand(stage), 22);
            c.expand.GetComponent<RectTransform>().Place(new Vector2(.6f, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 16), new Vector2(-12, 70));
            c.expand.GetComponent<Image>().color = UIFactory.Green;
            return c;
        }

        void BuildBrandCard(Transform parent)
        {
            var bg = UIFactory.NewImage("Card_Brand", parent, new Color(1f, 0.95f, 0.85f), UIFactory.Rounded);
            var t = bg.transform;
            brandTitle = UIFactory.NewText("Title", t, 36, UIFactory.Ink, TextAnchor.MiddleLeft);
            brandTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -10), new Vector2(-40, 48));
            brandInfo = UIFactory.NewText("Info", t, 24, new Color(0.35f, 0.28f, 0.2f), TextAnchor.UpperLeft);
            brandInfo.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(-40, 160));
            brandBuy = UIFactory.NewButton("Buy", t, "", BuyBrand, 26);
            brandBuy.GetComponent<RectTransform>().Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 16), new Vector2(-36, 70));
        }

        void Buy(StageId s)
        {
            var up = UpgradeState.Instance;
            if (up == null) return;
            if (up.TryBuyLevel(s))
            {
                Sfx.PlayUI("buy");
                Toasts.Show(Loc.Get("toast_upgraded", Loc.Get("stage_" + s.ToString().ToLowerInvariant()),
                    Loc.Get(StationSign.LevelNameKey(s, up.Level(s)))));
            }
            else Sfx.PlayUI("deny");
            Refresh();
        }

        void Expand(StageId s)
        {
            var up = UpgradeState.Instance;
            if (up != null && up.TryBuyExpansion(s)) Sfx.PlayUI("buy"); else Sfx.PlayUI("deny");
            Refresh();
        }

        void BuyBrand()
        {
            var up = UpgradeState.Instance;
            if (up != null && up.TryBuyBrand())
            {
                Sfx.PlayUI("buy");
                Toasts.Show(Loc.Get("toast_brand", Loc.Get(up.Config.brand[up.BrandLevel - 1].nameKey)));
            }
            else Sfx.PlayUI("deny");
            Refresh();
        }

        void Refresh()
        {
            var up = UpgradeState.Instance;
            var w = Wallet.Instance;
            if (up == null || w == null) return;

            foreach (var c in cards)
            {
                var s = c.stage;
                int lv = up.Level(s);
                c.title.text = Loc.Get("stage_" + s.ToString().ToLowerInvariant());
                string cur = Loc.Get("card_current", Loc.Get(StationSign.LevelNameKey(s, lv)));
                if (up.IsAutomated(s)) cur += "\n" + Loc.Get("card_auto", NumberFormat.Short(up.AutoRate(s)), up.Units(s));
                else if (lv >= 1) cur += "\n" + Loc.Get("card_manual_mult", NumberFormat.Mult(up.ManualMult(s)));
                else cur += "\n" + Loc.Get("card_manual");
                c.current.text = cur;

                var next = up.NextDef(s);
                if (next != null)
                {
                    c.next.text = "▶ " + Loc.Get(StationSign.LevelNameKey(s, lv + 1)) + "\n" + Loc.Get(next.descKey);
                    double cost = next.cost;
                    c.buy.Label().text = Loc.Get("btn_upgrade", NumberFormat.Money(cost));
                    c.buy.interactable = w.Money >= cost;
                }
                else
                {
                    c.next.text = Loc.Get("card_max");
                    c.buy.Label().text = Loc.Get("btn_maxed");
                    c.buy.interactable = false;
                }

                bool canExpand = up.CanExpand(s);
                c.expand.gameObject.SetActive(canExpand);
                if (canExpand)
                {
                    double ec = up.ExpansionCost(s);
                    c.expand.Label().text = Loc.Get("btn_expand", NumberFormat.Money(ec));
                    c.expand.interactable = w.Money >= ec;
                }
            }

            brandTitle.text = Loc.Get("brand_title");
            var nb = up.NextBrand;
            string info = Loc.Get("brand_current", NumberFormat.Mult(up.BrandMultiplier), NumberFormat.Money(w.AutoPackPrice));
            if (nb != null)
            {
                info += "\n▶ " + Loc.Get(nb.nameKey) + " (×" + NumberFormat.Mult(nb.mult) + ")";
                brandBuy.Label().text = Loc.Get("btn_upgrade", NumberFormat.Money(nb.cost));
                brandBuy.interactable = w.Money >= nb.cost;
            }
            else
            {
                info += "\n" + Loc.Get("card_max");
                brandBuy.Label().text = Loc.Get("btn_maxed");
                brandBuy.interactable = false;
            }
            brandInfo.text = info;

            stats.text = Loc.Get("stats_line", NumberFormat.Short(w.PackagesSold), NumberFormat.Short(w.HandPackedCount),
                NumberFormat.Short(w.SeedsSpilledGrams), NumberFormat.Money(w.LifetimeMoney));
        }
    }
}
