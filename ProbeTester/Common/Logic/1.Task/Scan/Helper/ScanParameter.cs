using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProbeTester.Logic
{
    /// <summary>
    /// 由外部在掃描前設定的掃描參數。
    /// </summary>
    public class ScanParameter
    {
        public double CenterX { get; set; }         // 晶圓中心機械 X 座標，單位 mm
        public double CenterY { get; set; }         // 晶圓中心機械 Y 座標，單位 mm
        public double ScanRadius { get; set; }      // 掃描半徑，單位 mm
        public int ImageWidth { get; set; }         // 原始影像寬度，單位 Pixel
        public int ImageHeight { get; set; }        // 原始影像高度，單位 Pixel
        public double ScanStepX                     // X 拍攝間距，單位 mm
        {
            get
            {
                if (ImageWidth <= 0 || !(PixelSizeX > 0) || !(PitchX > 0))
                    throw new InvalidOperationException("ImageWidth、PixelSizeX 及 PitchX 必須為正數。");

                // 消除整除時的浮點誤差，再保留一個完整 Pitch 作為重疊範圍。
                double count = Math.Floor(Math.Round(ImageWidth * PixelSizeX / PitchX, 12));
                if (count < 2 || double.IsInfinity(count) || double.IsNaN(count))
                    throw new InvalidOperationException("X 軸視野至少需要容納 2 個 Pitch。");

                return (count - 1) * PitchX;
            }
        }
        public double ScanStepY                     // Y 換行間距，單位 mm
        {
            get
            {
                if (ImageHeight <= 0 || !(PixelSizeY > 0) || !(PitchY > 0))
                    throw new InvalidOperationException("ImageHeight、PixelSizeY 及 PitchY 必須為正數。");

                // 消除整除時的浮點誤差，再保留一個完整 Pitch 作為重疊範圍。
                double count = Math.Floor(Math.Round(ImageHeight * PixelSizeY / PitchY, 12));
                if (count < 2 || double.IsInfinity(count) || double.IsNaN(count))
                    throw new InvalidOperationException("Y 軸視野至少需要容納 2 個 Pitch。");

                return (count - 1) * PitchY;
            }
        }
        public double OriginX { get; set; }         // 手動指定原點機械 X 座標，單位 mm
        public double OriginY { get; set; }         // 手動指定原點機械 Y 座標，單位 mm
        public double PitchX { get; set; }          // 晶粒 X 中心間距，單位 mm
        public double PitchY { get; set; }          // 晶粒 Y 中心間距，單位 mm
        public double PixelSizeX { get; set; }      // 影像 X 每個 Pixel 對應的 mm
        public double PixelSizeY { get; set; }      // 影像 Y 每個 Pixel 對應的 mm
        public int DirectionX { get; set; } = 1;    // 影像與機械 X 同向為 1，反向為 -1
        public int DirectionY { get; set; } = 1;    // 影像與機械 Y 同向為 1，反向為 -1
    }
}
