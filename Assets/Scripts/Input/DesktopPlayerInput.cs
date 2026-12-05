using UnityEngine;
using UnityEngine.InputSystem;

namespace Seedlionaire.Input
{
    /// <summary>
    /// Lớp input cho PC: đọc chuột + bàn phím qua Input System (bộ Project-wide Actions,
    /// file Assets/InputSystem_Actions.inputactions) rồi đổi thành IPlayerCommands.
    /// Esc để nhả chuột, bấm chuột trái vào màn hình để khóa chuột lại.
    /// </summary>
    public class DesktopPlayerInput : MonoBehaviour, IPlayerCommands
    {
        [SerializeField, Tooltip("Độ nhạy chuột khi xoay góc nhìn.")]
        float lookSensitivity = 0.12f;

        [SerializeField, Tooltip("Mỗi nấc cuộn chuột đẩy/kéo vật bao nhiêu mét.")]
        float scrollStep = 0.1f;

        InputAction moveAction, lookAction, grabAction, throwAction, holdDistanceAction;

        public Vector2 Move => CursorLocked ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => CursorLocked ? lookAction.ReadValue<Vector2>() * lookSensitivity : Vector2.zero;
        public bool GrabHeld => CursorLocked && grabAction.IsPressed();
        public bool ThrowPressed => CursorLocked && throwAction.WasPressedThisFrame();
        public float HoldDistanceDelta
        {
            get
            {
                if (!CursorLocked) return 0f;
                float scroll = holdDistanceAction.ReadValue<float>();
                // Chuột Windows trả 120 cho mỗi nấc cuộn; ta chỉ cần biết hướng.
                return Mathf.Approximately(scroll, 0f) ? 0f : Mathf.Sign(scroll) * scrollStep;
            }
        }

        static bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        void Awake()
        {
            var actions = InputSystem.actions;
            moveAction = actions.FindAction("Player/Move", true);
            lookAction = actions.FindAction("Player/Look", true);
            grabAction = actions.FindAction("Player/Grab", true);
            throwAction = actions.FindAction("Player/Throw", true);
            holdDistanceAction = actions.FindAction("Player/HoldDistance", true);
        }

        void OnEnable() => InputSystem.actions.FindActionMap("Player", true).Enable();

        void Start() => LockCursor(true);

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (CursorLocked && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                LockCursor(false);
            else if (!CursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                LockCursor(true);
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
