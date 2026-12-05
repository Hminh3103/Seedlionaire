using System.Collections;
using Seedlionaire.Core;
using Seedlionaire.UI;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// Máy ép miệng túi: đặt túi vào khe, bấm cần gạt → hàm ép đập xuống, túi được ép kín.
    /// </summary>
    public class HeatSealer : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform jaw;            // thanh ép đi xuống
        [SerializeField] Vector3 zoneCenter = new(0f, 0.15f, 0f);
        [SerializeField] Vector3 zoneSize = new(0.3f, 0.3f, 0.2f);
        [SerializeField] float minGrams = 20f;
        [SerializeField] float jawTravel = 0.12f;
        [SerializeField] ParticleSystem steam;

        bool busy;
        Vector3 jawRest;

        public string Prompt => Loc.Get("prompt_sealer");
        public bool CanInteract => !busy;
        public float HoldDuration => 0f;
        public void OnHoldProgress(float progress) { }

        void Awake() { if (jaw != null) jawRest = jaw.localPosition; }

        public void Interact()
        {
            if (busy) return;
            StartCoroutine(Press());
        }

        PackBag FindBag()
        {
            var hits = Physics.OverlapBox(transform.TransformPoint(zoneCenter), zoneSize * 0.5f, transform.rotation,
                ~0, QueryTriggerInteraction.Ignore);
            PackBag best = null;
            foreach (var h in hits)
            {
                var bag = h.attachedRigidbody != null ? h.attachedRigidbody.GetComponent<PackBag>() : null;
                if (bag != null && !bag.IsSealed) { best = bag; break; }
                if (bag != null && best == null) best = bag;
            }
            return best;
        }

        IEnumerator Press()
        {
            busy = true;
            Sfx.Play("lever", transform.position, 0.7f);
            yield return MoveJaw(-jawTravel, 0.08f);

            var bag = FindBag();
            Vector3 popupAt = transform.TransformPoint(zoneCenter) + Vector3.up * 0.25f;
            if (bag == null)
            {
                Sfx.Play("clunk", transform.position, 0.8f);
                WorldPopups.Show(popupAt, Loc.Get("seal_no_bag"), PopupStyle.Warning);
            }
            else if (bag.IsSealed)
            {
                Sfx.Play("clunk", transform.position, 0.8f);
                WorldPopups.Show(popupAt, Loc.Get("seal_already"), PopupStyle.Warning);
            }
            else if (bag.Grams < minGrams)
            {
                Sfx.Play("clunk", transform.position, 0.8f);
                WorldPopups.Show(popupAt, Loc.Get("seal_too_empty"), PopupStyle.Warning);
            }
            else
            {
                bag.Seal();
                Sfx.Play("seal", transform.position, 1f, Random.Range(0.95f, 1.05f));
                if (steam != null) steam.Play();
                CameraShake.Kick(0.04f);
                WorldPopups.Show(popupAt, Loc.Get("seal_ok"), PopupStyle.Good);
            }

            yield return new WaitForSeconds(0.15f);
            yield return MoveJaw(0f, 0.2f);
            busy = false;
        }

        IEnumerator MoveJaw(float offset, float duration)
        {
            if (jaw == null) yield break;
            Vector3 from = jaw.localPosition;
            Vector3 to = jawRest + Vector3.up * offset;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                jaw.localPosition = Vector3.Lerp(from, to, t / duration);
                yield return null;
            }
            jaw.localPosition = to;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
            Gizmos.DrawCube(zoneCenter, zoneSize);
        }
    }
}
