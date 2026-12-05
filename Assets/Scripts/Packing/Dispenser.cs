using System.Collections.Generic;
using Seedlionaire.Core;
using Seedlionaire.UI;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Chồng đồ: bấm vào là ra một cái mới (túi trống, nhãn dán...).
    /// Giới hạn số lượng đang có trên bàn cho đỡ bừa.
    /// </summary>
    public class Dispenser : MonoBehaviour, IInteractable
    {
        [SerializeField] GameObject prefab;
        [SerializeField] Transform spawnPoint;
        [SerializeField] int maxAlive = 6;
        [SerializeField] string promptKey = "prompt_take_bag";
        [SerializeField] string sound = "paper";

        readonly List<GameObject> alive = new();

        public string Prompt => Loc.Get(promptKey);
        public bool CanInteract => prefab != null;
        public float HoldDuration => 0f;
        public void OnHoldProgress(float progress) { }

        static bool IsUnused(GameObject g)
        {
            var grab = g.GetComponent<Grabbable>();
            if (grab == null || grab.IsHeld) return false;
            var bag = g.GetComponent<PackBag>();
            return bag == null || (bag.Grams <= 0.01f && !bag.IsSealed);
        }

        public void Interact()
        {
            alive.RemoveAll(g => g == null);
            if (alive.Count >= maxAlive)
            {
                // Dọn bớt một cái cũ chưa dùng tới (túi rỗng / nhãn chưa dán, không ai đang cầm).
                var unused = alive.Find(IsUnused);
                if (unused != null) { alive.Remove(unused); Destroy(unused); }
            }
            Transform at = spawnPoint != null ? spawnPoint : transform;
            var go = Instantiate(prefab, at.position, at.rotation);
            alive.Add(go);
            Sfx.Play(sound, at.position, 0.7f, Random.Range(0.9f, 1.1f));
        }
    }
}
