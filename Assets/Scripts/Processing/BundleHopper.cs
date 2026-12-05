using Seedlionaire.Core;
using Seedlionaire.Harvest;
using Seedlionaire.Packing;
using Seedlionaire.UI;
using UnityEngine;

namespace Seedlionaire.Processing
{
    /// <summary>
    /// Miệng máy đập: thả bó mè vào là bó được tính vào kho chờ đập.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BundleHopper : MonoBehaviour
    {
        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var bundle = rb.GetComponent<SesameBundle>();
            if (bundle == null || bundle.Consumed || ProductionLine.Instance == null) return;
            bundle.Consumed = true;
            ProductionLine.Instance.AddBundle(bundle.Grams);
            Sfx.Play("bundle_drop", transform.position, 0.9f);
            WorldPopups.Show(transform.position + Vector3.up * 0.6f, Loc.Get("bundle_added", NumberFormat.Short(bundle.Grams)), PopupStyle.Good);
            rb.GetComponent<Grabbable>()?.ForceRelease();
            Destroy(rb.gameObject);
        }
    }
}
