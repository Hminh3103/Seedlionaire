using Seedlionaire.Packing;
using UnityEngine;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Tâm ngắm tạm thời cho bản thử: chấm nhỏ giữa màn hình, to lên khi nhìn vào vật cầm được.
    /// Sẽ thay bằng UI thật ở giai đoạn sau.
    /// </summary>
    public class Crosshair : MonoBehaviour
    {
        [SerializeField] HandGrabber grabber;

        Texture2D dot;

        void Awake()
        {
            if (grabber == null) grabber = FindFirstObjectByType<HandGrabber>();
            dot = Texture2D.whiteTexture;
        }

        void OnGUI()
        {
            if (Cursor.lockState != CursorLockMode.Locked) return;

            bool active = grabber != null && (grabber.Hovered != null || grabber.Held != null);
            float size = active ? 12f : 5f;
            GUI.color = active ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect((Screen.width - size) / 2f, (Screen.height - size) / 2f, size, size), dot);
        }
    }
}
