using System;
using System.Globalization;

namespace Seedlionaire.Core
{
    /// <summary>
    /// Hiển thị số lớn dạng rút gọn theo ngôn ngữ: "1,2 triệu", "3,4 tỷ" / "1.2 million", "3.4 billion".
    /// </summary>
    public static class NumberFormat
    {
        static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
        static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");

        static CultureInfo Culture => Loc.IsVietnamese ? Vi : En;

        /// <summary>Số đầy đủ có dấu phân cách nghìn (dưới 1 triệu), trên đó thì rút gọn.</summary>
        public static string Short(double value)
        {
            double abs = Math.Abs(value);
            if (abs < 1_000_000d) return Math.Floor(value).ToString("#,0", Culture);

            string[] unitKeys = { "num_million", "num_billion", "num_trillion", "num_quadrillion" };
            double[] units = { 1e6, 1e9, 1e12, 1e15 };
            int i = units.Length - 1;
            while (i > 0 && abs < units[i]) i--;
            double scaled = value / units[i];
            string number = scaled >= 100 ? scaled.ToString("0", Culture)
                : scaled >= 10 ? scaled.ToString("0.#", Culture)
                : scaled.ToString("0.##", Culture);
            return number + " " + Loc.Get(unitKeys[i]);
        }

        /// <summary>Số đầy đủ, luôn có dấu phân cách nghìn (vd. bộ đếm 1.000.000.000).</summary>
        /// <summary>Phần trăm theo ngôn ngữ (0,0012 → "0,12" hoặc "0.12"). Nhỏ thì hiện nhiều số lẻ hơn.</summary>
        public static string Percent(double fraction) =>
            (fraction * 100d).ToString(fraction < 0.01 ? "0.0000" : "0.00", Culture);

        /// <summary>Hệ số nhân, vd. 1,5 (VI) hoặc 1.5 (EN).</summary>
        public static string Mult(double value) => value.ToString("0.##", Culture);

        public static string Full(double value) => Math.Floor(value).ToString("#,0", Culture);

        public static string Money(double value) => Loc.Get("money_format", Short(value));

        public static string Rate(double perSecond)
        {
            if (perSecond >= 10) return Short(perSecond);
            return perSecond.ToString("0.##", Culture);
        }

        public static string Duration(double seconds)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            if (t.TotalHours >= 1) return Loc.Get("time_hm", (int)t.TotalHours, t.Minutes);
            if (t.TotalMinutes >= 1) return Loc.Get("time_ms", t.Minutes, t.Seconds);
            return Loc.Get("time_s", t.Seconds);
        }
    }
}
