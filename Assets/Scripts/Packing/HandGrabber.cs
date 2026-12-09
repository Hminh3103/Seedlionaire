using Seedlionaire.Core;
using Seedlionaire.Input;
using UnityEngine;

namespace Seedlionaire.Packing
{
    /// <summary>
    /// "Bàn tay" của người chơi:
    /// - giữ chuột trái để cầm vật đang nhìn vào, thả ra để đặt xuống;
    /// - giữ chuột phải để nghiêng vật về phía trước (đổ mè);
    /// - cuộn chuột để đưa vật ra xa/lại gần; F để ném.
    ///
    /// Vật đang cầm vẫn là vật lý thật: ta không dịch chuyển thẳng nó tới tay, mà đặt vận tốc
    /// để nó "bay" về điểm giữ. Nhờ vậy nó vẫn va vào bàn, đẩy được vật khác, và có độ lắc nhẹ.
    /// </summary>
    public class HandGrabber : MonoBehaviour
    {
        [SerializeField] Transform viewCamera;
        [SerializeField] float reach = 2.5f;
        [SerializeField] float minHoldDistance = 0.45f;
        [SerializeField] float maxHoldDistance = 2f;
        [SerializeField, Tooltip("Vật đuổi theo điểm giữ nhanh cỡ nào.")] float followStrength = 15f;
        [SerializeField, Tooltip("Tốc độ tối đa khi vật bay theo tay (m/s), tránh xuyên tường.")] float maxFollowSpeed = 10f;
        [SerializeField, Tooltip("Lực ném (m/s).")] float throwSpeed = 6f;
        [SerializeField, Tooltip("Kéo quá xa khỏi điểm giữ thì tuột tay (m).")] float breakDistance = 1.2f;
        [SerializeField, Tooltip("Nghiêng tối đa khi giữ chuột phải (độ).")] float maxTilt = 135f;
        [SerializeField, Tooltip("Tốc độ nghiêng (độ/giây).")] float tiltSpeed = 110f;

        IPlayerCommands commands;
        Grabbable held;
        float holdDistance;
        Quaternion heldRotationOffset; // giữ nguyên hướng vật so với hướng nhìn lúc nhặt
        float savedAngularDamping;
        float tilt;
        LayerMask mask = ~0;

        public Grabbable Held => held;
        public float Tilt => tilt;

        /// <summary>Vật đang nằm trong tầm và dưới tâm ngắm (null nếu không có). Dùng cho tâm ngắm.</summary>
        public Grabbable Hovered { get; private set; }

        void Awake()
        {
            commands = GetComponentInParent<IPlayerCommands>();
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>().transform;
            int seeds = LayerMask.NameToLayer("Seeds");
            if (seeds >= 0) mask &= ~(1 << seeds);
            mask &= ~(1 << PlayerLayer.Apply(this));
            var interactor = GetComponent<Interactor>();
            if (interactor != null) interactor.HandBusy = () => held != null || Hovered != null;
        }

        void Update()
        {
            if (held != null && (held.Body == null || !held.isActiveAndEnabled)) Forget();

            Hovered = held == null ? FindTarget() : null;

            if (held == null)
            {
                tilt = 0f;
                if (commands.PrimaryPressed && Hovered != null) Pick(Hovered);
                return;
            }

            if (!commands.PrimaryHeld) { Drop(Vector3.zero); return; }
            if (commands.ThrowPressed) { Drop(viewCamera.forward * throwSpeed); return; }

            holdDistance = Mathf.Clamp(holdDistance + commands.HoldDistanceDelta, minHoldDistance, maxHoldDistance);
            float limit = held.maxTilt > 0f ? held.maxTilt : maxTilt;
            float targetTilt = commands.TiltHeld ? limit : 0f;
            tilt = Mathf.MoveTowards(tilt, targetTilt, tiltSpeed * Time.deltaTime);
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

            // Xoay: giữ vật hướng theo camera như lúc nhặt, cộng thêm độ nghiêng về phía trước.
            Quaternion yaw = Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f);
            Vector3 right = yaw * Vector3.right;
            Quaternion targetRot = Quaternion.AngleAxis(tilt, right) * yaw * heldRotationOffset;
            Quaternion delta = targetRot * Quaternion.Inverse(rb.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) > 0.01f && !float.IsNaN(axis.x) && !float.IsInfinity(axis.x))
                rb.angularVelocity = Vector3.ClampMagnitude(axis.normalized * (angle * Mathf.Deg2Rad * followStrength * 0.6f), 20f);
            else
                rb.angularVelocity = Vector3.zero;
        }

        Grabbable FindTarget()
        {
            if (!Physics.Raycast(viewCamera.position, viewCamera.forward, out RaycastHit hit, reach,
                    mask, QueryTriggerInteraction.Ignore))
                return null;
            return hit.rigidbody != null ? hit.rigidbody.GetComponent<Grabbable>() : null;
        }

        void Pick(Grabbable target)
        {
            held = target;
            held.IsHeld = true;
            held.ReleaseRequested += Forget;
            Rigidbody rb = held.Body;
            holdDistance = Mathf.Clamp(Vector3.Distance(viewCamera.position, rb.worldCenterOfMass),
                minHoldDistance, maxHoldDistance);
            // Nhặt lên thì dựng vật thẳng đứng (chỉ giữ hướng xoay ngang) để dễ đổ.
            Quaternion yaw = Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f);
            Vector3 fwd = Vector3.ProjectOnPlane(rb.rotation * Vector3.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = yaw * Vector3.forward;
            heldRotationOffset = target.alignToView
                ? Quaternion.identity
                : Quaternion.Inverse(yaw) * Quaternion.LookRotation(fwd.normalized, Vector3.up);
            savedAngularDamping = rb.angularDamping;
            rb.angularDamping = 5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate; // cầm trên tay không bị giật hình
            Sfx.Play("grab", rb.position, 0.5f, Random.Range(0.95f, 1.1f));
        }

        void Drop(Vector3 velocity)
        {
            Rigidbody rb = held.Body;
            if (rb != null)
            {
                rb.angularDamping = savedAngularDamping;
                if (velocity != Vector3.zero) rb.linearVelocity = velocity;
            }
            Forget();
        }

        void Forget()
        {
            if (held == null) return;
            held.ReleaseRequested -= Forget;
            held.IsHeld = false;
            held = null;
            tilt = 0f;
        }
    }
}
