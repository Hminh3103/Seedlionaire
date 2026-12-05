using Seedlionaire.Core;
using Seedlionaire.Economy;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Một "hạt" mè có vật lý (thực ra là một nhúm vài gam, phóng to cho dễ nhìn).
    /// Rơi vào SeedCatcher thì được hứng; rơi ra ngoài thì nằm một lúc rồi biến mất (tính là rơi vãi).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class SeedPellet : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public float Grams { get; private set; }

        float age;
        float lifetime;
        MonoBehaviour ignoreReceiver;
        float ignoreUntil;
        bool active;
        Vector3 baseScale;
        float lastTick;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            baseScale = transform.localScale;
        }

        public void Launch(Vector3 position, Vector3 velocity, float grams, MonoBehaviour source, float life)
        {
            transform.SetPositionAndRotation(position, Random.rotation);
            transform.localScale = baseScale;
            gameObject.SetActive(true);
            Body.linearVelocity = velocity;
            Body.angularVelocity = Random.insideUnitSphere * 10f;
            Grams = grams;
            ignoreReceiver = source;
            ignoreUntil = Time.time + 0.35f;
            age = 0f;
            lifetime = life;
            active = true;
        }

        void Update()
        {
            if (!active) return;
            age += Time.deltaTime;
            float fadeStart = lifetime - 0.6f;
            if (age > fadeStart)
                transform.localScale = baseScale * Mathf.Clamp01((lifetime - age) / 0.6f);
            if (age >= lifetime || transform.position.y < -3f)
            {
                Wallet.Instance?.AddSpill(Grams);
                Despawn();
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (!active || c.relativeVelocity.sqrMagnitude < 0.5f || Time.time - lastTick < 0.05f) return;
            lastTick = Time.time;
            Sfx.Play("seed_tick", transform.position, 0.25f, Random.Range(0.8f, 1.4f));
        }

        void OnTriggerEnter(Collider other) => TryCatch(other);
        void OnTriggerStay(Collider other) => TryCatch(other);

        void TryCatch(Collider other)
        {
            if (!active) return;
            var catcher = other.GetComponent<SeedCatcher>();
            if (catcher == null || catcher.Receiver == null) return;
            if (catcher.ReceiverBehaviour == ignoreReceiver && Time.time < ignoreUntil) return;
            float got = catcher.Receiver.Receive(Grams);
            if (got <= 0f) return; // túi đầy: hạt nảy ra ngoài
            Grams -= got;
            if (Grams <= 0.01f) Despawn();
        }

        public void Despawn()
        {
            active = false;
            gameObject.SetActive(false);
            SeedPelletPool.Instance?.Return(this);
        }

        public bool IsActive => active;
        public float Age => age;
    }
}
