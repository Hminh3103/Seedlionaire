using System;
using Seedlionaire.Economy;
using Seedlionaire.Packing;
using Seedlionaire.UI;
using Seedlionaire.Upgrades;
using UnityEngine;

namespace Seedlionaire.Processing
{
    /// <summary>
    /// Dòng chảy mè qua các công đoạn, tính bằng gam:
    /// [ruộng] → kho mè bó → (đập) → kho mè thô → (sàng) → kho mè sạch → (rang) → thùng mè rang → (đóng gói) → bán.
    /// Làm tay thì chuyển mè giữa các kho bằng WorkStation; máy (cấp ≥ 2) thì tự chuyển theo tốc độ.
    /// </summary>
    public class ProductionLine : MonoBehaviour
    {
        public static ProductionLine Instance { get; private set; }

        [SerializeField] SeedSource packingBin;

        double bundled, threshed, winnowed; // gam trong các kho giữa
        double packAccumulator;
        double measuredPackRate;
        double packedThisSecond;
        float rateTimer;

        UpgradeState up;
        Wallet wallet;

        /// <summary>Gam đang chờ ở đầu vào của công đoạn (Thresh/Winnow/Roast/Pack).</summary>
        public double InputOf(StageId s) => s switch
        {
            StageId.Thresh => bundled,
            StageId.Winnow => threshed,
            StageId.Roast => winnowed,
            StageId.Pack => packingBin != null ? packingBin.Grams : 0,
            _ => 0,
        };

        public SeedSource PackingBin => packingBin;
        public double MeasuredPackRate => measuredPackRate;
        public event Action<StageId, double> Processed; // (công đoạn, số gam) để hiển thị hiệu ứng

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            up = UpgradeState.Instance;
            wallet = Wallet.Instance;
            if (packingBin == null) packingBin = FindAnyObjectByType<SeedSource>();
        }

        public double Capacity(StageId inputOf)
        {
            var cfg = up != null ? up.Config : null;
            if (cfg == null) return 1e12;
            StageId upstream = (StageId)Mathf.Max(0, (int)inputOf - 1);
            double upstreamRate = up.AutoRate(upstream);
            return Math.Max(cfg.minBufferGrams, upstreamRate * cfg.bufferSeconds);
        }

        public bool IsFull(StageId inputOf) => InputOf(inputOf) >= Capacity(inputOf) - 0.5;

        // ---- Làm tay ----

        /// <summary>Mang bó mè vào máy đập (làm tay).</summary>
        public void AddBundle(double grams) => bundled += grams;

        /// <summary>Làm tay ở một công đoạn: chuyển tối đa "grams" từ kho vào sang kho ra. Trả về số gam đã làm.</summary>
        public double ManualProcess(StageId s, double grams)
        {
            double moved = Move(s, grams);
            if (moved > 0) Processed?.Invoke(s, moved);
            return moved;
        }

        double Move(StageId s, double grams)
        {
            switch (s)
            {
                case StageId.Thresh:
                {
                    double m = Math.Min(grams, bundled);
                    m = Math.Min(m, Math.Max(0, Capacity(StageId.Winnow) - threshed));
                    bundled -= m; threshed += m; return m;
                }
                case StageId.Winnow:
                {
                    double m = Math.Min(grams, threshed);
                    m = Math.Min(m, Math.Max(0, Capacity(StageId.Roast) - winnowed));
                    threshed -= m; winnowed += m; return m;
                }
                case StageId.Roast:
                {
                    double m = Math.Min(grams, winnowed);
                    if (packingBin != null) m = Math.Min(m, Math.Max(0, Capacity(StageId.Pack) - packingBin.Grams));
                    winnowed -= m;
                    packingBin?.Add(m);
                    return m;
                }
                default: return 0;
            }
        }

        // ---- Tự động ----

        void Update()
        {
            if (up == null || wallet == null) { up = UpgradeState.Instance; wallet = Wallet.Instance; return; }
            Tick(Time.deltaTime, true, 1d);

            rateTimer += Time.deltaTime;
            if (rateTimer >= 1f)
            {
                measuredPackRate = Lerp(measuredPackRate, packedThisSecond / rateTimer, measuredPackRate <= 0 ? 1 : 0.5);
                packedThisSecond = 0;
                rateTimer = 0f;
                HUD.AutoRate = up.IsAutomated(StageId.Pack) ? measuredPackRate : 0;
            }
        }

        static double Lerp(double a, double b, double t) => a + (b - a) * t;

        /// <summary>Chạy dây chuyền tự động trong dt giây. efficiency &lt; 1 khi tính bù lúc vắng mặt.</summary>
        /// <returns>Số gói đã đóng.</returns>
        public double Tick(double dt, bool live, double efficiency)
        {
            double packsMade = 0;
            // Thu hoạch tự động: máy gặt đổ thẳng vào kho mè bó.
            double harvest = up.AutoRate(StageId.Harvest) * dt * efficiency;
            if (harvest > 0)
            {
                double room = Math.Max(0, Capacity(StageId.Thresh) - bundled);
                harvest = Math.Min(harvest, room);
                bundled += harvest;
                if (live && harvest > 0) Processed?.Invoke(StageId.Harvest, harvest);
            }

            for (int i = (int)StageId.Thresh; i <= (int)StageId.Roast; i++)
            {
                var s = (StageId)i;
                double rate = up.AutoRate(s) * dt * efficiency;
                if (rate <= 0) continue;
                double moved = Move(s, rate);
                if (live && moved > 0) Processed?.Invoke(s, moved);
            }

            // Đóng gói tự động: lấy mè từ thùng, bán ngay cho người thu mua.
            double packRate = up.AutoRate(StageId.Pack) * dt * efficiency;
            if (packRate > 0 && packingBin != null)
            {
                double grams = packingBin.Take((float)Math.Min(packRate, packingBin.Grams));
                if (grams <= 0 && packingBin.Grams > 0) grams = 0;
                double perPack = wallet.Config.targetGrams;
                packAccumulator += grams / perPack;
                if (live && grams > 0) Processed?.Invoke(StageId.Pack, grams);
                if (packAccumulator >= 1)
                {
                    double packs = Math.Floor(packAccumulator);
                    packAccumulator -= packs;
                    wallet.Sell(packs, packs * wallet.AutoPackPrice, false);
                    packsMade += packs;
                    if (live) packedThisSecond += packs;
                }
            }
            return packsMade;
        }

        /// <summary>Tính bù sản lượng khi người chơi vắng mặt. Trả về số gói đóng được.</summary>
        public double SimulateOffline(double seconds, double efficiency)
        {
            if (up == null) up = UpgradeState.Instance;
            if (wallet == null) wallet = Wallet.Instance;
            if (up == null || wallet == null || seconds <= 1) return 0;
            const int steps = 400;
            double dt = seconds / steps;
            double total = 0;
            for (int i = 0; i < steps; i++) total += Tick(dt, false, efficiency);
            return total;
        }

        // ---- Lưu / tải ----
        public double[] SaveBuffers() => new[] { bundled, threshed, winnowed, packingBin != null ? packingBin.Grams : 0, packAccumulator };

        public void LoadBuffers(double[] b)
        {
            if (b == null || b.Length < 4)
            {
                // Game mới: thùng có sẵn một ít mè rang để đóng thử gói đầu tiên.
                double start = up != null ? up.Config.startBinGrams : (UpgradeState.Instance != null ? UpgradeState.Instance.Config.startBinGrams : 300);
                b = new double[] { 0, 0, 0, start, 0 };
            }
            bundled = b[0]; threshed = b[1]; winnowed = b[2];
            if (packingBin == null) packingBin = FindAnyObjectByType<SeedSource>();
            packingBin?.SetGrams(b[3]);
            if (b.Length > 4) packAccumulator = b[4];
        }

        /// <summary>Cho kiểm thử trong Editor.</summary>
        public void DebugFill(double grams) { bundled += grams; threshed += grams; winnowed += grams; packingBin?.Add(grams); }
    }
}
