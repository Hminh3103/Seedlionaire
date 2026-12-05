using Seedlionaire.Input;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// "Bàn tay" của người chơi: giữ chuột trái để nhặt vật đang nhìn vào, thả ra để đặt xuống,
    /// chuột phải để ném, cuộn chuột để đưa vật ra xa/lại gần.
    ///
    /// Vật đang cầm vẫn là vật lý thật: ta không dịch chuyển thẳng nó tới tay, mà đặt vận tốc
    /// để nó "bay" về điểm giữ. Nhờ vậy nó vẫn va vào bàn, đẩy được vật khác, và có độ lắc nhẹ.
    /// </summary>
    public class HandGrabber : MonoBehaviour
    {
        [SerializeField] Transform viewCamera;
        [SerializeField] float reach = 2.5f;
        [SerializeField] float minHoldDistance = 0.5f;
        [SerializeField] float maxHoldDistance = 2f;
        [SerializeField, Tooltip("Vật đuổi theo điểm giữ nhanh cỡ nào.")] float followStrength = 15f;
        [SerializeField, Tooltip("Tốc độ tối đa khi vật bay theo tay (m/s), tránh xuyên tường.")] float maxFollowSpeed = 10f;
        [SerializeField, Tooltip("Lực ném (m/s).")] float throwSpeed = 7f;
        [SerializeField, Tooltip("Kéo quá xa khỏi điểm giữ thì tuột tay (m).")] float breakDistance = 1.2f;

        IPlayerCommands commands;
        Grabbable held;
        float holdDistance;
        Quaternion heldRotationOffset; // giữ nguyên hướng vật so với hướng nhìn lúc nhặt
        float savedAngularDamping;

        public Grabbable Held => held;

        /// <summary>Vật đang nằm trong tầm và dưới tâm ngắm (null nếu không có). Dùng cho tâm ngắm.</summary>
        public Grabbable Hovered { get; private set; }

        void Awake()
        {
            commands = GetComponentInParent<IPlayerCommands>();
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>().transform;
        }

        void Update()
        {
            Hovered = held == null ? FindTarget() : null;

            if (held == null)
            {
                if (commands.GrabHeld && Hovered != null) Pick(Hovered);
                return;
            }

            if (!commands.GrabHeld) { Drop(Vector3.zero); return; }
            if (commands.ThrowPressed) { Drop(viewCamera.forward * throwSpeed); return; }

            holdDistance = Mathf.Clamp(holdDistance + commands.HoldDistanceDelta, minHoldDistance, maxHoldDistance);
        }

        void FixedUpdate()
        {
            if (held == null) return;

            Rigidbody rb = held.Body;
            Vector3 target = viewCamera.position + viewCamera.forward * holdDistance;
            Vector3 toTarget = target - rb.worldCenterOfMass;

            if (toTarget.magnitude > breakDistance) { Drop(Vector3.zero); return; }

            // Di chuyển: vận tốc tỉ lệ với khoảng cách tới điểm giữ.
            rb.linearVelocity = Vector3.ClampMagnitude(toTarget * followStrength * held.handling, maxFollowSpeed);

            // Xoay: giữ vật hướng theo camera như lúc nhặt (chỉ xoay theo trục ngang).
            Quaternion targetRot = Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f) * heldRotationOffset;
            Quaternion delta = targetRot * Quaternion.Inverse(rb.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) > 0.01f && !float.IsNaN(axis.x))
                rb.angularVelocity = axis.normalized * (angle * Mathf.Deg2Rad * followStrength * 0.5f);
        }

        Grabbable FindTarget()
        {
            if (!Physics.Raycast(viewCamera.position, viewCamera.forward, out RaycastHit hit, reach,
                    ~0, QueryTriggerInteraction.Ignore))
                return null;
            return hit.rigidbody != null ? hit.rigidbody.GetComponent<Grabbable>() : null;
        }

        void Pick(Grabbable target)
        {
            held = target;
            held.IsHeld = true;
            Rigidbody rb = held.Body;
            holdDistance = Mathf.Clamp(Vector3.Distance(viewCamera.position, rb.worldCenterOfMass),
                minHoldDistance, maxHoldDistance);
            heldRotationOffset = Quaternion.Inverse(Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f)) * rb.rotation;
            savedAngularDamping = rb.angularDamping;
            rb.angularDamping = 5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate; // cầm trên tay không bị giật hình
        }

        void Drop(Vector3 velocity)
        {
            Rigidbody rb = held.Body;
            rb.angularDamping = savedAngularDamping;
            if (velocity != Vector3.zero) rb.linearVelocity = velocity;
            held.IsHeld = false;
            held = null;
        }
    }
}
