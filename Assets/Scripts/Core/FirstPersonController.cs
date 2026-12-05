using Seedlionaire.Input;
using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Đi lại và nhìn quanh góc nhìn thứ nhất. Nhận lệnh từ IPlayerCommands.
    /// Cấu trúc: GameObject này (thân, có CharacterController) xoay trái/phải,
    /// Camera con xoay lên/xuống.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] Transform cameraPivot;
        [SerializeField] float walkSpeed = 3f;
        [SerializeField] float gravity = -20f;
        [SerializeField, Range(10f, 89f)] float maxPitch = 85f;
        [SerializeField, Tooltip("Góc cúi nhìn lúc bắt đầu (độ).")] float startPitch = 20f;

        CharacterController body;
        IPlayerCommands commands;
        float pitch;
        float verticalSpeed;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            commands = GetComponent<IPlayerCommands>();
            if (cameraPivot == null) cameraPivot = GetComponentInChildren<Camera>().transform;
            pitch = startPitch;
        }

        void Update()
        {
            // Nhìn
            Vector2 look = commands.Look;
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -maxPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            // Đi
            Vector2 move = Vector2.ClampMagnitude(commands.Move, 1f);
            Vector3 velocity = (transform.right * move.x + transform.forward * move.y) * walkSpeed;

            if (body.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f;
            verticalSpeed += gravity * Time.deltaTime;
            velocity.y = verticalSpeed;

            body.Move(velocity * Time.deltaTime);
        }
    }
}
