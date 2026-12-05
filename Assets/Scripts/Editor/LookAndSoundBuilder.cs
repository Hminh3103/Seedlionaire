using System.Collections.Generic;
using System.IO;
using System.Linq;
using Seedlionaire.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Seedlionaire.EditorTools.BuildKit;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Giai đoạn 4: gắn âm thanh và "lên màu" cho cảnh.
    /// - Âm thanh: file .wav trong Assets/Audio/Sfx tên dạng id_1.wav, id_2.wav… (tạo bằng Tools/sfx_gen.py).
    /// - Hình: bầu trời, hậu kỳ (màu tươi, bloom nhẹ, viền tối) cho cảm giác hoạt hình đất sét.
    /// </summary>
    public static class LookAndSoundBuilder
    {
        const string SfxFolder = "Assets/Audio/Sfx";
        const string ProfilePath = "Assets/ScriptableObjects/LookProfile.asset";
        const string SkyPath = "Assets/Materials/Sky.mat";

        // Âm lượng riêng cho từng loại (tiếng lặp nhiều thì nhỏ hơn).
        static readonly Dictionary<string, float> Volumes = new()
        {
            { "seed_tick", 0.35f }, { "seed_pour", 0.5f }, { "roast", 0.6f }, { "winnow", 0.6f },
            { "click", 0.6f }, { "buyer_talk", 0.7f }, { "paper", 0.7f }, { "amb_farm", 0.35f },
        };

        [MenuItem("Seedlionaire/Build Sfx Library")]
        public static SfxLibrary BuildSfxLibrary()
        {
            var lib = LoadOrCreateAsset<SfxLibrary>(CommonBuilder.SfxLibraryPath);
            if (!Directory.Exists(SfxFolder)) { Debug.LogWarning("Chưa có thư mục " + SfxFolder + ". Chạy Tools/sfx_gen.py trước."); return lib; }

            var groups = new SortedDictionary<string, List<AudioClip>>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SfxFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ConfigureImport(path);
                string file = Path.GetFileNameWithoutExtension(path);
                int us = file.LastIndexOf('_');
                string id = us > 0 && int.TryParse(file.Substring(us + 1), out _) ? file.Substring(0, us) : file;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!groups.TryGetValue(id, out var list)) groups[id] = list = new List<AudioClip>();
                list.Add(clip);
            }

            lib.entries = groups.Select(g => new SfxLibrary.Entry
            {
                id = g.Key,
                clips = g.Value.OrderBy(c => c.name).ToArray(),
                volume = Volumes.TryGetValue(g.Key, out var v) ? v : 0.85f,
            }).ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Seedlionaire] Thư viện âm thanh: {lib.entries.Length} loại, {groups.Sum(g => g.Value.Count)} file.");
            return lib;
        }

        static void ConfigureImport(string path)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter imp) return;
            var s = imp.defaultSampleSettings;
            if (s.loadType == AudioClipLoadType.DecompressOnLoad && imp.forceToMono) return;
            imp.forceToMono = true;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
        }

        /// <summary>Thêm bầu trời và hậu kỳ vào cảnh đang mở. Gọi từ các bộ dựng cảnh.</summary>
        public static void ApplyLook()
        {
            // Bầu trời xanh tươi.
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, SkyPath);
            }
            sky.SetColor("_SkyTint", new Color(0.45f, 0.65f, 1f));
            sky.SetColor("_GroundColor", new Color(0.55f, 0.75f, 0.45f));
            sky.SetFloat("_AtmosphereThickness", 0.75f);
            sky.SetFloat("_Exposure", 1.25f);
            sky.SetFloat("_SunSize", 0.06f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.88f, 1f);
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 120f;

            // Hậu kỳ: màu tươi hơn, bloom nhẹ, viền tối nhẹ.
            var profile = LoadOrCreateAsset<VolumeProfile>(ProfilePath);
            Ensure<Tonemapping>(profile, t => { t.mode.Override(TonemappingMode.Neutral); });
            Ensure<ColorAdjustments>(profile, c =>
            {
                c.saturation.Override(18f);
                c.contrast.Override(8f);
                c.postExposure.Override(0.15f);
            });
            Ensure<Bloom>(profile, b =>
            {
                b.intensity.Override(0.35f);
                b.threshold.Override(1.05f);
                b.scatter.Override(0.6f);
            });
            Ensure<Vignette>(profile, v =>
            {
                v.intensity.Override(0.22f);
                v.smoothness.Override(0.5f);
                v.color.Override(new Color(0.25f, 0.12f, 0.05f));
            });
            Ensure<WhiteBalance>(profile, w => { w.temperature.Override(8f); });
            EditorUtility.SetDirty(profile);

            var go = new GameObject("PostProcess");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        static void Ensure<T>(VolumeProfile profile, System.Action<T> setup) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var comp))
            {
                comp = profile.Add<T>(true);
                comp.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            comp.active = true;
            setup(comp);
            EditorUtility.SetDirty(comp);
        }
    }
}
