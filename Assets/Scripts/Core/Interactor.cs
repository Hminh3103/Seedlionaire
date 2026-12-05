using Seedlionaire.Input;
using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Tia nhìn từ camera: tìm IInteractable dưới tâm ngắm, bấm E (hoặc chuột trái) để dùng.
    /// Đặt trên Main Camera, cạnh HandGrabber.
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        [SerializeField] float reach = 2.6f;
        [SerializeField] LayerMask mask = ~0;

        IPlayerCommands commands;
        IInteractable holding;
        float holdTimer;
        bool holdDone;

        public IInteractable Hovered { get; private set; }
        public float HoldProgress => holding != null && holding.HoldDuration > 0 && !float.IsPositiveInfinity(holding.HoldDuration)
            ? holdTimer / holding.HoldDuration : 0f;

        /// <summary>Cho HandGrabber biết đang cầm vật để không bấm máy bằng chuột trái.</summary>
        public System.Func<bool> HandBusy;

        void Awake()
        {
            commands = GetComponentInParent<IPlayerCommands>();
            int seeds = LayerMask.NameToLayer("Seeds");
            if (seeds >= 0) mask &= ~(1 << seeds);
            mask &= ~(1 << PlayerLayer.Apply(this));
        }

        void Update()
        {
            Hovered = FindTarget();
            bool handBusy = HandBusy != null && HandBusy();

            bool pressed = commands.UsePressed || (commands.PrimaryPressed && !handBusy);
            bool held = commands.UseHeld || (commands.PrimaryHeld && !handBusy);

            if (holding != null && (!held || holding != Hovered))
            {
                if (!holdDone) holding.OnHoldProgress(0f);
                holding = null;
            }

            if (Hovered == null || !Hovered.CanInteract) return;

            if (Hovered.HoldDuration <= 0f)
            {
                if (pressed) Hovered.Interact();
                return;
            }

            if (holding == null && pressed)
            {
                holding = Hovered;
                holdTimer = 0f;
                holdDone = false;
            }

            if (holding != null && held && float.IsPositiveInfinity(holding.HoldDuration))
            {
                // Làm liên tục (sàng, rang...): báo thời gian mỗi frame thay vì tiến độ.
                holding.OnHoldProgress(Time.deltaTime);
                return;
            }

            if (holding != null && held && !holdDone)
            {
                holdTimer += Time.deltaTime;
                float p = Mathf.Clamp01(holdTimer / holding.HoldDuration);
                holding.OnHoldProgress(p);
                if (p >= 1f)
                {
                    holdDone = true;
                    holding.Interact();
                    holding = null;
                }
            }
        }

        IInteractable FindTarget()
        {
            if (!Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, reach, mask,
                    QueryTriggerInteraction.Ignore))
                return null;
            return hit.collider.GetComponentInParent<IInteractable>();
        }
    }
}
