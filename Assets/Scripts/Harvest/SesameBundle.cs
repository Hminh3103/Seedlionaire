using UnityEngine;

namespace Seedlionaire.Harvest
{
    /// <summary>Bó mè vừa cắt: vác tới máy đập. Chứa một lượng hạt (gam).</summary>
    public class SesameBundle : MonoBehaviour
    {
        public float Grams = 300f;
        public bool Consumed { get; set; }

        float age;

        void Update()
        {
            // Bó mè rơi khỏi bản đồ thì xóa cho gọn.
            age += Time.deltaTime;
            if (transform.position.y < -5f) Destroy(gameObject);
        }
    }
}
