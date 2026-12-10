using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ProbeTester.Logic
{
    public class MILServer
    {
        public MILServer(ImageData template)
        {
            SetTemplate(template);
        }

        #region parameter define
        private static readonly object MatchLock = new object();    // 所有實例共用的比對鎖，避免同時呼叫原生DLL
        private ImageData Template;     // 目前樣板的指標與影像資訊

        public double ScoreMin { get; set; } = 80;  // 最低比對分數，直接傳入DLL的tolerance。
        public int MaxSearch { get; set; } = 1;     // 最多搜尋的比對結果數量。
        public double StartAngle { get; set; } = 0; // 搜尋起始角度，單位為度。
        public double AngleRange { get; set; } = 10;// 搜尋角度範圍，單位為度；-1表示不搜尋角度。

        public class ImageData
        {
            public IntPtr Buffer { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
            public int Stride { get; set; }
            public int BytePerPixel { get; set; }
        }
        public class PatternMatchResult
        {
            public double X { get; set; }
            public double Y { get; set; }
            public double CenterX { get; set; }
            public double CenterY { get; set; }
            public double Angle { get; set; }
            public double Score { get; set; }
        }
        #endregion

        #region DLL function
        [DllImport("FT_NewImageLibrary.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        private static extern int dll_PatternMatch_x64(
            IntPtr source, IntPtr template, IntPtr mask,
            int sourceWidth, int sourceHeight, int sourceStride, int sourceBytePerPixel,
            int templateWidth, int templateHeight, int templateStride, int templateBytePerPixel,
            double tolerance, double startAngle, double angleRange, int maxSearch,
            ref int total,
            [Out] double[] resultX, [Out] double[] resultY,
            [Out] double[] resultAngle, [Out] double[] resultScore);
        #endregion

        #region private function
        private ImageData CopyImageData(ImageData image, string name)
        {
            ImageData nullData = new ImageData() { Buffer = IntPtr.Zero, Width = 0, Height = 0, Stride = 0, BytePerPixel = 0 };

            if (image == null)
                return nullData;

            //只保存影像資訊，不複製指標指向的像素資料。
            ImageData data = new ImageData()
            {
                Buffer = image.Buffer,
                Width = image.Width,
                Height = image.Height,
                Stride = image.Stride,
                BytePerPixel = image.BytePerPixel,
            };

            if (data.Buffer == IntPtr.Zero || data.Width <= 0 || data.Height <= 0)
                return nullData;

            //目前DLL對非單通道影像固定以3 bytes讀取，不支援直接傳入4 bytes影像
            if (data.BytePerPixel != 1 && data.BytePerPixel != 3)
                throw new ArgumentException("DLL影像格式須為每像素1或3 bytes。", name);
            if (data.Stride <= 0 || data.Stride < (long)data.Width * data.BytePerPixel)
                throw new ArgumentException("Stride必須為正值，且不得小於Width × BytePerPixel。", name);

            return data;
        }
        #endregion

        #region public function
        /// <summary>
        /// 設定比對樣板，只保存影像指標與資訊，不複製像素。
        /// </summary>
        /// <remarks>
        /// 樣板記憶體須保持有效且內容不變，直到不再使用或更換樣板，並完成使用舊樣板的比對。
        /// 本類別不釋放Buffer；由呼叫端依來源呼叫UnlockBits、釋放原生記憶體或解除陣列固定。
        /// Bitmap也須由呼叫端在不再使用後Dispose。
        /// </remarks>
        public void SetTemplate(ImageData template)
        {
            ImageData data = CopyImageData(template, nameof(template));
            lock (MatchLock)
            {
                Template = data;
            }
        }

        /// <summary>
        /// 使用目前樣板比對來源影像，回傳位置、中心、角度與分數；未找到時回傳空集合。
        /// </summary>
        /// <remarks>
        /// 比對期間不可修改或釋放來源與樣板記憶體；本方法不釋放傳入的Buffer。
        /// 呼叫端須以try/finally確保來源影像UnlockBits或釋放原生記憶體；樣板仍須保留至不再使用。
        /// 回傳集合由GC回收，不需Dispose；原始Bitmap由呼叫端Dispose。
        /// </remarks>
        public List<PatternMatchResult> PatternMatch(ImageData source)
        {
            ImageData image = CopyImageData(source, nameof(source));
            if (!Environment.Is64BitProcess)
                throw new PlatformNotSupportedException("PatternMatch須使用x64程序及x64版本的FT_NewImageLibrary.dll。");

            //原生演算法可能使用共用狀態，本類別的比對統一循序執行。
            lock (MatchLock)
            {
                int maxSearch = MaxSearch;
                double scoreMin = ScoreMin;
                double startAngle = StartAngle;
                double angleRange = AngleRange;

                if (Template.Width > image.Width || Template.Height > image.Height)
                    throw new ArgumentException("搜尋影像尺寸不可小於樣板。", nameof(source));
                if (maxSearch <= 0)
                    throw new ArgumentOutOfRangeException(nameof(MaxSearch), "搜尋數量必須大於零。");
                if (double.IsNaN(scoreMin) || double.IsInfinity(scoreMin))
                    throw new ArgumentOutOfRangeException(nameof(ScoreMin));
                if (double.IsNaN(startAngle) || double.IsInfinity(startAngle))
                    throw new ArgumentOutOfRangeException(nameof(StartAngle));
                if (double.IsNaN(angleRange) || double.IsInfinity(angleRange) || (angleRange < 0 && angleRange != -1))
                    throw new ArgumentOutOfRangeException(nameof(AngleRange), "角度範圍須為非負值，或使用-1關閉角度搜尋。");

                int total = 0;
                double[] resultX = new double[maxSearch];
                double[] resultY = new double[maxSearch];
                double[] resultAngle = new double[maxSearch];
                double[] resultScore = new double[maxSearch];

                int error = dll_PatternMatch_x64(
                    image.Buffer, Template.Buffer, IntPtr.Zero,
                    image.Width, image.Height, image.Stride, image.BytePerPixel,
                    Template.Width, Template.Height, Template.Stride, Template.BytePerPixel,
                    scoreMin, startAngle, angleRange, maxSearch,
                    ref total, resultX, resultY, resultAngle, resultScore);

                if (error != 0)
                    throw new InvalidOperationException("PatternMatch執行失敗，錯誤碼：" + error);
                if (total < 0 || total > maxSearch)
                    throw new InvalidOperationException("PatternMatch回傳數量超出配置範圍，請確認DLL版本。");

                List<PatternMatchResult> result = new List<PatternMatchResult>(total);
                for (int i = 0; i < total; i++)
                {
                    result.Add(new PatternMatchResult()
                    {
                        X = resultX[i],
                        Y = resultY[i],
                        //DLL已補償旋轉，以樣板半寬、半高取得中心，不重複套用旋轉。
                        CenterX = resultX[i] + Template.Width / 2.0,
                        CenterY = resultY[i] + Template.Height / 2.0,
                        Angle = resultAngle[i],
                        Score = resultScore[i],
                    });
                }

                return result;
            }
        }

        /// <summary>
        /// 在影像副本標記比對中心、座標與角度並儲存為BMP，零筆結果也會存圖。
        /// </summary>
        /// <remarks>
        /// 呼叫前須解除來源Bitmap的LockBits鎖定，並建立輸出目錄。
        /// 內部影像副本與繪圖資源由using釋放；來源Bitmap不會被修改或釋放，須由呼叫端Dispose。
        /// matches由GC回收，不需Dispose。
        /// </remarks>
        public static void SavePatternMatchResultImage(Bitmap source, IList<PatternMatchResult> matches, string imageFile)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (matches == null)
                throw new ArgumentNullException(nameof(matches));
            if (string.IsNullOrWhiteSpace(imageFile))
                throw new ArgumentException("結果圖片路徑不可為空。", nameof(imageFile));

            using (Bitmap resultImage = new Bitmap(source.Width, source.Height, PixelFormat.Format24bppRgb))
            using (Graphics graphics = Graphics.FromImage(resultImage))
            using (Pen markerPen = new Pen(Color.Red, 2.0f))
            using (Brush textBrush = new SolidBrush(Color.Yellow))
            using (Brush backgroundBrush = new SolidBrush(Color.FromArgb(180, Color.Black)))
            using (Font markerFont = new Font(FontFamily.GenericSansSerif, 12.0f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                graphics.DrawImageUnscaled(source, 0, 0);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                for (int i = 0; i < matches.Count; i++)
                {
                    PointF center = new PointF((float)matches[i].CenterX, (float)matches[i].CenterY);
                    graphics.DrawLine(markerPen, center.X - 8, center.Y, center.X + 8, center.Y);
                    graphics.DrawLine(markerPen, center.X, center.Y - 8, center.X, center.Y + 8);
                    graphics.DrawEllipse(markerPen, center.X - 4, center.Y - 4, 8, 8);

                    string label = string.Format("{0}: ({1:F1}, {2:F1}) {3:F1}°",
                        i + 1, center.X, center.Y, matches[i].Angle);
                    SizeF labelSize = graphics.MeasureString(label, markerFont);
                    float labelX = Math.Max(0, Math.Min(center.X + 10, source.Width - labelSize.Width));
                    float labelY = Math.Max(0, Math.Min(center.Y + 10, source.Height - labelSize.Height));
                    graphics.FillRectangle(backgroundBrush, labelX, labelY, labelSize.Width, labelSize.Height);
                    graphics.DrawString(label, markerFont, textBrush, labelX, labelY);
                }

                //零筆結果也儲存圖片，供檢查本次搜尋影像。
                resultImage.Save(imageFile, ImageFormat.Bmp);
            }

        }
        #endregion
    }
}
