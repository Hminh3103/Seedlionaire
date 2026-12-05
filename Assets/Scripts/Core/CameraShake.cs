using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>Rung camera nhẹ khi có va chạm mạnh (ép túi, máy chạy...).</summary>
    public class CameraShake : MonoBehaviour
    {
        static CameraShake instance;
        public static float Strength = 1f; // 0 = tắt rung (tùy chọn trong menu)

        Vector3 rest;
        float trauma;

        void Awake()
        {
            instance = this;
            rest = transform.localPosition;
            Strength = PlayerPrefs.GetFloat("camera_shake", 1f);
        }

        void OnDestroy() { if (instance == this) instance = null; }

        public static void Kick(float amount)
        {
            if (instance != null) instance.trauma = Mathf.Min(0.15f, instance.trauma + amount * Strength);
        }

        void LateUpdate()
        {
            if (trauma <= 0.0001f) { transform.localPosition = rest; return; }
            float t = Time.time * 40f;
            Vector3 offset = new(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f);
            transform.localPosition = rest + offset * trauma * 0.5f;
            trauma = Mathf.MoveTowards(trauma, 0f, Time.deltaTime * 0.3f);
        }
    }
}
