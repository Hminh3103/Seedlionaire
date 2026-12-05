using System.Collections.Generic;
using Seedlionaire.Core;
using Seedlionaire.Upgrades;
using UnityEngine;

namespace Seedlionaire.Harvest
{
    /// <summary>
    /// Cây mè: chín thì giữ E để cắt, rơi ra một bó mè. Sau đó mọc lại.
    /// Khi thu hoạch đã tự động, cây tự "bị gặt" ngẫu nhiên cho đẹp mắt (sản lượng do ProductionLine tính).
    /// </summary>
    public class SesamePlant : MonoBehaviour, IInteractable
    {
        static readonly List<SesamePlant> all = new();
        public static IReadOnlyList<SesamePlant> All => all;

        [SerializeField] Transform stalks;          // phần thân cây (co lại khi bị cắt, lớn dần khi mọc)
        [SerializeField] GameObject bundlePrefab;
        [SerializeField] float cutSeconds = 0.7f;

        float growth = 1f;        // 0..1, 1 = chín
        Vector3 fullScale;
        float shake;
        CapsuleCollider col;
        float colHeight, colRadius;

        public bool IsRipe => growth >= 1f;

        void Awake()
        {
            if (stalks != null) fullScale = stalks.localScale;
            col = GetComponent<CapsuleCollider>();
            if (col != null) { colHeight = col.height; colRadius = col.radius; }
            growth = Random.Range(0.85f, 1f) >= 0.9f ? 1f : Random.Range(0.6f, 1f);
            UpdateVisual();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        float Regrow => UpgradeState.Instance != null ? UpgradeState.Instance.Config.plantRegrowSeconds : 25f;
        float Mult => UpgradeState.Instance != null ? UpgradeState.Instance.ManualMult(StageId.Harvest) : 1f;

        public string Prompt => IsRipe ? Loc.Get("prompt_cut") : Loc.Get("plant_growing", Mathf.RoundToInt(growth * 100));
        public bool CanInteract => IsRipe;
        public float HoldDuration => cutSeconds / Mathf.Max(1f, Mult * 0.75f);

        public void OnHoldProgress(float progress) => shake = progress;

        public void Interact()
        {
            if (!IsRipe) return;
            Cut(true);
        }

        /// <summary>Cắt cây. spawnBundle = false khi máy gặt tự động cắt (chỉ để hiển thị).</summary>
        public void Cut(bool spawnBundle)
        {
            growth = 0f;
            shake = 0f;
            Sfx.Play("cut", transform.position, spawnBundle ? 1f : 0.3f, Random.Range(0.9f, 1.1f));
            if (spawnBundle && bundlePrefab != null)
            {
                // Bó mè văng ra phía người chơi, ngoài thân cây, để nhặt được ngay.
                Vector3 toward = Random.insideUnitSphere;
                var cam = Camera.main;
                if (cam != null) toward = cam.transform.position - transform.position;
                toward.y = 0f;
                toward = toward.sqrMagnitude > 0.001f ? toward.normalized : Vector3.forward;
                var go = Instantiate(bundlePrefab, transform.position + toward * 0.6f + Vector3.up * 0.5f, Quaternion.Euler(0f, Random.Range(0, 360f), 90f));
                var b = go.GetComponent<SesameBundle>();
                if (b != null && UpgradeState.Instance != null) b.Grams = UpgradeState.Instance.Config.bundleGrams * Mult;
                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) rb.linearVelocity = Vector3.up * 1.2f + toward * 0.4f;
            }
            UpdateVisual();
        }

        void Update()
        {
            if (growth < 1f)
            {
                growth = Mathf.Min(1f, growth + Time.deltaTime / Regrow);
                UpdateVisual();
            }
            if (stalks != null && shake > 0f)
                stalks.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 50f) * 6f * shake, 0f, 0f);
            else if (stalks != null)
                stalks.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f + transform.position.x) * 2f, 0f,
                    Mathf.Sin(Time.time * 1.1f + transform.position.z) * 2f);
        }

        void UpdateVisual()
        {
            if (stalks == null) return;
            float g = Mathf.Max(0.08f, growth);
            stalks.localScale = new Vector3(fullScale.x * Mathf.Lerp(0.6f, 1f, g), fullScale.y * g, fullScale.z * Mathf.Lerp(0.6f, 1f, g));
            if (col != null)
            {
                // Va chạm co theo cây: cây vừa cắt thì thấp, không che bó mè nằm cạnh.
                col.radius = colRadius * Mathf.Lerp(0.5f, 1f, g);
                col.height = Mathf.Max(colHeight * g, col.radius * 2f);
                col.center = new Vector3(0f, col.height * 0.5f, 0f);
            }
        }
    }
}
