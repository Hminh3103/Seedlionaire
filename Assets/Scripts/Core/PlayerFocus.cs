using System;
using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Người chơi đang "ở trong game" (chuột khóa, điều khiển nhân vật) hay đang mở menu.
    /// Menu nào mở thì gọi Push, đóng thì gọi Pop. Còn ít nhất một menu mở thì chuột được thả ra.
    /// </summary>
    public static class PlayerFocus
    {
        static int openMenus;

        public static bool InMenu => openMenus > 0;
        public static event Action Changed;

        public static void Push() { openMenus++; Apply(); }
        public static void Pop() { openMenus = Mathf.Max(0, openMenus - 1); Apply(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { openMenus = 0; Changed = null; }

        public static void Apply()
        {
            bool locked = !InMenu && Application.isFocused;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            Changed?.Invoke();
        }

        public static bool Playing => !InMenu && Cursor.lockState == CursorLockMode.Locked;
    }
}
