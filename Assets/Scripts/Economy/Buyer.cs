using System;
using Seedlionaire.Core;
using Seedlionaire.Packing;
using Seedlionaire.UI;
using Seedlionaire.Upgrades;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Seedlionaire.Economy
{
    /// <summary>
    /// Chú Tư thương lái: đứng cạnh thùng giao hàng, bình luận mỗi gói bạn đóng tay,
    /// nói chuyện phiếm, và giao "đơn hàng" có thưởng. Đơn hàng làm tay luôn có giá trị,
    /// kể cả khi dây chuyền đã tự động (thưởng theo sản lượng hiện tại).
    /// </summary>
    public class Buyer : MonoBehaviour
    {
        public static Buyer Instance { get; private set; }

        public enum OrderKind { HandPacks, PerfectPacks, LabeledPacks, TotalPacks }

        [Serializable]
        public class OrderDef
        {
            public OrderKind kind;
            public double count;
            public double flatReward;
            [Tooltip("Thưởng thêm bằng bấy nhiêu giây sản lượng tự động hiện tại.")]
            public float incomeSeconds;
            public string lineKey;
        }

        [SerializeField] Transform head;
        [SerializeField] Transform bubbleAnchor;
        [SerializeField] OrderDef[] orders =
        {
            new() { kind = OrderKind.HandPacks, count = 1, flatReward = 2000, lineKey = "order_first" },
            new() { kind = OrderKind.HandPacks, count = 3, flatReward = 5000, lineKey = "order_three" },
            new() { kind = OrderKind.LabeledPacks, count = 2, flatReward = 8000, lineKey = "order_labels" },
            new() { kind = OrderKind.PerfectPacks, count = 2, flatReward = 15000, lineKey = "order_perfect" },
            new() { kind = OrderKind.TotalPacks, count = 100, flatReward = 30000, lineKey = "order_hundred" },
            new() { kind = OrderKind.PerfectPacks, count = 3, flatReward = 50000, incomeSeconds = 60, lineKey = "order_wedding" },
            new() { kind = OrderKind.TotalPacks, count = 10000, flatReward = 500000, lineKey = "order_10k" },
            new() { kind = OrderKind.PerfectPacks, count = 3, flatReward = 100000, incomeSeconds = 120, lineKey = "order_mayor" },
            new() { kind = OrderKind.TotalPacks, count = 1000000, flatReward = 5e7, lineKey = "order_million" },
            new() { kind = OrderKind.PerfectPacks, count = 5, flatReward = 1e6, incomeSeconds = 180, lineKey = "order_moon" },
            new() { kind = OrderKind.TotalPacks, count = 100000000, flatReward = 1e10, lineKey = "order_100m" },
        };
        [SerializeField] string[] repeatLineKeys = { "order_repeat_1", "order_repeat_2", "order_repeat_3", "order_repeat_4" };

        Text bubble;
        CanvasGroup bubbleGroup;
        float bubbleTimer, idleTimer = 25f, nod;
        int orderIndex;
        double orderProgress;
        OrderDef repeatOrder;
        double lastMilestone;

        public int OrderIndex => orderIndex;
        public double OrderProgress => orderProgress;
        public OrderDef CurrentOrder => orderIndex < orders.Length ? orders[orderIndex] : repeatOrder ??= MakeRepeat();

        void Awake()
        {
            Instance = this;
            BuildBubble();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            DeliveryChute.HandPackSold += OnHandPack;
            UpgradeStateHook(true);
        }

        void OnDisable()
        {
            DeliveryChute.HandPackSold -= OnHandPack;
            UpgradeStateHook(false);
        }

        void Start()
        {
            UpgradeStateHook(true);
            if (Wallet.Instance != null) lastMilestone = Milestone(Wallet.Instance.PackagesSold);
            Say(Loc.Get(CurrentOrder.lineKey, NumberFormat.Short(CurrentOrder.count)), 7f);
        }

        bool hooked;
        void UpgradeStateHook(bool on)
        {
            var up = UpgradeState.Instance;
            if (up == null || on == hooked) return;
            hooked = on;
            if (on) up.LevelUp += OnLevelUp; else up.LevelUp -= OnLevelUp;
        }

        void OnLevelUp(StageId s, int lv)
        {
            if (lv == 2) Say(Loc.Get("buyer_first_machine"), 5f);
            else if (lv == 4) Say(Loc.Get("buyer_mega"), 5f);
        }

        void OnHandPack(PackBag bag, double price, PackGrade grade)
        {
            string key = grade switch
            {
                PackGrade.Perfect => "buyer_perfect_",
                PackGrade.Good => "buyer_good_",
                PackGrade.Under => "buyer_under_",
                _ => "buyer_over_",
            };
            Say(Loc.Get(key + Random.Range(1, 4)), 4f);
            nod = 1f;

            var o = CurrentOrder;
            bool counts = o.kind switch
            {
                OrderKind.HandPacks => true,
                OrderKind.PerfectPacks => grade == PackGrade.Perfect,
                OrderKind.LabeledPacks => bag.IsLabeled,
                _ => false,
            };
            if (counts) { orderProgress++; CheckOrder(); }
        }

        void Update()
        {
            var w = Wallet.Instance;
            if (w != null)
            {
                if (CurrentOrder.kind == OrderKind.TotalPacks)
                {
                    orderProgress = w.PackagesSold;
                    CheckOrder();
                }
                double m = Milestone(w.PackagesSold);
                if (m > lastMilestone)
                {
                    lastMilestone = m;
                    Say(Loc.Get("buyer_milestone", NumberFormat.Short(m)), 5f);
                }
            }

            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                idleTimer = Random.Range(45f, 90f);
                if (bubbleTimer <= 0f) Say(Loc.Get("buyer_idle_" + Random.Range(1, 9)), 6f);
            }

            bubbleTimer -= Time.deltaTime;
            if (bubbleGroup != null) bubbleGroup.alpha = Mathf.Clamp01(bubbleTimer * 3f);
            nod = Mathf.MoveTowards(nod, 0f, Time.deltaTime * 2f);
            if (bubbleAnchor != null && Camera.main != null)
            {
                Vector3 d = bubbleAnchor.position - Camera.main.transform.position; d.y = 0;
                if (d.sqrMagnitude > 0.01f) bubbleAnchor.rotation = Quaternion.LookRotation(d);
            }
        }

        Quaternion headRest;
        Animator anim;
        bool headInit;

        // Gật đầu cộng thêm lên tư thế đầu: chạy sau Animator để không bị động tác đứng yên ghi đè
        void LateUpdate()
        {
            if (head == null) return;
            if (!headInit) { headInit = true; headRest = head.localRotation; anim = GetComponentInChildren<Animator>(); }
            Quaternion baseRot = anim != null && anim.isActiveAndEnabled ? head.localRotation : headRest;
            head.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(Time.time * 18f) * 15f * nod, Mathf.Sin(Time.time * 0.7f) * 10f, 0f);
        }

        static double Milestone(double packs)
        {
            if (packs < 10) return 0;
            return Math.Pow(10, Math.Floor(Math.Log10(packs)));
        }

        void CheckOrder()
        {
            var o = CurrentOrder;
            if (orderProgress < o.count) return;
            double reward = o.flatReward + HUD.AutoRate * (Wallet.Instance != null ? Wallet.Instance.AutoPackPrice : 0) * o.incomeSeconds;
            if (Wallet.Instance != null) Wallet.Instance.AddBonus(reward);
            Toasts.Show(Loc.Get("order_done", NumberFormat.Money(reward)), 5f);
            Sfx.PlayUI("order_done");
            Say(Loc.Get("buyer_order_thanks"), 4f);
            if (orderIndex < orders.Length) orderIndex++;
            else repeatOrder = MakeRepeat();
            orderProgress = CurrentOrder.kind == OrderKind.TotalPacks && Wallet.Instance != null ? Wallet.Instance.PackagesSold : 0;
            Invoke(nameof(AnnounceNext), 4.5f);
        }

        void AnnounceNext() => Say(Loc.Get(CurrentOrder.lineKey, NumberFormat.Short(CurrentOrder.count)), 7f);

        OrderDef MakeRepeat()
        {
            var kind = Random.value < 0.6f ? OrderKind.PerfectPacks : OrderKind.LabeledPacks;
            return new OrderDef
            {
                kind = kind,
                count = kind == OrderKind.PerfectPacks ? 3 : 4,
                flatReward = 20000,
                incomeSeconds = 150,
                lineKey = repeatLineKeys[Random.Range(0, repeatLineKeys.Length)],
            };
        }

        /// <summary>Chữ mô tả đơn hàng cho HUD.</summary>
        public string OrderText()
        {
            var o = CurrentOrder;
            string what = Loc.Get("order_kind_" + o.kind.ToString().ToLowerInvariant(), NumberFormat.Short(o.count));
            string prog = o.kind == OrderKind.TotalPacks
                ? $"{NumberFormat.Short(Math.Min(orderProgress, o.count))}/{NumberFormat.Short(o.count)}"
                : $"{orderProgress:0}/{o.count:0}";
            return Loc.Get("order_hud", what, prog);
        }

        public void Say(string text, float seconds)
        {
            if (bubble == null) return;
            bubble.text = text;
            bubbleTimer = seconds;
            Sfx.Play("buyer_talk", transform.position + Vector3.up * 1.6f, 0.5f, Random.Range(0.9f, 1.2f));
        }

        void BuildBubble()
        {
            if (bubbleAnchor == null) return;
            var canvasGo = new GameObject("Bubble");
            canvasGo.transform.SetParent(bubbleAnchor, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)canvasGo.transform;
            rt.sizeDelta = new Vector2(620, 220);
            rt.localScale = Vector3.one * 0.0022f;
            bubbleGroup = canvasGo.AddComponent<CanvasGroup>();
            var bg = UIFactory.NewImage("Bg", rt, new Color(1f, 0.98f, 0.92f, 0.95f), UIFactory.Rounded);
            bg.rectTransform.Stretch();
            bubble = UIFactory.NewText("Text", rt, 38, UIFactory.Ink);
            bubble.rectTransform.Stretch(18);
            bubble.resizeTextForBestFit = true;
            bubble.resizeTextMinSize = 20;
            bubble.resizeTextMaxSize = 40;
            bubble.verticalOverflow = VerticalWrapMode.Truncate;
        }

        // ---- Lưu / tải ----
        public void Load(int index, double progress)
        {
            orderIndex = Mathf.Clamp(index, 0, orders.Length);
            orderProgress = progress;
        }
    }
}
