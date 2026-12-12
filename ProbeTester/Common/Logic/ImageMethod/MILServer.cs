using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using DeviceCore;

namespace ProbeTester.Logic
{
    public class MILServer : IDisposable
    {
        public MILServer()
        {
        }

        public MILServer(string templateFile)
        {
            SetTemplate(templateFile);
        }

        public MILServer(ImageData template)
        {
            SetTemplate(template);
        }

        #region parameter define
        private static readonly object MatchLock = new object();    // 所有實例共用的比對鎖，避免同時呼叫原生DLL
        private ImageData Template;     // 目前樣板的指標與影像資訊
        private OwnedImage TemplateImage; // 從檔案載入的樣板由本類別持有；外部指標不在此釋放。
        private bool IsDisposed;

        public double ScoreMin { get; set; } = 80;  // 最低比對分數，直接傳入DLL的tolerance。
        public int MaxSearch { get; set; } = 1;     // 最多搜尋的比對結果數量。
        public double StartAngle { get; set; } = 0; // 搜尋起始角度，單位為度。
        public double AngleRange { get; set; } = 5;// 搜尋角度範圍，單位為度；-1表示不搜尋角度。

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
        // 持有影像與LockBits鎖定，確保ImageData.Buffer在使用期間保持有效。
        private sealed class OwnedImage : IDisposable
        {
            public Bitmap Bitmap { get; private set; }
            public ImageData Data { get; private set; }
            private BitmapData LockedData;

            public OwnedImage(string imageFile)
            {
                if (string.IsNullOrWhiteSpace(imageFile))
                    throw new ArgumentException("圖片路徑不可為空。", nameof(imageFile));

                try
                {
                    using (Bitmap decoded = new Bitmap(imageFile))
                    {
                        int bytesPerPixel = GetBytePerPixel(decoded);
                        // 建立獨立像素緩衝區；Bitmap.Clone仍可能保留解碼器對原檔案的鎖定。
                        Bitmap = new Bitmap(decoded.Width, decoded.Height, decoded.PixelFormat);
                        if (bytesPerPixel == 1)
                            Bitmap.Palette = decoded.Palette;
                        LockedData = Bitmap.LockBits(new Rectangle(0, 0, Bitmap.Width, Bitmap.Height),
                            ImageLockMode.ReadWrite, Bitmap.PixelFormat);
                        Data = new ImageData
                        {
                            Buffer = LockedData.Scan0,
                            Width = Bitmap.Width,
                            Height = Bitmap.Height,
                            Stride = LockedData.Stride,
                            BytePerPixel = bytesPerPixel,
                        };
                        if (Data.Stride <= 0 || Data.Stride < (long)Data.Width * bytesPerPixel)
                            throw new ArgumentException("圖片Stride須為正值，且不得小於Width × BytePerPixel。", nameof(imageFile));

                        BitmapData decodedData = decoded.LockBits(new Rectangle(0, 0, decoded.Width, decoded.Height),
                            ImageLockMode.ReadOnly, decoded.PixelFormat);
                        try
                        {
                            int rowBytes = checked(decoded.Width * bytesPerPixel);
                            byte[] row = new byte[rowBytes];
                            for (int y = 0; y < decoded.Height; y++)
                            {
                                Marshal.Copy(IntPtr.Add(decodedData.Scan0, checked(y * decodedData.Stride)), row, 0, rowBytes);
                                Marshal.Copy(row, 0, IntPtr.Add(Data.Buffer, checked(y * Data.Stride)), rowBytes);
                            }
                        }
                        finally
                        {
                            decoded.UnlockBits(decodedData);
                        }
                    }
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            private static int GetBytePerPixel(Bitmap image)
            {
                if (image.PixelFormat == PixelFormat.Format24bppRgb)
                    return 3;
                if (image.PixelFormat == PixelFormat.Format8bppIndexed)
                {
                    Color[] palette = image.Palette.Entries;
                    for (int i = 0; i < palette.Length; i++)
                    {
                        if (palette[i].R != i || palette[i].G != i || palette[i].B != i)
                            throw new ArgumentException("8位元圖片須使用標準灰階色盤，不能直接傳入彩色索引圖。");
                    }
                    return 1;
                }
                throw new ArgumentException("圖片格式為" + image.PixelFormat +
                    "，請選擇8位元灰階或24位元彩色圖片。不自動轉換像素格式。");
            }

            public void Unlock()
            {
                if (LockedData != null)
                {
                    Bitmap.UnlockBits(LockedData);
                    LockedData = null;
                    if (Data != null)
                        Data.Buffer = IntPtr.Zero;
                }
            }

            public void Dispose()
            {
                try
                {
                    Unlock();
                }
                finally
                {
                    Bitmap?.Dispose();
                    Bitmap = null;
                }
            }
        }

        private void ThrowIfDisposed()
        {
            if (IsDisposed)
                throw new ObjectDisposedException(nameof(MILServer));
        }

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

        // 灰階影像逐列移除補齊資料，固定陣列供DLL使用；呼叫端須在finally釋放handle。
        private static ImageData PackGrayscaleImage(ImageData image, ref GCHandle handle)
        {
            if (image.BytePerPixel != 1)
                return image;

            byte[] pixels = new byte[checked(image.Width * image.Height)];
            for (int y = 0; y < image.Height; y++)
            {
                Marshal.Copy(IntPtr.Add(image.Buffer, checked(y * image.Stride)),
                    pixels, checked(y * image.Width), image.Width);
            }

            handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            return new ImageData
            {
                Buffer = handle.AddrOfPinnedObject(),
                Width = image.Width,
                Height = image.Height,
                Stride = image.Width,
                BytePerPixel = 1,
            };
        }

        private static void SaveFramePatternMatchResultImage(ImageData source, IList<PatternMatchResult> matches, string imageFile)
        {
            PixelFormat format = source.BytePerPixel == 1
                ? PixelFormat.Format8bppIndexed : PixelFormat.Format24bppRgb;
            using (Bitmap bitmap = new Bitmap(source.Width, source.Height, format))
            {
                if (source.BytePerPixel == 1)
                {
                    ColorPalette palette = bitmap.Palette;
                    for (int i = 0; i < palette.Entries.Length; i++)
                        palette.Entries[i] = Color.FromArgb(i, i, i);
                    bitmap.Palette = palette;
                }

                BitmapData locked = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                    ImageLockMode.WriteOnly, format);
                try
                {
                    int rowBytes = checked(source.Width * source.BytePerPixel);
                    byte[] row = new byte[rowBytes];
                    for (int y = 0; y < source.Height; y++)
                    {
                        Marshal.Copy(IntPtr.Add(source.Buffer, checked(y * source.Stride)), row, 0, rowBytes);
                        Marshal.Copy(row, 0, IntPtr.Add(locked.Scan0, checked(y * locked.Stride)), rowBytes);
                    }
                }
                finally
                {
                    bitmap.UnlockBits(locked);
                }

                SavePatternMatchResultImage(bitmap, matches, imageFile);
            }
        }
        #endregion

        #region public function
        /// <summary>
        /// 讀取並保留樣板，直到更換樣板或Dispose；讀取失敗時保留原樣板。
        /// </summary>
        public void SetTemplate(string templateFile)
        {
            lock (MatchLock)
            {
                ThrowIfDisposed();
                OwnedImage next = new OwnedImage(templateFile);
                try
                {
                    TemplateImage?.Dispose();
                    TemplateImage = next;
                    Template = next.Data;
                }
                catch
                {
                    next.Dispose();
                    throw;
                }
            }
        }

        /// <summary>
        /// 設定比對樣板
        /// </summary>
        /// <remarks>
        /// 樣板記憶體須保持有效且內容不變，直到不再使用或更換樣板，並完成使用舊樣板的比對。
        /// 本類別不釋放Buffer；由呼叫端依來源呼叫UnlockBits、釋放原生記憶體或解除陣列固定。
        /// Bitmap也須由呼叫端在不再使用後Dispose。
        /// </remarks>
        public void SetTemplate(ImageData template)
        {
            lock (MatchLock)
            {
                ThrowIfDisposed();
                ImageData data = CopyImageData(template, nameof(template));
                TemplateImage?.Dispose();
                TemplateImage = null;
                Template = data;
            }
        }

        /// <summary>
        /// 每次讀取不同的搜尋影像；比對及選擇性的結果存圖完成後立即釋放搜尋影像。
        /// 樣板仍保留，可繼續呼叫。resultImageFile省略時不存圖。
        /// </summary>
        public List<PatternMatchResult> PatternMatch(string sourceFile, string resultImageFile = null)
        {
            lock (MatchLock)
            {
                ThrowIfDisposed();
                using (OwnedImage source = new OwnedImage(sourceFile))
                {
                    List<PatternMatchResult> results = PatternMatch(source.Data);
                    if (resultImageFile != null)
                    {
                        source.Unlock();
                        SavePatternMatchResultImage(source.Bitmap, results, resultImageFile);
                    }
                    return results;
                }
            }
        }

        /// <summary>
        /// 釋放內部持有的樣板；外部傳入的ImageData.Buffer仍由呼叫端管理。
        /// 可重複呼叫，釋放後不可再使用本實例。
        /// </summary>
        public void Dispose()
        {
            lock (MatchLock)
            {
                if (IsDisposed)
                    return;
                TemplateImage?.Dispose();
                TemplateImage = null;
                Template = null;
                IsDisposed = true;
            }
        }

        /// <summary>
        /// 直接使用相機影像比對；支援8位元灰階與24位元彩色。resultImageFile省略時不存圖。
        /// </summary>
        /// <remarks>
        /// 灰階影像比對前會複製為緊密排列的暫存資料；指定結果路徑時另建立副本標記並儲存BMP。
        /// 輸出目錄須由呼叫端建立。比對及存圖期間暫時增加影像引用，完成或發生例外時釋放該引用。
        /// 原始影像仍由呼叫端持有，使用完畢後須自行Dispose；8位元影像須為灰階資料。
        /// </remarks>
        public List<PatternMatchResult> PatternMatch(IImageFrame source, string resultSavePath = "")
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (!source.TryAddRef())
                throw new ObjectDisposedException(nameof(source));

            try
            {
                int bytesPerPixel;
                switch (source.Format)
                {
                    case PixelFormat.Format8bppIndexed:
                        bytesPerPixel = 1;
                        break;
                    case PixelFormat.Format24bppRgb:
                        bytesPerPixel = 3;
                        break;
                    default:
                        throw new ArgumentException("相機影像須為8位元灰階或24位元彩色，不自動轉換像素格式。", nameof(source));
                }

                ImageData image = new ImageData
                {
                    Buffer = source.ImageData,
                    Width = source.Width,
                    Height = source.Height,
                    Stride = source.Stride,
                    BytePerPixel = bytesPerPixel,
                };
                List<PatternMatchResult> results = PatternMatch(image);
                if (resultSavePath != "")
                    SaveFramePatternMatchResultImage(image, results, resultSavePath);
                return results;
            }
            finally
            {
                source.Dispose();
            }
        }

        /// <summary>
        /// 使用目前樣板比對來源影像，回傳位置、中心、角度與分數；未找到時回傳空集合
        /// </summary>
        /// <remarks>
        /// 8位元來源與樣板會複製為Stride等於Width的固定陣列，DLL呼叫完成或發生例外時解除固定。
        /// 原始Buffer不會被釋放；呼叫端仍須以try/finally確保來源影像UnlockBits或釋放原生記憶體。
        /// </remarks>
        public List<PatternMatchResult> PatternMatch(ImageData source)
        {
            ImageData image = CopyImageData(source, nameof(source));
            if (!Environment.Is64BitProcess)
                throw new PlatformNotSupportedException("PatternMatch須使用x64程序及x64版本的FT_NewImageLibrary.dll。");

            lock (MatchLock)
            {
                ThrowIfDisposed();
                if (Template == null || Template.Buffer == IntPtr.Zero)
                    throw new InvalidOperationException("請先設定有效的樣板影像。");
                if (image.Buffer == IntPtr.Zero)
                    throw new ArgumentException("搜尋影像不可為空。", nameof(source));
                int maxSearch = MaxSearch;
                double scoreMin = ScoreMin;
                double startAngle = StartAngle;
                double angleRange = AngleRange;

                if (Template.Width > image.Width || Template.Height > image.Height)
                    throw new ArgumentException("搜尋影像尺寸不可小於樣板。", nameof(source));
                if (double.IsNaN(angleRange) || double.IsInfinity(angleRange) || (angleRange < 0 && angleRange != -1))
                    throw new ArgumentOutOfRangeException(nameof(AngleRange), "角度範圍須為非負值，或使用-1關閉角度搜尋。");

                int total = 0;
                double[] resultX = new double[maxSearch];
                double[] resultY = new double[maxSearch];
                double[] resultAngle = new double[maxSearch];
                double[] resultScore = new double[maxSearch];

                int error;
                GCHandle sourceHandle = default(GCHandle);
                GCHandle templateHandle = default(GCHandle);
                try
                {
                    // 與原專案FTImage一致：灰階每列緊密排列，並固定陣列直到DLL回傳。
                    ImageData dllSource = PackGrayscaleImage(image, ref sourceHandle);
                    ImageData dllTemplate = PackGrayscaleImage(Template, ref templateHandle);
                    error = dll_PatternMatch_x64(
                        dllSource.Buffer, dllTemplate.Buffer, IntPtr.Zero,
                        dllSource.Width, dllSource.Height, dllSource.Stride, dllSource.BytePerPixel,
                        dllTemplate.Width, dllTemplate.Height, dllTemplate.Stride, dllTemplate.BytePerPixel,
                        scoreMin, startAngle, angleRange, maxSearch,
                        ref total, resultX, resultY, resultAngle, resultScore);
                }
                finally
                {
                    // 第二張圖準備失敗或DLL拋出例外時，也解除已配置的固定陣列。
                    if (templateHandle.IsAllocated)
                        templateHandle.Free();
                    if (sourceHandle.IsAllocated)
                        sourceHandle.Free();
                }

                if (error != 0)
                    throw new InvalidOperationException("PatternMatch執行失敗，錯誤碼：" + error);

                List<PatternMatchResult> result = new List<PatternMatchResult>(total);
                for (int i = 0; i < total; i++)
                {
                    result.Add(new PatternMatchResult()
                    {
                        X = resultX[i],
                        Y = resultY[i],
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
