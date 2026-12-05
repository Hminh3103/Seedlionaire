using System;
using System.IO;
using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>Dữ liệu được lưu xuống máy (file JSON trong thư mục persistentDataPath).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public double money, packagesSold, handPacked, spilledGrams, lifetimeMoney;
        public int[] levels;
        public int[] units;
        public int brandLevel;
        public double[] buffers;
        public long savedUtcTicks;
        public bool endingSeen;
        public int orderIndex;
        public double orderProgress;
        public double playSeconds;
    }

    /// <summary>Đọc/ghi file lưu. Ghi ra file tạm rồi mới thay file cũ để không hỏng khi tắt máy đột ngột.</summary>
    public static class SaveSystem
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static bool HasSave => File.Exists(FilePath);

        public static void Write(SaveData data)
        {
            try
            {
                data.savedUtcTicks = DateTime.UtcNow.Ticks;
                string json = JsonUtility.ToJson(data, true);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak");
                else File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Không lưu được: " + e.Message);
            }
        }

        public static SaveData Read()
        {
            foreach (var path in new[] { FilePath, FilePath + ".bak" })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                    if (data != null) return data;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Save] File lưu {path} bị lỗi: {e.Message}");
                }
            }
            return null;
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
                if (File.Exists(FilePath + ".bak")) File.Delete(FilePath + ".bak");
            }
            catch (Exception e) { Debug.LogWarning("[Save] Không xóa được: " + e.Message); }
        }
    }
}
