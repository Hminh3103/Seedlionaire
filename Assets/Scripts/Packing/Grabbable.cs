using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Đánh dấu một vật có thể cầm lên bằng tay (túi, muỗng, hũ mè...).
    /// Vật cần có Rigidbody để chạy vật lý thật khi đang cầm.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour
    {
        [Tooltip("Vật nặng thì đi theo tay chậm hơn. 1 = bình thường.")]
        [Range(0.1f, 1f)] public float handling = 1f;

        public Rigidbody Body { get; private set; }
        public bool IsHeld { get; set; }

        void Awake() => Body = GetComponent<Rigidbody>();
    }
}
