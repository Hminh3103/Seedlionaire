using Seedlionaire.Core;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Nghiêng vật chứa đủ nhiều thì hạt mè chảy ra từ mép thấp nhất của miệng.
    /// Càng đầy thì chỉ cần nghiêng ít là chảy; nghiêng càng sâu chảy càng nhanh.
    /// </summary>
    [RequireComponent(typeof(SeedContainer))]
    public class Pourer : MonoBehaviour
    {
        [SerializeField] float maxRate = 70f;          // gam/giây
        [SerializeField] float gramsPerPellet = 2f;
        [SerializeField] float emptyThreshold = 105f;  // độ nghiêng bắt đầu chảy khi gần hết
        [SerializeField] float fullThreshold = 40f;    // độ nghiêng bắt đầu chảy khi đầy
        [SerializeField] float rampDegrees = 45f;

        SeedContainer container;
        Rigidbody body;
        float pending;
        float pourSoundTimer;

        public bool IsPouring { get; private set; }

        void Awake()
        {
            container = GetComponent<SeedContainer>();
            body = GetComponentInParent<Rigidbody>();
        }

        void FixedUpdate()
        {
            IsPouring = false;
            if (!container.open || container.Grams <= 0.01f || SeedPelletPool.Instance == null) return;

            float tilt = container.PourAngle;
            float threshold = Mathf.Lerp(emptyThreshold, fullThreshold, container.FillRatio);
            if (tilt < threshold) return;

            IsPouring = true;
            float rate = maxRate * Mathf.Clamp01((tilt - threshold) / rampDegrees + 0.15f);
            pending += container.Remove(rate * Time.fixedDeltaTime);

            Vector3 lip = LipPoint(out Vector3 outward);
            Vector3 baseVel = body != null ? body.GetPointVelocity(lip) : Vector3.zero;
            while (pending >= gramsPerPellet || (container.Grams <= 0.01f && pending > 0.01f))
            {
                float g = Mathf.Min(gramsPerPellet, pending);
                pending -= g;
                Vector3 jitter = Random.insideUnitSphere * 0.006f;
                Vector3 vel = baseVel + outward * Random.Range(0.15f, 0.35f) + Random.insideUnitSphere * 0.08f;
                SeedPelletPool.Instance.Spawn(lip + outward * 0.012f + jitter, vel, g, container);
            }

            pourSoundTimer -= Time.fixedDeltaTime;
            if (pourSoundTimer <= 0f)
            {
                pourSoundTimer = 0.12f;
                Sfx.Play("seed_pour", lip, 0.35f, Random.Range(0.9f, 1.1f));
            }
        }

        /// <summary>Điểm mép miệng thấp nhất (nơi hạt chảy ra) và hướng chảy ra ngoài.</summary>
        Vector3 LipPoint(out Vector3 outwardWorld)
        {
            if (container.mouthKind == SeedContainer.MouthKind.Front)
            {
                // Muỗng máng: mè trượt ra ở mũi, theo hướng mũi đang chĩa và rơi xuống.
                Vector3 fwd = transform.forward;
                outwardWorld = (Vector3.ProjectOnPlane(fwd, Vector3.up).normalized * 0.6f + Vector3.down * 0.4f).normalized;
                if (float.IsNaN(outwardWorld.x)) outwardWorld = Vector3.down;
                return transform.TransformPoint(container.spoutLocal);
            }
            Vector3 down = Vector3.ProjectOnPlane(Vector3.down, transform.up);
            if (down.sqrMagnitude < 1e-6f) down = transform.forward;
            down.Normalize();
            Vector3 local = transform.InverseTransformDirection(down);
            local.y = 0f;
            local.Normalize();
            Vector2 half = container.mouthHalfSize;
            float tx = Mathf.Abs(local.x) > 1e-4f ? half.x / Mathf.Abs(local.x) : float.MaxValue;
            float tz = Mathf.Abs(local.z) > 1e-4f ? half.y / Mathf.Abs(local.z) : float.MaxValue;
            float t = Mathf.Min(tx, tz);
            Vector3 lipLocal = new(local.x * t, container.rimHeight, local.z * t);
            outwardWorld = down;
            return transform.TransformPoint(lipLocal);
        }
    }
}
