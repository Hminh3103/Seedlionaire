using System;
using System.Collections;
using Seedlionaire.Core;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Túi mè: đổ mè vào → ép miệng (máy ép) → dán nhãn → thả vào cổng giao hàng.
    /// </summary>
    [RequireComponent(typeof(SeedContainer))]
    public class PackBag : MonoBehaviour
    {
        [SerializeField] GameObject openTop;    // phần miệng túi khi còn mở (ẩn khi ép)
        [SerializeField] GameObject sealedTop;  // đường ép nhăn nhúm (hiện khi ép)
        [SerializeField] Transform squashRoot;  // phần thân túi để làm hiệu ứng nảy

        public SeedContainer Container { get; private set; }
        public bool IsSealed { get; private set; }
        public bool IsLabeled => Label != null;
        public PackLabel Label { get; private set; }
        public float Grams => Container.Grams;

        public static event Action<PackBag> AnySealed;

        void Awake()
        {
            Container = GetComponent<SeedContainer>();
            Container.pourAssist = true;
            if (sealedTop != null) sealedTop.SetActive(false);
            Container.Changed += OnFillChanged;
        }

        float lastBounce;
        void OnFillChanged()
        {
            if (Time.time - lastBounce < 0.08f) return;
            lastBounce = Time.time;
            Bounce(0.06f);
        }

        public bool CanSeal => !IsSealed;

        public void Seal()
        {
            if (IsSealed) return;
            IsSealed = true;
            Container.open = false;
            if (openTop != null) openTop.SetActive(false);
            if (sealedTop != null) sealedTop.SetActive(true);
            Bounce(0.2f);
            AnySealed?.Invoke(this);
        }

        public void AttachLabel(PackLabel label)
        {
            Label = label;
            Bounce(0.12f);
        }

        public void Bounce(float amount)
        {
            if (squashRoot == null || !isActiveAndEnabled) return;
            StopAllCoroutines();
            StartCoroutine(BounceRoutine(amount));
        }

        IEnumerator BounceRoutine(float amount)
        {
            float t = 0f;
            const float duration = 0.25f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(t / duration * Mathf.PI * 2f) * (1f - t / duration) * amount;
                squashRoot.localScale = new Vector3(1f + k, 1f - k, 1f + k);
                yield return null;
            }
            squashRoot.localScale = Vector3.one;
        }
    }
}
