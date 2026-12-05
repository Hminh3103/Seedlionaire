using System;
using System.Collections.Generic;
using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Hệ thống đa ngôn ngữ đơn giản. Mọi chữ hiển thị cho người chơi đều lấy qua Loc.Get("khóa").
    /// Bảng chữ nằm ở Assets/Resources/Localization/strings.txt: mỗi dòng "khóa | tiếng Việt | tiếng Anh".
    /// Dòng bắt đầu bằng # là ghi chú. Viết \n để xuống dòng trong chữ.
    /// </summary>
    public static class Loc
    {
        public static readonly string[] Languages = { "vi", "en" };

        static Dictionary<string, string> current;
        static Dictionary<string, string> fallback;
        static string language;

        public static event Action LanguageChanged;

        public static string Language
        {
            get { EnsureLoaded(); return language; }
            set
            {
                if (value == language && current != null) return;
                language = value;
                PlayerPrefs.SetString("language", value);
                current = LoadTable(value);
                LanguageChanged?.Invoke();
            }
        }

        public static bool IsVietnamese => Language == "vi";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { current = null; fallback = null; language = null; LanguageChanged = null; }

        static void EnsureLoaded()
        {
            if (current != null) return;
            string def = Application.systemLanguage == SystemLanguage.Vietnamese ? "vi" : "en";
            language = PlayerPrefs.GetString("language", def);
            current = LoadTable(language);
        }

        static Dictionary<string, string> LoadTable(string lang)
        {
            var dict = new Dictionary<string, string>();
            int column = Array.IndexOf(Languages, lang) + 1;
            if (column <= 0) column = 2;
            var asset = Resources.Load<TextAsset>("Localization/strings");
            if (asset == null) { Debug.LogWarning("[Loc] Thiếu file Localization/strings.txt"); return dict; }
            foreach (var raw in asset.text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split('|');
                if (parts.Length <= column || string.IsNullOrEmpty(parts[column])) continue;
                dict[parts[0].Trim()] = parts[column].Trim().Replace("\\n", "\n");
            }
            return dict;
        }

        public static string Get(string key)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(key)) return "";
            if (current.TryGetValue(key, out var text)) return text;
            fallback ??= LoadTable("en");
            if (fallback.TryGetValue(key, out text)) return text;
            return "#" + key;
        }

        public static string Get(string key, params object[] args)
        {
            try { return string.Format(Get(key), args); }
            catch (FormatException) { return Get(key); }
        }

        public static bool Has(string key)
        {
            EnsureLoaded();
            return current.ContainsKey(key);
        }
    }
}
