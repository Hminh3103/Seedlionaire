using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Vùng "miệng hứng" (trigger) bên trong túi / muỗng / thùng. Hạt mè rơi vào vùng này thì
    /// được cộng vào vật chứa.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SeedCatcher : MonoBehaviour
    {
        [SerializeField] MonoBehaviour receiver; // SeedContainer hoặc SeedSource

        public ISeedReceiver Receiver => receiver as ISeedReceiver;
        public MonoBehaviour ReceiverBehaviour => receiver;

        public void SetReceiver(MonoBehaviour r) => receiver = r;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (receiver == null) receiver = GetComponentInParent<SeedContainer>();
        }
    }
}
