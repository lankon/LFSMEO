using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using ProbeTester.Base.MappingModule;
using ProbeTester.Logic.MappingModule;

namespace ProbeTester.UI.MappingModule
{
    /// <summary>
    /// 顯示整片晶圓的色階與筆數。畫布縮放時維持原本統計。
    /// </summary>
    public class MappingColorBar : PictureBox
    {
        #region parameter
        private MappingColor ScaleData;  // 目前測試項目的分色結果
        #endregion

        #region private function
        private void DrawColorBar(Graphics graphics)
        {
            float left = Math.Min(25, ClientSize.Width / 5f);    // 長條起點
            float top = Math.Min(10, ClientSize.Height / 20f);    // 上方留白
            float height = Math.Min(22, (ClientSize.Height - 2 * top) / ScaleData.Counts.Length);  // 長條高度
            float width = Math.Max(0, ClientSize.Width - left - Math.Min(50, ClientSize.Width / 4f));  // 最大長度
            double max_count = Math.Max(1, ScaleData.Counts.Max());  // 最多筆數
            float font_size = Math.Max(1, Math.Min(Font.SizeInPoints, height * 0.45f * 72 / graphics.DpiY));  // 文字大小

            graphics.Clear(Color.Black);
            using (var font = new Font(Font.FontFamily, font_size))
            {
                for (int i = 0; i < ScaleData.Counts.Length; i++)
                {
                    int count = ScaleData.Counts[i];                    // 當前區間筆數
                    float length = (float)(count * width / max_count);  // 此區間長度
                    using (var brush = new SolidBrush(ScaleData.Colors[i]))
                        graphics.FillRectangle(brush, left, top, length, height);

                    graphics.DrawString(count.ToString(), font, Brushes.White, left + length + 2, top);
                    if (i < ScaleData.Limits.Length)
                        graphics.DrawString(ScaleData.Limits[i].ToString(), font, Brushes.White, 0, top + height / 2);
                    top += height;
                }
            }
        }
        private void UpdateImage()
        {
            Bitmap image = null;  // 新色階圖
            if (ScaleData != null && ClientSize.Width > 0 && ClientSize.Height > 0)
            {
                image = new Bitmap(ClientSize.Width, ClientSize.Height);
                try
                {
                    using (var graphics = Graphics.FromImage(image))
                        DrawColorBar(graphics);
                }
                catch
                {
                    image.Dispose();
                    throw;
                }
            }
            var previous_image = Image;  // 待釋放的舊圖
            Image = image;
            previous_image?.Dispose();
        }
        #endregion

        #region public function
        public void SetMappingColor(MappingColor scale)
        {
            ScaleData = scale;
            UpdateImage();
        }
        public void Clear()
        {
            SetMappingColor(null);
        }
        #endregion

        #region control event
        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            if (ScaleData != null && !Disposing && !IsDisposed)
                UpdateImage();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Clear();
            base.Dispose(disposing);
        }
        #endregion
    }
}
