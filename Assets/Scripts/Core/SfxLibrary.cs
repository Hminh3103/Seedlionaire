using System;
using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Thư viện âm thanh: mỗi "id" (vd. "seal", "seed_tick") ứng với vài file âm thanh, phát ngẫu nhiên một cái.
    /// </summary>
    [CreateAssetMenu(menuName = "Seedlionaire/Sfx Library", fileName = "SfxLibrary")]
    public class SfxLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume = 1f;
        }

        public Entry[] entries = Array.Empty<Entry>();
    }
}
