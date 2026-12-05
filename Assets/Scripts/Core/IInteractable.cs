namespace Seedlionaire.Core
{
    /// <summary>
    /// Vật có thể "dùng" khi nhìn vào: cần gạt máy ép, chồng túi, cây mè...
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Chữ gợi ý hiện dưới tâm ngắm (đã dịch). Rỗng = không hiện.</summary>
        string Prompt { get; }

        /// <summary>Có dùng được lúc này không (vd. máy ép chưa có túi thì vẫn bấm được nhưng báo lỗi).</summary>
        bool CanInteract { get; }

        /// <summary>
        /// Giữ bao lâu (giây) thì mới tính là dùng xong. 0 = bấm một cái là xong.
        /// float.PositiveInfinity = làm liên tục khi giữ: OnHoldProgress nhận deltaTime mỗi frame, nhận 0 khi thả.
        /// </summary>
        float HoldDuration { get; }

        /// <summary>Gọi khi người chơi dùng xong (bấm, hoặc giữ đủ lâu).</summary>
        void Interact();

        /// <summary>Gọi mỗi frame khi đang giữ, progress 0..1. Dùng để rung, phát tiếng...</summary>
        void OnHoldProgress(float progress);
    }
}
