using System;
using UnityEngine;

namespace Seedlionaire.Upgrades
{
    /// <summary>Năm công đoạn của dây chuyền mè.</summary>
    public enum StageId { Harvest = 0, Thresh = 1, Winnow = 2, Roast = 3, Pack = 4 }

    /// <summary>
    /// Toàn bộ số liệu nâng cấp: giá, tốc độ, hệ số. Sửa trong Inspector để cân bằng.
    /// Có thể chỉnh trong Tools/balance.json, chạy Tools/balance_sim.py để xem thời gian chơi,
    /// rồi bấm menu Seedlionaire > Apply Balance JSON để ghi số vào đây.
    /// </summary>
    [CreateAssetMenu(menuName = "Seedlionaire/Production Config", fileName = "ProductionConfig")]
    public class ProductionConfig : ScriptableObject
    {
        public const int LevelCount = 4; // Dụng cụ, Máy, Dây chuyền, Siêu dây chuyền (cấp 0 = tay không)

        [Serializable]
        public class LevelDef
        {
            public string nameKey;
            public string descKey;
            public double cost;
            [Tooltip("Làm tay nhanh/nhiều gấp mấy lần (từ cấp Dụng cụ trở lên).")]
            public float manualMult = 1f;
            [Tooltip("Một máy chạy tự động được bao nhiêu gam/giây (0 = chưa tự động).")]
            public double autoGramsPerSec;
        }

        [Serializable]
        public class StageDef
        {
            public StageId id;
            public string nameKey;
            [Tooltip("Giá mua thêm máy = giá cấp hiện tại × hệ số này × growth^(số máy đã có - 1).")]
            public float expansionCostFactor = 0.5f;
            public float expansionGrowth = 1.2f;
            public LevelDef[] levels = new LevelDef[LevelCount];
        }

        [Serializable]
        public class BrandDef
        {
            public string nameKey;
            public double cost;
            public float mult = 1.5f;
        }

        public StageDef[] stages = new StageDef[5];
        public BrandDef[] brand = Array.Empty<BrandDef>();

        [Header("Làm tay (cấp 0)")]
        [Tooltip("Một bó mè cắt tay chứa bao nhiêu gam hạt.")]
        public float bundleGrams = 300f;
        [Tooltip("Mỗi cú đập mè tay được bao nhiêu gam.")]
        public float threshGramsPerClick = 30f;
        [Tooltip("Sàng sảy tay: gam/giây khi giữ nút.")]
        public float winnowGramsPerSec = 60f;
        [Tooltip("Rang tay: gam/giây khi giữ nút đảo.")]
        public float roastGramsPerSec = 50f;
        [Tooltip("Game mới: thùng mè rang có sẵn bao nhiêu gam.")]
        public double startBinGrams = 300;
        [Tooltip("Cây mè mọc lại sau bao nhiêu giây.")]
        public float plantRegrowSeconds = 25f;

        [Header("Kho chứa giữa các công đoạn")]
        [Tooltip("Mỗi kho chứa tối thiểu bao nhiêu gam.")]
        public double minBufferGrams = 3000;
        [Tooltip("Kho chứa được bao nhiêu giây sản lượng của công đoạn trước.")]
        public double bufferSeconds = 120;

        public StageDef Stage(StageId id) => stages[(int)id];
    }
}
