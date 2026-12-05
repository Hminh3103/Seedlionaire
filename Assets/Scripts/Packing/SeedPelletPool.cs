using System.Collections.Generic;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Kho chứa sẵn các hạt mè để dùng lại, tránh tạo/xóa liên tục (đỡ giật).
    /// Hết hạt rảnh thì lấy lại hạt cũ nhất đang nằm trên bàn.
    /// </summary>
    public class SeedPelletPool : MonoBehaviour
    {
        public static SeedPelletPool Instance { get; private set; }

        [SerializeField] int maxPellets = 400;
        [SerializeField] float pelletSize = 0.014f;
        [SerializeField] float pelletMass = 0.003f;
        [SerializeField, Tooltip("Hạt rơi vãi nằm bao lâu thì biến mất.")] float lifetime = 8f;
        [SerializeField] Material pelletMaterial;
        [SerializeField] PhysicsMaterial pelletPhysics;

        readonly Stack<SeedPellet> free = new();
        readonly List<SeedPellet> all = new();

        void Awake()
        {
            Instance = this;
            int seedsLayer = LayerMask.NameToLayer("Seeds");
            if (seedsLayer >= 0) Physics.IgnoreLayerCollision(seedsLayer, seedsLayer, true);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public SeedPellet Spawn(Vector3 position, Vector3 velocity, float grams, MonoBehaviour source)
        {
            SeedPellet p;
            if (free.Count > 0) p = free.Pop();
            else if (all.Count < maxPellets) p = Create();
            else p = Oldest();
            p.Launch(position, velocity, grams, source, lifetime);
            return p;
        }

        public void Return(SeedPellet p)
        {
            if (!free.Contains(p)) free.Push(p);
        }

        SeedPellet Oldest()
        {
            SeedPellet oldest = all[0];
            foreach (var p in all) if (p.Age > oldest.Age) oldest = p;
            oldest.Despawn();
            free.Pop();
            return oldest;
        }

        SeedPellet Create()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SeedPellet";
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(pelletSize, pelletSize * 0.6f, pelletSize);
            int seedsLayer = LayerMask.NameToLayer("Seeds");
            if (seedsLayer >= 0) go.layer = seedsLayer;
            if (pelletMaterial != null) go.GetComponent<MeshRenderer>().sharedMaterial = pelletMaterial;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = go.GetComponent<SphereCollider>();
            if (pelletPhysics != null) col.sharedMaterial = pelletPhysics;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = pelletMass;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearDamping = 0.2f;
            rb.angularDamping = 1f;
            var pellet = go.AddComponent<SeedPellet>();
            go.SetActive(false);
            all.Add(pellet);
            return pellet;
        }
    }
}
