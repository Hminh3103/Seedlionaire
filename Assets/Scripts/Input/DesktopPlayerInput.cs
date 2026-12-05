using Seedlionaire.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Seedlionaire.Input
{
    /// <summary>
    /// Lớp input cho PC: đọc chuột + bàn phím qua Input System (bộ Project-wide Actions,
    /// file Assets/InputSystem_Actions.inputactions) rồi đổi thành IPlayerCommands.
    /// Đây là chỗ DUY NHẤT trong game đọc chuột/phím.
    /// </summary>
    public class DesktopPlayerInput : MonoBehaviour, IPlayerCommands
    {
        public static float LookSensitivity = 0.12f;

        [SerializeField, Tooltip("Mỗi nấc cuộn chuột đẩy/kéo vật bao nhiêu mét.")]
        float scrollStep = 0.1f;

        InputAction moveAction, lookAction, grabAction, useAction, tiltAction, throwAction,
            holdDistanceAction, menuAction, pauseAction;

        bool Playing => PlayerFocus.Playing;

        public Vector2 Move => Playing ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => Playing ? lookAction.ReadValue<Vector2>() * LookSensitivity : Vector2.zero;
        public bool PrimaryHeld => Playing && grabAction.IsPressed();
        public bool PrimaryPressed => Playing && grabAction.WasPressedThisFrame() && !justLocked;
        public bool UseHeld => Playing && useAction.IsPressed();
        public bool UsePressed => Playing && useAction.WasPressedThisFrame();
        public bool TiltHeld => Playing && tiltAction.IsPressed();
        public bool ThrowPressed => Playing && throwAction.WasPressedThisFrame();
        public bool MenuPressed => menuAction.WasPressedThisFrame();
        public bool PausePressed => pauseAction.WasPressedThisFrame();

        public float HoldDistanceDelta
        {
            get
            {
                if (!Playing) return 0f;
                float scroll = holdDistanceAction.ReadValue<float>();
                // Chuột Windows trả 120 cho mỗi nấc cuộn; ta chỉ cần biết hướng.
                return Mathf.Approximately(scroll, 0f) ? 0f : Mathf.Sign(scroll) * scrollStep;
            }
        }

        bool justLocked; // cú click để khóa chuột không tính là "nhặt"

        void Awake()
        {
            var actions = InputSystem.actions;
            moveAction = actions.FindAction("Player/Move", true);
            lookAction = actions.FindAction("Player/Look", true);
            grabAction = actions.FindAction("Player/Grab", true);
            useAction = actions.FindAction("Player/Interact", true);
            tiltAction = actions.FindAction("Player/Tilt", true);
            throwAction = actions.FindAction("Player/Throw", true);
            holdDistanceAction = actions.FindAction("Player/HoldDistance", true);
            menuAction = actions.FindAction("Player/Menu", true);
            pauseAction = actions.FindAction("Player/Pause", true);
            LookSensitivity = PlayerPrefs.GetFloat("look_sensitivity", LookSensitivity);
        }

        void OnEnable() => InputSystem.actions.FindActionMap("Player", true).Enable();

        void Start() => PlayerFocus.Apply();

        void OnApplicationFocus(bool focus)
        {
            if (focus) PlayerFocus.Apply();
        }

        void Update()
        {
            justLocked = false;
            // Click vào cửa sổ game để khóa chuột lại (khi không mở menu).
            if (!PlayerFocus.InMenu && Cursor.lockState != CursorLockMode.Locked &&
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                PlayerFocus.Apply();
                justLocked = true;
            }
        }
    }
}
