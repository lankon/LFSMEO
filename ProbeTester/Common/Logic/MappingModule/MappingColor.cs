using System;
using System.Drawing;

using ProbeTester.Base.MappingModule;

namespace ProbeTester.Logic.MappingModule
{
    /// <summary>
    /// 建立單一測試項目的色階，依每筆量測值累計區間數量。
    /// </summary>
    public class MappingColor
    {
        public MappingColor(MappingCondition condition)
        {
            double start, end, step;  // 色階起點、終點及間距
            if (!TryGetNumber(condition.Start, out start) || !TryGetNumber(condition.End, out end) ||
                !TryGetNumber(condition.Step, out step))
                throw new InvalidOperationException("Please Enter Valid Draw Condition");
            if (start > end)
                throw new InvalidOperationException("Start Large Than End");
            if (step <= 0 || (end - start) / step > 10000)
                throw new InvalidOperationException("Step must be positive and produce at most 10000 intervals.");

            int count = (int)((end - start) / step) + 2;  // 含低於下限及高於上限的顏色
            Colors = new Color[count];
            Counts = new int[count];
            Limits = new double[count - 1];
            for (int i = 0; i < count; i++)
            {
                int hue = i * 360 / count;  // 色相角度
                Colors[i] = Color.FromArgb(HueToRGB(hue + 120), HueToRGB(hue), HueToRGB(hue - 120));
                if (i < Limits.Length)
                    Limits[i] = start + i * step;
            }
        }

        #region parameter
        public Color[] Colors { get; }   // 區間顏色
        public double[] Limits { get; }  // 相鄰色階的分界值
        public int[] Counts { get; }     // 各區間資料筆數
        #endregion

        #region private function
        private bool TryGetNumber(string text, out double value)
        {
            return double.TryParse(text, out value) && !double.IsNaN(value) && !double.IsInfinity(value);
        }
        private int HueToRGB(int hue)
        {
            hue = (hue + 360) % 360;
            if (hue < 60)
                return 255 * hue / 60;
            if (hue < 180)
                return 255;
            if (hue < 240)
                return 255 * (240 - hue) / 60;
            return 0;
        }
        #endregion

        #region public function
        public Color AddValue(string text, string item)
        {
            double value;  // 晶粒量測值
            if (!TryGetNumber(text, out value))
                throw new InvalidOperationException($"Invalid test value: {item}");

            // 沿用原本的分色規則，最後一個正常區間包含上限。
            if (Limits.Length == 1)
                return Color.Black;

            int index = Array.BinarySearch(Limits, value);  // 分界值或插入位置
            index = index < 0 ? ~index : Math.Min(index + 1, Limits.Length - 1);
            Counts[index]++;
            return Colors[index];
        }
        #endregion
    }
}
