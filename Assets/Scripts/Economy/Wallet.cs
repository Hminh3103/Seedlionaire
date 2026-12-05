using System;
using UnityEngine;

namespace Seedlionaire.Economy
{
    /// <summary>
    /// Tiền và tổng số gói đã bán. Dùng double vì số có thể lên hàng tỷ.
    /// </summary>
    public class Wallet : MonoBehaviour
    {
        public static Wallet Instance { get; private set; }

        [SerializeField] EconomyConfig config;

        public EconomyConfig Config => config;
        public double Money { get; private set; }
        public double PackagesSold { get; private set; }
        public double HandPackedCount { get; private set; }
        public double SeedsSpilledGrams { get; private set; }
        public double LifetimeMoney { get; private set; }

        public bool GoalReached => PackagesSold >= config.goalPackages;
        public double GoalProgress => Math.Min(1d, PackagesSold / config.goalPackages);

        /// <summary>Mỗi lần bán: (số gói, tiền nhận được, bán tay hay tự động).</summary>
        public event Action<double, double, bool> Sold;
        public event Action Changed;
        public event Action GoalJustReached;

        void Awake()
        {
            Instance = this;
            if (config == null) config = ScriptableObject.CreateInstance<EconomyConfig>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Sell(double packages, double money, bool byHand)
        {
            if (packages <= 0) return;
            bool wasReached = GoalReached;
            PackagesSold += packages;
            Money += money;
            LifetimeMoney += money;
            if (byHand) HandPackedCount += packages;
            Sold?.Invoke(packages, money, byHand);
            Changed?.Invoke();
            if (!wasReached && GoalReached) GoalJustReached?.Invoke();
        }

        /// <summary>Tiền thưởng (đơn hàng...), không tính là bán gói.</summary>
        public void AddBonus(double amount)
        {
            if (amount <= 0) return;
            Money += amount;
            LifetimeMoney += amount;
            Changed?.Invoke();
        }

        public bool TrySpend(double amount)
        {
            if (amount > Money) return false;
            Money -= amount;
            Changed?.Invoke();
            return true;
        }

        public void AddSpill(double grams) => SeedsSpilledGrams += grams;

        /// <summary>Giá một gói làm tay theo chất lượng.</summary>
        public double PriceForHandPack(float grams, bool labeled, out PackGrade grade)
        {
            float diff = Mathf.Abs(grams - config.targetGrams);
            float accuracy = Mathf.Clamp01(1f - diff / (config.gramsTolerance * 2f)); // lệch tolerance = 50%
            double price = config.basePackPrice * accuracy * PriceMultiplier * config.testPriceMultiplier;
            if (labeled) price *= config.labelBonus;

            if (diff < 3f && labeled) { grade = PackGrade.Perfect; price *= config.perfectBonus; }
            else if (diff < 10f) grade = PackGrade.Good;
            else if (grams < config.targetGrams) grade = PackGrade.Under;
            else grade = PackGrade.Over;
            return Math.Max(0, price);
        }

        /// <summary>Hệ số giá chung (tăng theo nâng cấp "thương hiệu", mặc định 1).</summary>
        public double PriceMultiplier { get; set; } = 1d;

        public double AutoPackPrice => config.basePackPrice * PriceMultiplier * config.testPriceMultiplier;

        // ---- Lưu / tải ----
        public void Load(double money, double sold, double hand, double spilled, double lifetime)
        {
            Money = money; PackagesSold = sold; HandPackedCount = hand; SeedsSpilledGrams = spilled; LifetimeMoney = lifetime;
            Changed?.Invoke();
        }
    }

    public enum PackGrade { Perfect, Good, Under, Over }
}
