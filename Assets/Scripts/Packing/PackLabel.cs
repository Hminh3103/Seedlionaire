using Seedlionaire.Core;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Nhãn dán: cầm lên, chạm vào túi là dính. Dính vào mặt nào thì nằm phẳng trên mặt đó.
    /// </summary>
    [RequireComponent(typeof(Grabbable))]
    public class PackLabel : MonoBehaviour
    {
        [SerializeField] float stickMinSpeed = 0.05f;

        bool stuck;

        void OnCollisionEnter(Collision c)
        {
            if (stuck) return;
            var bag = c.rigidbody != null ? c.rigidbody.GetComponent<PackBag>() : null;
            if (bag == null || bag.IsLabeled) return;
            if (c.relativeVelocity.magnitude < stickMinSpeed && !GetComponent<Grabbable>().IsHeld) return;

            ContactPoint contact = c.GetContact(0);
            // Pháp tuyến hướng từ túi ra ngoài (contact.normal hướng về phía nhãn).
            Vector3 normal = contact.normal;
            StickTo(bag, contact.point, normal);
        }

        void StickTo(PackBag bag, Vector3 point, Vector3 outward)
        {
            stuck = true;
            var grab = GetComponent<Grabbable>();
            grab.ForceRelease();
            Destroy(grab);
            Destroy(GetComponent<Rigidbody>());
            foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;

            // Đặt nhãn sát mặt túi, mặt nhãn (trục Z) hướng ra ngoài, giữ "đầu" nhãn theo trục đứng của túi.
            Vector3 up = Vector3.ProjectOnPlane(bag.transform.up, outward);
            if (up.sqrMagnitude < 1e-4f) up = bag.transform.forward;
            transform.SetPositionAndRotation(point + outward * 0.003f, Quaternion.LookRotation(-outward, up));
            transform.SetParent(bag.transform, true);
            bag.AttachLabel(this);
            Sfx.Play("label_stick", point, 0.8f, Random.Range(0.95f, 1.1f));
        }
    }
}
