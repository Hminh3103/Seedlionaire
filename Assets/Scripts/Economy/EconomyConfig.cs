using UnityEngine;

namespace Seedlionaire.Economy
{
    /// <summary>
    /// Các con số kinh tế cơ bản. Sửa trong Inspector để cân bằng, không viết cứng trong code.
    /// </summary>
    [CreateAssetMenu(menuName = "Seedlionaire/Economy Config", fileName = "EconomyConfig")]
    public class EconomyConfig : ScriptableObject
    {
        [Header("Mục tiêu")]
        public double goalPackages = 1_000_000_000d;

        [Header("Giá bán")]
        [Tooltip("Giá một gói (đồng) khi đóng đúng chuẩn, chưa dán nhãn.")]
        public double basePackPrice = 2000d;
        [Tooltip("Khối lượng chuẩn của một gói (gam).")]
        public float targetGrams = 100f;
        [Tooltip("Lệch bao nhiêu gam thì giá còn 50%.")]
        public float gramsTolerance = 30f;
        [Tooltip("Dán nhãn thì giá nhân thêm.")]
        public float labelBonus = 1.25f;
        [Tooltip("Gói tự tay đóng 'hoàn hảo' (lệch dưới 3g, có nhãn) được thưởng thêm.")]
        public float perfectBonus = 1.5f;

        [Header("Chỉ để thử game (nhớ trả về 1 trước khi phát hành)")]
        [Tooltip("Nhân giá bán mọi gói (tay và máy). 1 = bình thường.")]
        public double testPriceMultiplier = 100d;

        [Header("Tự động lưu và vắng mặt")]
        public float autosaveSeconds = 30f;
        [Tooltip("Tính bù sản lượng tối đa bao nhiêu giờ khi vắng mặt.")]
        public float offlineCapHours = 8f;
        [Tooltip("Khi vắng mặt, dây chuyền chạy với hiệu suất bao nhiêu (0..1).")]
        [Range(0f, 1f)] public float offlineEfficiency = 0.5f;
    }
}
