using System;
using Seedlionaire.Economy;
using UnityEngine;

namespace Seedlionaire.Upgrades
{
    /// <summary>
    /// Người chơi đã mua những gì: cấp của từng công đoạn, số máy song song, cấp thương hiệu.
    /// </summary>
    public class UpgradeState : MonoBehaviour
    {
        public static UpgradeState Instance { get; private set; }

        [SerializeField] ProductionConfig config;

        public ProductionConfig Config => config;
        readonly int[] level = new int[5];
        readonly int[] units = { 1, 1, 1, 1, 1 };
        public int BrandLevel { get; private set; }

        public event Action Changed;
        /// <summary>(công đoạn, cấp mới) khi vừa lên cấp.</summary>
        public event Action<StageId, int> LevelUp;

        void Awake()
        {
            Instance = this;
            if (config == null) config = ScriptableObject.CreateInstance<ProductionConfig>();
        }

        void Start() => ApplyBrand();

        void OnDestroy() { if (Instance == this) Instance = null; }

        public int Level(StageId s) => level[(int)s];
        public int Units(StageId s) => units[(int)s];
        public bool IsAutomated(StageId s) => level[(int)s] >= 2;
        public bool IsMaxLevel(StageId s) => level[(int)s] >= ProductionConfig.LevelCount;

        public ProductionConfig.LevelDef CurrentDef(StageId s) =>
            level[(int)s] > 0 ? config.Stage(s).levels[level[(int)s] - 1] : null;

        public ProductionConfig.LevelDef NextDef(StageId s) =>
            IsMaxLevel(s) ? null : config.Stage(s).levels[level[(int)s]];

        /// <summary>Làm tay nhanh gấp mấy lần.</summary>
        public float ManualMult(StageId s)
        {
            float m = 1f;
            for (int i = 0; i < level[(int)s]; i++) m = Mathf.Max(m, config.Stage(s).levels[i].manualMult);
            return m;
        }

        /// <summary>Sản lượng tự động (gam/giây) của công đoạn.</summary>
        public double AutoRate(StageId s)
        {
            var def = CurrentDef(s);
            if (def == null || def.autoGramsPerSec <= 0) return 0;
            return def.autoGramsPerSec * units[(int)s];
        }

        public double NextLevelCost(StageId s) => NextDef(s)?.cost ?? double.PositiveInfinity;

        public bool CanExpand(StageId s) => IsAutomated(s);

        public double ExpansionCost(StageId s)
        {
            var def = CurrentDef(s);
            if (def == null || !CanExpand(s)) return double.PositiveInfinity;
            var st = config.Stage(s);
            return def.cost * st.expansionCostFactor * Math.Pow(st.expansionGrowth, units[(int)s] - 1);
        }

        public double NextBrandCost => BrandLevel < config.brand.Length ? config.brand[BrandLevel].cost : double.PositiveInfinity;
        public ProductionConfig.BrandDef NextBrand => BrandLevel < config.brand.Length ? config.brand[BrandLevel] : null;

        public double BrandMultiplier
        {
            get
            {
                double m = 1;
                for (int i = 0; i < BrandLevel && i < config.brand.Length; i++) m *= config.brand[i].mult;
                return m;
            }
        }

        public bool TryBuyLevel(StageId s)
        {
            if (IsMaxLevel(s) || Wallet.Instance == null || !Wallet.Instance.TrySpend(NextLevelCost(s))) return false;
            level[(int)s]++;
            LevelUp?.Invoke(s, level[(int)s]);
            Changed?.Invoke();
            return true;
        }

        public bool TryBuyExpansion(StageId s)
        {
            if (!CanExpand(s) || Wallet.Instance == null || !Wallet.Instance.TrySpend(ExpansionCost(s))) return false;
            units[(int)s]++;
            Changed?.Invoke();
            return true;
        }

        public bool TryBuyBrand()
        {
            if (NextBrand == null || Wallet.Instance == null || !Wallet.Instance.TrySpend(NextBrandCost)) return false;
            BrandLevel++;
            ApplyBrand();
            Changed?.Invoke();
            return true;
        }

        void ApplyBrand()
        {
            if (Wallet.Instance != null) Wallet.Instance.PriceMultiplier = BrandMultiplier;
        }

        // ---- Lưu / tải ----
        public int[] SaveLevels() => (int[])level.Clone();
        public int[] SaveUnits() => (int[])units.Clone();

        public void Load(int[] levels, int[] unitCounts, int brandLevel)
        {
            for (int i = 0; i < 5; i++)
            {
                level[i] = levels != null && i < levels.Length ? Mathf.Clamp(levels[i], 0, ProductionConfig.LevelCount) : 0;
                units[i] = unitCounts != null && i < unitCounts.Length ? Mathf.Max(1, unitCounts[i]) : 1;
            }
            BrandLevel = Mathf.Clamp(brandLevel, 0, config.brand.Length);
            ApplyBrand();
            Changed?.Invoke();
        }

        /// <summary>Cho kiểm thử / cheat trong Editor.</summary>
        public void DebugSetLevel(StageId s, int lv, int unitCount = 1)
        {
            level[(int)s] = Mathf.Clamp(lv, 0, ProductionConfig.LevelCount);
            units[(int)s] = Mathf.Max(1, unitCount);
            LevelUp?.Invoke(s, level[(int)s]);
            Changed?.Invoke();
        }
    }
}
