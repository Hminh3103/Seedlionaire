using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>Pháo giấy (và mè!) bay tung tóe khi đạt 1 tỷ gói. Gắn lên một ParticleSystem.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class Confetti : MonoBehaviour
    {
        public void Burst()
        {
            var cam = Camera.main;
            if (cam != null) transform.position = cam.transform.position + cam.transform.forward * 2f + Vector3.up;
            GetComponent<ParticleSystem>().Play();
        }
    }
}
