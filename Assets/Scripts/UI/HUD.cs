using Seedlionaire.Core;
using Seedlionaire.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Bộ đếm gói (tiến tới 1 tỷ) và tiền, ở góc trên màn hình.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        Text counter, goal, money, rate, order;
        Image barFill;
        double shownPackages, shownMoney;
        float bump;
        RectTransform counterRect;

        /// <summary>Sản lượng tự động hiện tại (gói/giây), do ProductionLine cập nhật. Hiển thị dưới bộ đếm.</summary>
        public static double AutoRate;

        void Awake()
        {
            var root = UIFactory.NewRect("HUD", UIRoot.Canvas.transform).Stretch();

            var card = UIFactory.NewImage("Card", root, new Color(0.15f, 0.1f, 0.05f, 0.55f), UIFactory.Rounded);
            card.rectTransform.Place(new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0, -16), new Vector2(760, 150));

            counter = UIFactory.NewText("Counter", card.transform, 58, Color.white);
            counterRect = counter.rectTransform;
            counterRect.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(0, 70));
            UIFactory.AddOutline(counter, new Color(0, 0, 0, 0.5f), 2f);

            var bar = UIFactory.NewImage("Bar", card.transform, new Color(0, 0, 0, 0.4f), UIFactory.Rounded);
            bar.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -80), new Vector2(-60, 16));
            barFill = UIFactory.NewImage("Fill", bar.transform, new Color(1f, 0.8f, 0.3f), UIFactory.Rounded);
            barFill.rectTransform.anchorMin = Vector2.zero;
            barFill.rectTransform.anchorMax = new Vector2(0, 1);
            barFill.rectTransform.pivot = new Vector2(0, .5f);
            barFill.rectTransform.offsetMin = barFill.rectTransform.offsetMax = Vector2.zero;

            goal = UIFactory.NewText("Goal", card.transform, 24, new Color(1f, 0.92f, 0.75f));
            goal.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 10), new Vector2(-40, 40));
            goal.alignment = TextAnchor.MiddleLeft;

            rate = UIFactory.NewText("Rate", card.transform, 24, new Color(0.8f, 1f, 0.7f));
            rate.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 10), new Vector2(-40, 40));
            rate.alignment = TextAnchor.MiddleRight;

            var moneyCard = UIFactory.NewImage("MoneyCard", root, new Color(0.15f, 0.1f, 0.05f, 0.55f), UIFactory.Rounded);
            moneyCard.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -16), new Vector2(380, 70));
            money = UIFactory.NewText("Money", moneyCard.transform, 40, new Color(1f, 0.88f, 0.4f));
            money.rectTransform.Stretch(8);
            UIFactory.AddOutline(money, new Color(0, 0, 0, 0.5f), 2f);

            var orderCard = UIFactory.NewImage("OrderCard", root, new Color(0.15f, 0.1f, 0.05f, 0.55f), UIFactory.Rounded);
            orderCard.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -96), new Vector2(380, 110));
            order = UIFactory.NewText("Order", orderCard.transform, 24, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleLeft);
            order.rectTransform.Stretch(14);
            orderCardGo = orderCard.gameObject;
        }

        GameObject orderCardGo;

        void OnEnable()
        {
            if (Wallet.Instance != null) Wallet.Instance.Sold += OnSold;
        }

        void Start()
        {
            if (Wallet.Instance != null)
            {
                Wallet.Instance.Sold -= OnSold;
                Wallet.Instance.Sold += OnSold;
                shownPackages = Wallet.Instance.PackagesSold;
                shownMoney = Wallet.Instance.Money;
            }
        }

        void OnDisable()
        {
            if (Wallet.Instance != null) Wallet.Instance.Sold -= OnSold;
        }

        void OnSold(double packages, double moneyGot, bool byHand)
        {
            if (byHand) bump = 1f;
        }

        void Update()
        {
            var w = Wallet.Instance;
            if (w == null) return;

            // Số chạy dần tới giá trị thật cho vui mắt.
            shownPackages = Approach(shownPackages, w.PackagesSold);
            shownMoney = Approach(shownMoney, w.Money);

            counter.text = Loc.Get("hud_packages", NumberFormat.Full(shownPackages));
            money.text = NumberFormat.Money(shownMoney);
            goal.text = Loc.Get("hud_goal", NumberFormat.Short(w.Config.goalPackages),
                (w.GoalProgress * 100d).ToString(w.GoalProgress < 0.01 ? "0.0000" : "0.00"));
            rate.text = AutoRate > 0 ? Loc.Get("hud_rate", NumberFormat.Rate(AutoRate)) : "";
            var buyer = Buyer.Instance;
            orderCardGo.SetActive(buyer != null);
            if (buyer != null) order.text = buyer.OrderText();
            float fill = Mathf.Max((float)w.GoalProgress, w.PackagesSold > 0 ? 0.004f : 0f);
            barFill.rectTransform.anchorMax = new Vector2(fill, 1f);

            bump = Mathf.MoveTowards(bump, 0f, Time.unscaledDeltaTime * 3f);
            counterRect.localScale = Vector3.one * (1f + bump * 0.15f);
        }

        static double Approach(double shown, double target)
        {
            if (target < shown) return target;
            double diff = target - shown;
            if (diff < 1) return target;
            return shown + System.Math.Max(1, diff * Mathf.Clamp01(Time.unscaledDeltaTime * 8f));
        }
    }
}
