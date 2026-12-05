using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Đặt thân người chơi vào layer "Ignore Raycast" để tia nhắm (cầm, dùng) không trúng chính mình
    /// khi nhìn xuống đồ vật nằm sát chân.
    /// </summary>
    public static class PlayerLayer
    {
        public const int Layer = 2; // Ignore Raycast (layer có sẵn của Unity)

        /// <returns>Layer cần loại khỏi tia nhắm.</returns>
        public static int Apply(Component fromChild)
        {
            var body = fromChild.GetComponentInParent<CharacterController>();
            if (body != null) body.gameObject.layer = Layer;
            return Layer;
        }
    }
}
