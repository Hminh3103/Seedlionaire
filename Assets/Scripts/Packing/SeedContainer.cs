using System;
using System.Collections.Generic;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>Vật nhận được hạt mè rơi vào (túi, muỗng, thùng mè).</summary>
    public interface ISeedReceiver
    {
        /// <summary>Nhận tối đa "grams" gam, trả về số gam thực nhận.</summary>
        float Receive(float grams);
    }

    /// <summary>
    /// Vật chứa hạt mè: muỗng, túi. Giữ số gam bên trong và nâng/hạ khối "mè" hiển thị bên trong.
    /// Gốc tọa độ của vật chứa đặt ở giữa đáy, trục Y hướng lên miệng.
    /// </summary>
    public class SeedContainer : MonoBehaviour, ISeedReceiver
    {
        /// <summary>Top: miệng ở trên (túi). Front: muỗng xúc kiểu máng, hở đằng trước (+Z), đổ ra phía mũi.</summary>
        public enum MouthKind { Top, Front }

        static readonly List<SeedContainer> all = new();
        public static IReadOnlyList<SeedContainer> All => all;

        [Tooltip("Chứa tối đa bao nhiêu gam.")]
        public float capacity = 150f;
        [Tooltip("Miệng đang mở (nhận và đổ hạt được). Túi ép rồi thì đóng.")]
        public bool open = true;

        [Header("Kích thước lòng trong (đơn vị local, gốc ở giữa đáy)")]
        public float innerBottom = 0.01f;
        public float rimHeight = 0.2f;
        public Vector2 mouthHalfSize = new(0.07f, 0.03f);

        [Tooltip("Hạt mè rơi gần miệng sẽ được kéo nhẹ vào trong (túi bật, muỗng tắt).")]
        public bool pourAssist;

        /// <summary>Tâm miệng trong tọa độ thế giới.</summary>
        public Vector3 MouthCenter => transform.TransformPoint(new Vector3(0f, rimHeight, 0f));

        [Header("Kiểu miệng")]
        public MouthKind mouthKind = MouthKind.Top;
        [Tooltip("(Front) Điểm mép mũi muỗng, nơi mè chảy ra (local).")]
        public Vector3 spoutLocal = new(0f, 0.03f, 0.085f);
        [Tooltip("(Front) Điểm trong lòng gần mũi: ngập trong mè thì múc được (local).")]
        public Vector3 scoopProbeLocal = new(0f, 0.012f, 0.05f);

        [Header("Múc từ thùng mè")]
        public bool canScoop;
        public float scoopRate = 150f;

        [Header("Hiển thị")]
        public Transform fillVisual;
        [Tooltip("Mè hiển thị là một đống (phình theo mọi chiều) thay vì một lớp dâng lên.")]
        public bool pileVisual;

        public float Grams { get; private set; }
        public float FillRatio => capacity > 0 ? Grams / capacity : 0f;
        public bool IsFull => Grams >= capacity - 0.01f;
        public event Action Changed;

        Vector3 fillScale;

        void Awake()
        {
            if (fillVisual != null) fillScale = fillVisual.localScale;
            UpdateVisual();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public float Receive(float grams) => Add(grams);

        public float Add(float grams)
        {
            if (!open || grams <= 0f) return 0f;
            float accepted = Mathf.Min(grams, capacity - Grams);
            if (accepted <= 0f) return 0f;
            Grams += accepted;
            UpdateVisual();
            Changed?.Invoke();
            return accepted;
        }

        public float Remove(float grams)
        {
            float taken = Mathf.Min(grams, Grams);
            if (taken <= 0f) return 0f;
            Grams -= taken;
            UpdateVisual();
            Changed?.Invoke();
            return taken;
        }

        public void SetGrams(float grams)
        {
            Grams = Mathf.Clamp(grams, 0f, capacity);
            UpdateVisual();
            Changed?.Invoke();
        }

        /// <summary>Tâm miệng vật chứa trong không gian thế giới.</summary>
        public Vector3 RimCenter => transform.TransformPoint(0f, rimHeight, 0f);

        /// <summary>Độ nghiêng (độ) so với thẳng đứng.</summary>
        public float TiltAngle => Vector3.Angle(transform.up, Vector3.up);

        /// <summary>
        /// Góc "đổ": càng lớn càng dễ chảy. Miệng trên: độ nghiêng so với thẳng đứng.
        /// Muỗng máng: mũi chúc xuống bao nhiêu độ (âm khi mũi ngửa lên); lật úp thì coi như 90°.
        /// </summary>
        public float PourAngle
        {
            get
            {
                if (mouthKind == MouthKind.Top) return TiltAngle;
                if (transform.up.y < -0.2f) return 90f;
                return Mathf.Asin(Mathf.Clamp(-transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
        }

        void FixedUpdate()
        {
            if (!canScoop || !open || IsFull) return;
            Vector3 probe;
            if (mouthKind == MouthKind.Front)
            {
                // Muỗng máng: mũi ngửa quá cao hoặc lật úp thì không xúc được.
                if (PourAngle < -50f || transform.up.y < 0.2f) return;
                probe = transform.TransformPoint(scoopProbeLocal);
            }
            else
            {
                if (TiltAngle > 75f) return;
                // Miệng muỗng ngập trong thùng mè thì múc được.
                probe = transform.TransformPoint(0f, (innerBottom + rimHeight) * 0.5f, 0f);
            }
            foreach (var source in SeedSource.All)
            {
                if (!source.IsBelowSurface(probe)) continue;
                float want = Mathf.Min(scoopRate * Time.fixedDeltaTime, capacity - Grams);
                float got = source.Take(want);
                if (got > 0f) Add(got);
                break;
            }
        }

        void UpdateVisual()
        {
            if (fillVisual == null) return;
            if (pileVisual)
            {
                // Đống mè: to dần theo mọi chiều, nửa dưới chìm trong lòng máng.
                float r = Mathf.Clamp01(FillRatio);
                fillVisual.gameObject.SetActive(r > 0.005f);
                if (r <= 0.005f) return;
                float k = Mathf.Lerp(0.45f, 1f, Mathf.Sqrt(r));
                var ps = new Vector3(fillScale.x * k, fillScale.y * Mathf.Lerp(0.25f, 1f, r), fillScale.z * k);
                fillVisual.localScale = ps;
                var pp = fillVisual.localPosition; pp.y = innerBottom + ps.y * 0.45f;
                fillVisual.localPosition = pp;
                return;
            }
            float h = (rimHeight - innerBottom) * Mathf.Clamp01(FillRatio);
            bool show = h > 0.001f;
            fillVisual.gameObject.SetActive(show);
            if (!show) return;
            var s = fillScale; s.y = h;
            fillVisual.localScale = s;
            var p = fillVisual.localPosition; p.y = innerBottom + h * 0.5f;
            fillVisual.localPosition = p;
        }
    }
}
