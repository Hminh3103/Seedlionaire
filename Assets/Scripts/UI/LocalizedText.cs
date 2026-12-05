using Seedlionaire.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>Gắn vào một Text cố định: tự đổi chữ khi người chơi đổi ngôn ngữ.</summary>
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;
        Text text;

        public void Set(string newKey)
        {
            key = newKey;
            Apply();
        }

        void Awake() => text = GetComponent<Text>();
        void OnEnable() { Loc.LanguageChanged += Apply; Apply(); }
        void OnDisable() => Loc.LanguageChanged -= Apply;

        void Apply()
        {
            if (text == null) text = GetComponent<Text>();
            if (text != null && !string.IsNullOrEmpty(key)) text.text = Loc.Get(key);
        }
    }
}
