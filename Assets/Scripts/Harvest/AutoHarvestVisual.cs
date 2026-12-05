using Seedlionaire.Upgrades;
using UnityEngine;

namespace Seedlionaire.Harvest
{
    /// <summary>
    /// Khi thu hoạch đã tự động: máy gặt chạy qua lại trên ruộng và "gặt" những cây đang chín.
    /// Chỉ để nhìn; sản lượng thật do ProductionLine tính theo tốc độ máy.
    /// </summary>
    public class AutoHarvestVisual : MonoBehaviour
    {
        [SerializeField] Transform harvester;   // máy gặt chạy trên ruộng
        [SerializeField] Vector3 fieldMin, fieldMax;
        [SerializeField] float speed = 2.5f;

        Vector3 target;
        float cutTimer;

        void Start() => PickTarget();

        void Update()
        {
            var up = UpgradeState.Instance;
            bool on = up != null && up.IsAutomated(StageId.Harvest);
            if (harvester != null) harvester.gameObject.SetActive(on);
            if (!on || harvester == null) return;

            int lv = up.Level(StageId.Harvest);
            float spd = speed * (1f + (lv - 2) * 1.5f);
            Vector3 pos = harvester.position;
            Vector3 dir = target - pos; dir.y = 0f;
            if (dir.magnitude < 0.3f) PickTarget();
            else
            {
                harvester.position = pos + dir.normalized * Mathf.Min(dir.magnitude, spd * Time.deltaTime);
                harvester.rotation = Quaternion.Slerp(harvester.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);
            }

            // Cắt những cây chín ở gần máy gặt.
            cutTimer -= Time.deltaTime;
            if (cutTimer > 0f) return;
            cutTimer = 0.15f;
            foreach (var p in SesamePlant.All)
                if (p.IsRipe && (p.transform.position - harvester.position).sqrMagnitude < 1.2f)
                    p.Cut(false);
        }

        void PickTarget()
        {
            target = new Vector3(Random.Range(fieldMin.x, fieldMax.x), fieldMin.y, Random.Range(fieldMin.z, fieldMax.z));
        }
    }
}
