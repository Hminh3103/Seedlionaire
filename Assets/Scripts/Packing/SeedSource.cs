using System;
using System.Collections.Generic;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Thùng mè đã rang, nơi múc mè ra để đóng gói. Có mặt mè lên xuống theo lượng còn lại.
    /// Hạt mè đổ ngược vào thùng thì được nhận lại (không mất).
    /// Gốc tọa độ ở giữa đáy thùng.
    /// </summary>
    public class SeedSource : MonoBehaviour, ISeedReceiver
    {
        static readonly List<SeedSource> all = new();
        public static IReadOnlyList<SeedSource> All => all;

        [Tooltip("Không bao giờ hết mè (dùng cho bản thử).")]
        public bool infinite;
        [Tooltip("Lượng mè hiển thị đầy thùng (gam).")]
        public float visualCapacity = 5000f;
        public Vector3 innerSize = new(0.44f, 0.27f, 0.39f);
        public float innerBottom = 0.03f;
        public Transform surfaceVisual;

        double grams;
        public double Grams => grams;
        public event Action Changed;

        void OnEnable() { all.Add(this); UpdateVisual(); }
        void OnDisable() => all.Remove(this);

        public float SurfaceLocalY
        {
            get
            {
                float ratio = infinite ? 0.7f : Mathf.Clamp01((float)(grams / visualCapacity));
                return innerBottom + innerSize.y * ratio;
            }
        }

        [Tooltip("Còn mè là muỗng chạm đáy thùng múc được, dù lớp mè mỏng (m).")]
        public float minScoopDepth = 0.08f;

        /// <summary>Điểm (trong lòng muỗng) có đang ngập trong mè không.
        /// Khi mè còn ít, mặt mè thật rất thấp nên coi như lớp mè dày ít nhất minScoopDepth,
        /// để muỗng chạm đáy vẫn vét được tới hạt cuối cùng.</summary>
        public bool IsBelowSurface(Vector3 worldPoint)
        {
            if (!infinite && grams <= 0.01) return false;
            Vector3 p = transform.InverseTransformPoint(worldPoint);
            float surface = Mathf.Max(SurfaceLocalY, innerBottom + minScoopDepth);
            return Mathf.Abs(p.x) < innerSize.x * 0.5f && Mathf.Abs(p.z) < innerSize.z * 0.5f &&
                   p.y > innerBottom - 0.02f && p.y < surface;
        }

        public float Take(float want)
        {
            if (infinite) return want;
            float got = (float)Math.Min(want, grams);
            if (got <= 0f) return 0f;
            grams -= got;
            UpdateVisual();
            Changed?.Invoke();
            return got;
        }

        public float Receive(float g) { Add(g); return g; }

        public void Add(double g)
        {
            if (g <= 0) return;
            grams += g;
            UpdateVisual();
            Changed?.Invoke();
        }

        public void SetGrams(double g) { grams = Math.Max(0, g); UpdateVisual(); Changed?.Invoke(); }

        void UpdateVisual()
        {
            if (surfaceVisual == null) return;
            float y = SurfaceLocalY;
            bool show = infinite || grams > 0.5;
            surfaceVisual.gameObject.SetActive(show);
            float h = Mathf.Max(0.015f, y - innerBottom);
            surfaceVisual.localScale = new Vector3(innerSize.x, h, innerSize.z);
            surfaceVisual.localPosition = new Vector3(0f, innerBottom + h * 0.5f, 0f);
        }
    }
}
