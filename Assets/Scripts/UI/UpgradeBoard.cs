using Seedlionaire.Core;
using UnityEngine;

namespace Seedlionaire.UI
{
    /// <summary>Bảng gỗ trong nhà kho: bấm vào để mở bảng nâng cấp (giống phím Tab).</summary>
    public class UpgradeBoard : MonoBehaviour, IInteractable
    {
        public string Prompt => Loc.Get("prompt_board");
        public bool CanInteract => UpgradeMenu.Instance != null;
        public float HoldDuration => 0f;
        public void OnHoldProgress(float progress) { }
        public void Interact() => UpgradeMenu.Instance?.Toggle();
    }
}
