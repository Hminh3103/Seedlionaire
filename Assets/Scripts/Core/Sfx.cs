using System;
using System.Collections.Generic;
using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Phát âm thanh 3D tại một vị trí: Sfx.Play("seal", pos). Không có thư viện thì im lặng (không lỗi).
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx instance;

        [SerializeField] SfxLibrary library;
        [SerializeField] int voices = 24;

        public static float MasterVolume = 1f;

        readonly Dictionary<string, SfxLibrary.Entry> map = new();
        AudioSource[] sources;
        int next;

        void Awake()
        {
            instance = this;
            MasterVolume = PlayerPrefs.GetFloat("sfx_volume", 1f);
            if (library != null)
                foreach (var e in library.entries)
                    if (!string.IsNullOrEmpty(e.id)) map[e.id] = e;
            sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                var go = new GameObject("Voice" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.minDistance = 1f;
                s.maxDistance = 25f;
                s.rolloffMode = AudioRolloffMode.Linear;
                sources[i] = s;
            }
            StartAmbience();
        }

        // Âm thanh nền (gió, chim) phát lặp lại, không định vị 3D.
        AudioSource ambience;
        float ambienceVolume;

        void StartAmbience()
        {
            if (!map.TryGetValue("amb_farm", out var e) || e.clips == null || e.clips.Length == 0 || e.clips[0] == null) return;
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = e.clips[0];
            ambience.loop = true;
            ambience.spatialBlend = 0f;
            ambienceVolume = e.volume;
            ambience.volume = ambienceVolume * MasterVolume;
            ambience.Play();
        }

        void Update()
        {
            if (ambience != null) ambience.volume = ambienceVolume * MasterVolume;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        public static void Play(string id, Vector3 position, float volume = 1f, float pitch = 1f) =>
            instance?.PlayInternal(id, position, volume, pitch, true);

        /// <summary>Âm thanh 2D (giao diện).</summary>
        public static void PlayUI(string id, float volume = 1f, float pitch = 1f) =>
            instance?.PlayInternal(id, Vector3.zero, volume, pitch, false);

        void PlayInternal(string id, Vector3 position, float volume, float pitch, bool spatial)
        {
            if (!map.TryGetValue(id, out var e) || e.clips == null || e.clips.Length == 0) return;
            var clip = e.clips[UnityEngine.Random.Range(0, e.clips.Length)];
            if (clip == null) return;
            var s = sources[next];
            next = (next + 1) % sources.Length;
            s.transform.position = position;
            s.spatialBlend = spatial ? 1f : 0f;
            s.pitch = pitch;
            s.volume = Mathf.Clamp01(volume * e.volume * MasterVolume);
            s.clip = clip;
            s.Play();
        }
    }
}
