using UnityEngine;

namespace Seedlionaire.Upgrades
{
    /// <summary>Bộ phận quay của máy (bánh xe, cánh quạt, trống đập). Quay theo trục local.</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 180f;
        [Tooltip("Lắc lên xuống (m) cho máy trông như đang chạy.")]
        public float bob = 0f;
        public float bobSpeed = 12f;

        Vector3 rest;
        void Awake() => rest = transform.localPosition;

        void Update()
        {
            transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
            if (bob > 0f) transform.localPosition = rest + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * bobSpeed)) * bob);
        }
    }
}
