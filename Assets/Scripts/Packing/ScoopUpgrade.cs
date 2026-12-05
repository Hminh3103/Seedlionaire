using Seedlionaire.Upgrades;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Nâng cấp "Dụng cụ" của công đoạn đóng gói: muỗng to hơn (chứa nhiều hơn, múc nhanh hơn).
    /// </summary>
    [RequireComponent(typeof(SeedContainer))]
    public class ScoopUpgrade : MonoBehaviour
    {
        [SerializeField] Transform visualRoot;
        float baseCapacity, baseRate;
        float applied = -1f;

        void Awake()
        {
            var c = GetComponent<SeedContainer>();
            baseCapacity = c.capacity;
            baseRate = c.scoopRate;
        }

        void Update()
        {
            var up = UpgradeState.Instance;
            float mult = up != null ? up.ManualMult(StageId.Pack) : 1f;
            if (Mathf.Approximately(mult, applied)) return;
            applied = mult;
            var c = GetComponent<SeedContainer>();
            c.capacity = baseCapacity * mult;
            c.scoopRate = baseRate * mult;
            if (visualRoot != null) visualRoot.localScale = Vector3.one * (mult > 1f ? 1.35f : 1f);
        }
    }
}
