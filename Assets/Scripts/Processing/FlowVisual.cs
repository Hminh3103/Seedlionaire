using System.Collections.Generic;
using Seedlionaire.Upgrades;
using UnityEngine;

namespace Seedlionaire.Processing
{
    /// <summary>
    /// Băng chuyền: những khối nhỏ (bao mè, gói mè) chạy từ điểm A tới điểm B.
    /// Sản lượng công đoạn càng cao thì chạy càng dày và nhanh (chỉ để nhìn, không ảnh hưởng số liệu).
    /// </summary>
    public class FlowVisual : MonoBehaviour
    {
        [SerializeField] StageId stage;
        [SerializeField] Transform from, to;
        [SerializeField] GameObject itemPrefab;
        [SerializeField] int maxItems = 24;
        [SerializeField] float arcHeight = 0f;

        readonly List<(Transform t, float k)> items = new();
        readonly Stack<Transform> pool = new();
        float spawnTimer;

        void Update()
        {
            var up = UpgradeState.Instance;
            if (up == null || from == null || to == null || itemPrefab == null) return;
            double rate = up.AutoRate(stage); // gam/giây
            float speed = 0f, interval = 999f;
            if (rate > 0)
            {
                float lg = Mathf.Log10((float)rate + 1f); // 60g/s → 1.8, 600k g/s → 5.8
                speed = Mathf.Lerp(0.6f, 4f, Mathf.InverseLerp(1.5f, 6f, lg));
                interval = Mathf.Lerp(1.2f, 0.06f, Mathf.InverseLerp(1.5f, 6f, lg));
            }

            if (rate > 0)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f && items.Count < maxItems)
                {
                    spawnTimer = interval;
                    var t = pool.Count > 0 ? pool.Pop() : Instantiate(itemPrefab, transform).transform;
                    t.gameObject.SetActive(true);
                    items.Add((t, 0f));
                }
            }

            float length = Mathf.Max(0.1f, Vector3.Distance(from.position, to.position));
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var (t, k) = items[i];
                k += Time.deltaTime * Mathf.Max(speed, 0.5f) / length;
                if (k >= 1f)
                {
                    t.gameObject.SetActive(false);
                    pool.Push(t);
                    items.RemoveAt(i);
                    continue;
                }
                items[i] = (t, k);
                Vector3 p = Vector3.Lerp(from.position, to.position, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arcHeight);
                t.position = p;
                t.rotation = Quaternion.LookRotation(to.position - from.position);
            }
        }
    }
}
