using UnityEngine;

namespace Seedlionaire.Input
{
    /// <summary>
    /// Các "lệnh" mà logic game nhận từ người chơi.
    /// Logic game chỉ đọc interface này, không đọc chuột/phím trực tiếp.
    /// Sau này làm mobile chỉ cần viết thêm một lớp khác (chạm, kéo) cũng implement interface này.
    /// </summary>
    public interface IPlayerCommands
    {
        /// <summary>Hướng đi: x = trái/phải, y = tới/lui. Độ dài 0..1.</summary>
        Vector2 Move { get; }

        /// <summary>Lượng xoay góc nhìn trong frame này (đã nhân độ nhạy).</summary>
        Vector2 Look { get; }

        /// <summary>Đang giữ nút chính (nhặt vật / bấm vào máy).</summary>
        bool PrimaryHeld { get; }

        /// <summary>Vừa bấm nút chính trong frame này.</summary>
        bool PrimaryPressed { get; }

        /// <summary>Đang giữ nút "dùng" (bấm máy, cắt cây...).</summary>
        bool UseHeld { get; }

        /// <summary>Vừa bấm nút "dùng" trong frame này.</summary>
        bool UsePressed { get; }

        /// <summary>Đang giữ nút "nghiêng" vật trên tay (để đổ).</summary>
        bool TiltHeld { get; }

        /// <summary>Vừa bấm "ném" trong frame này.</summary>
        bool ThrowPressed { get; }

        /// <summary>Đẩy vật đang cầm ra xa (+) hoặc kéo lại gần (-) trong frame này.</summary>
        float HoldDistanceDelta { get; }

        /// <summary>Vừa bấm mở/đóng bảng nâng cấp.</summary>
        bool MenuPressed { get; }

        /// <summary>Vừa bấm tạm dừng / quay lại.</summary>
        bool PausePressed { get; }
    }
}
