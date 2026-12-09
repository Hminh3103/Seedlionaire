using System;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Đánh dấu một vật có thể cầm lên bằng tay (túi, muỗng, nhãn, bó mè...).
    /// Vật cần có Rigidbody để chạy vật lý thật khi đang cầm.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour
    {
        [Tooltip("Vật nặng thì đi theo tay chậm hơn. 1 = bình thường.")]
        [Range(0.1f, 1f)] public float handling = 1f;
        [Tooltip("Khóa chữ gợi ý khi nhìn vào (Loc).")]
        public string promptKey = "prompt_grab";
        [Tooltip("Nhặt lên thì xoay mặt trước (+Z) của vật về hướng đang nhìn (muỗng máng: mũi chĩa ra trước).")]
        public bool alignToView;
        [Tooltip("Giữ chuột phải thì nghiêng tối đa bao nhiêu độ. 0 = dùng mặc định của bàn tay (135°).")]
        [Range(0f, 180f)] public float maxTilt;

        public Rigidbody Body { get; private set; }
        public bool IsHeld { get; set; }

        /// <summary>Gọi khi vật bị buộc rời tay (dính vào túi, bị bán...).</summary>
        public event Action ReleaseRequested;

        void Awake() => Body = GetComponent<Rigidbody>();

        public void ForceRelease()
        {
            if (IsHeld) ReleaseRequested?.Invoke();
        }

        void OnDisable() => ForceRelease();
        void OnDestroy() => ForceRelease();
    }
}
