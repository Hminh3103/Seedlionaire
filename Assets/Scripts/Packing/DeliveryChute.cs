using System;
using Seedlionaire.Core;
using Seedlionaire.Economy;
using Seedlionaire.UI;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Thùng giao hàng: thả túi đã ép vào là bán. Túi chưa ép bị hất ra lại.
    /// Gắn lên một vật có Collider dạng trigger.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class DeliveryChute : MonoBehaviour
    {
        [SerializeField] Vector3 rejectPush = new(0f, 2.5f, -1.5f);

        public static event Action<PackBag, double, PackGrade> HandPackSold;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var bag = rb.GetComponent<PackBag>();
            if (bag == null)
            {
                // Không phải túi mè (muỗng, bó mè...): trả lại.
                if (rb.GetComponent<Grabbable>() != null && !rb.isKinematic)
                    rb.linearVelocity = transform.TransformDirection(rejectPush);
                return;
            }

            if (!bag.enabled) return; // đã bán rồi (túi có nhiều collider chạm cùng lúc)
            Vector3 popupAt = transform.position + Vector3.up * 0.5f;
            if (!bag.IsSealed)
            {
                rb.linearVelocity = transform.TransformDirection(rejectPush);
                WorldPopups.Show(popupAt, Loc.Get("deliver_not_sealed"), PopupStyle.Warning);
                Sfx.Play("reject", transform.position, 0.8f);
                return;
            }

            var wallet = Wallet.Instance;
            if (wallet == null) return;
            bag.enabled = false;
            double price = wallet.PriceForHandPack(bag.Grams, bag.IsLabeled, out PackGrade grade);
            wallet.Sell(1, price, true);
            HandPackSold?.Invoke(bag, price, grade);

            string gradeText = Loc.Get("grade_" + grade.ToString().ToLowerInvariant());
            string grams = Loc.Get("grams_format", Mathf.RoundToInt(bag.Grams));
            WorldPopups.Show(popupAt, $"{gradeText}\n{grams} · +{NumberFormat.Money(price)}",
                grade == PackGrade.Perfect ? PopupStyle.Great : grade == PackGrade.Good ? PopupStyle.Good : PopupStyle.Normal);
            Sfx.Play(grade == PackGrade.Perfect ? "sell_perfect" : "sell", transform.position, 1f);

            bag.GetComponent<Grabbable>()?.ForceRelease();
            Destroy(bag.gameObject);
        }
    }
}
