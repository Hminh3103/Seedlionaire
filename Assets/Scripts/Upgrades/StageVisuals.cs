using UnityEngine;

namespace Seedlionaire.Upgrades
{
    /// <summary>
    /// Hiện đúng "máy" theo cấp của công đoạn: tools[0] cho Dụng cụ, machines[1..3] cho Máy / Dây chuyền / Siêu dây chuyền.
    /// Mua thêm máy thì nhân bản máy hiện tại (tối đa maxCopies bản) dọc theo hướng copyOffset.
    /// Các bộ phận có component Spinner sẽ quay nhanh hơn khi sản lượng tăng.
    /// </summary>
    public class StageVisuals : MonoBehaviour
    {
        [SerializeField] StageId stage;
        [Tooltip("Vật hiện từ cấp 1 trở lên (dụng cụ cầm tay đặt cạnh trạm).")]
        [SerializeField] GameObject tool;
        [Tooltip("Máy của cấp 2, 3, 4 (chỉ hiện máy của cấp cao nhất).")]
        [SerializeField] GameObject[] machines = new GameObject[3];
        [SerializeField] Vector3 copyOffset = new(0f, 0f, 1.6f);
        [SerializeField] int maxCopies = 6;
        [Tooltip("Vật chỉ hiện khi còn làm tay (vd. cái chày gỗ), ẩn khi đã có máy.")]
        [SerializeField] GameObject manualOnly;

        UpgradeState up;
        int shownLevel = -1, shownCopies = -1;
        readonly System.Collections.Generic.List<GameObject> copies = new();

        void Start()
        {
            up = UpgradeState.Instance;
            if (up != null) up.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() { if (up != null) up.Changed -= Refresh; }

        void Refresh()
        {
            int lv = up != null ? up.Level(stage) : 0;
            int units = up != null ? up.Units(stage) : 1;
            int wantCopies = lv >= 2 ? Mathf.Clamp(units, 1, maxCopies) : 0;
            if (lv == shownLevel && wantCopies == shownCopies) return;

            bool levelChanged = lv != shownLevel && shownLevel >= 0;
            shownLevel = lv;
            shownCopies = wantCopies;

            if (tool != null) tool.SetActive(lv >= 1);
            if (manualOnly != null) manualOnly.SetActive(lv < 2);
            GameObject active = null;
            for (int i = 0; i < machines.Length; i++)
            {
                if (machines[i] == null) continue;
                bool on = lv - 2 == i;
                machines[i].SetActive(on);
                if (on) active = machines[i];
            }

            foreach (var c in copies) if (c != null) Destroy(c);
            copies.Clear();
            if (active != null)
            {
                for (int i = 1; i < wantCopies; i++)
                {
                    var c = Instantiate(active, active.transform.parent);
                    c.transform.localPosition = active.transform.localPosition + copyOffset * i;
                    c.name = active.name + " #" + (i + 1);
                    copies.Add(c);
                }
                if (levelChanged) StartCoroutine(PopIn(active.transform));
            }
        }

        System.Collections.IEnumerator PopIn(Transform t)
        {
            Vector3 s = t.localScale;
            for (float k = 0; k < 1f; k += Time.deltaTime * 3f)
            {
                float e = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f;
                t.localScale = new Vector3(s.x * Mathf.Lerp(0.2f, 1f, k) * e, s.y * Mathf.Lerp(0.2f, 1f, k) * e, s.z * Mathf.Lerp(0.2f, 1f, k) * e);
                yield return null;
            }
            t.localScale = s;
        }
    }
}
