using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Build bản Windows để đăng itch.io: chỉnh Player Settings, build ra Builds/Windows/,
    /// bỏ thư mục debug không cần phát hành, rồi nén thành Builds/Seedlionaire-[phiên bản]-windows.zip.
    /// </summary>
    public static class ReleaseBuilder
    {
        // Tên "công ty" quyết định thư mục lưu game (AppData/LocalLow/[công ty]/Seedlionaire).
        // Đã phát hành rồi thì ĐỪNG đổi nữa, không người chơi sẽ mất file save.
        const string CompanyName = "Seedlionaire Team";
        const string ProductName = "Seedlionaire";
        const string IconPath = "Assets/Art/Icon/GameIcon.png";
        static readonly string[] Scenes = { "Assets/Scenes/Farm.unity" };

        const string BuildRoot = "Builds";
        static string WindowsFolder => Path.Combine(BuildRoot, "Windows");

        [MenuItem("Seedlionaire/Release/Apply Release Settings")]
        public static void ApplyReleaseSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;

            // Cửa sổ: mặc định toàn màn hình kiểu cửa sổ (Alt+Enter để thoát), cho phép kéo giãn khi ở chế độ cửa sổ.
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;

            // Icon cho file .exe và thanh taskbar.
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            else
                Debug.LogWarning("[Release] Không tìm thấy icon ở " + IconPath);

            // Danh sách cảnh build: chỉ còn cảnh chính.
            var list = new EditorBuildSettingsScene[Scenes.Length];
            for (int i = 0; i < Scenes.Length; i++) list[i] = new EditorBuildSettingsScene(Scenes[i], true);
            EditorBuildSettings.scenes = list;

            AssetDatabase.SaveAssets();
            Debug.Log($"[Release] Đã áp dụng cài đặt phát hành (phiên bản {PlayerSettings.bundleVersion}).");
        }

        [MenuItem("Seedlionaire/Release/Build Windows (itch.io)")]
        public static void BuildWindows()
        {
            ApplyReleaseSettings();

            if (Directory.Exists(WindowsFolder)) Directory.Delete(WindowsFolder, true);
            Directory.CreateDirectory(WindowsFolder);

            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = Path.Combine(WindowsFolder, ProductName + ".exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None, // không bật Development Build
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[Release] Build thất bại: {report.summary.result}, {report.summary.totalErrors} lỗi.");
                return;
            }

            // Thư mục debug của Burst/IL2CPP: Unity ghi rõ "DoNotShip", không đưa cho người chơi.
            foreach (var dir in Directory.GetDirectories(WindowsFolder, "*DoNotShip*"))
                Directory.Delete(dir, true);

            string zipPath = Path.Combine(BuildRoot, $"{ProductName}-{PlayerSettings.bundleVersion}-windows.zip");
            if (File.Exists(zipPath)) File.Delete(zipPath);
            ZipFile.CreateFromDirectory(WindowsFolder, zipPath, System.IO.Compression.CompressionLevel.Optimal, false);

            double mb = new FileInfo(zipPath).Length / (1024.0 * 1024.0);
            string full = Path.GetFullPath(zipPath);
            Debug.Log($"[Release] Xong! {full} ({mb:0.0} MB, build mất {report.summary.totalTime.TotalSeconds:0}s). " +
                      "Tải file zip này lên itch.io, đánh dấu Windows.");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(full);
        }
    }
}
