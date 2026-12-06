using UnityEngine;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Khóa game ở 60 khung/giây để mượt mà không vắt kiệt máy.
    /// - Màn hình 60/120/180/240 Hz: dùng VSync chia đôi/ba/bốn (mượt, không xé hình).
    /// - Màn hình khác (vd. 144 Hz): tắt VSync, giới hạn bằng targetFrameRate = 60.
    /// - Trong Editor: luôn dùng targetFrameRate = 60 (VSync của Game view do Unity quản lý riêng).
    /// </summary>
    public static class PerformanceSettings
    {
        public const int TargetFps = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
#if UNITY_EDITOR
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps;
#else
            double hz = Screen.currentResolution.refreshRateRatio.value;
            int divider = hz > 1 ? Mathf.RoundToInt((float)(hz / TargetFps)) : 0;
            bool exactMultiple = divider >= 1 && divider <= 4 && System.Math.Abs(hz - divider * TargetFps) < 1.5;
            if (exactMultiple)
            {
                QualitySettings.vSyncCount = divider;   // 60 Hz → 1, 120 Hz → 2, 240 Hz → 4
                Application.targetFrameRate = -1;
            }
            else
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = TargetFps;
            }
#endif
        }
    }
}
