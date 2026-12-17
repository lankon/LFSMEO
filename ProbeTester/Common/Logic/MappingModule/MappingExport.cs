using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using ProbeTester.Base.MappingModule;

namespace ProbeTester.Logic.MappingModule
{
    /// <summary>
    /// PNG 使用目前顯示的畫面，資料檔使用完整晶圓的座標及原始量測值。
    /// </summary>
    public static partial class MappingExport
    {
        #region private function
        private static void CreateFolder(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        }
        private static Point GetPosition(Dictionary<string, string> row, MappingSetting setting, MappingCalculator calculator)
        {
            int x = int.Parse(row[setting.XKeyWord]);  // 晶粒 X 索引
            int y = int.Parse(row[setting.YKeyWord]);  // 晶粒 Y 索引
            return new Point((int)calculator.GetColumn(x), (int)calculator.GetRow(y));
        }
        private static void DrawText(Graphics graphics, Control control, Point origin, bool centered)
        {
            Rectangle bounds = control.Bounds;  // 文字在輸出圖片中的位置
            bounds.Offset(origin);
            using (var brush = new SolidBrush(control.BackColor))
                graphics.FillRectangle(brush, bounds);

            var flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;  // 文字對齊方式
            if (centered)
            {
                ControlPaint.DrawBorder(graphics, bounds, SystemColors.WindowFrame, ButtonBorderStyle.Solid);
                flags |= TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
            }
            TextRenderer.DrawText(graphics, control.Text, control.Font, bounds, control.ForeColor, flags);
        }
        private static void DrawPanel(Graphics graphics, Panel panel, Image image, Rectangle area,
                                      Control title = null, Control coordinate = null)
        {
            Rectangle bounds = panel.Bounds;  // 面板在輸出圖片中的位置
            bounds.Offset(-area.Left, -area.Top);
            using (var brush = new SolidBrush(panel.BackColor))
                graphics.FillRectangle(brush, bounds);
            if (panel.BorderStyle != BorderStyle.None)
                ControlPaint.DrawBorder(graphics, bounds, SystemColors.WindowFrame, ButtonBorderStyle.Solid);

            var origin = new Point(bounds.Left + (panel.Width - panel.ClientSize.Width) / 2,
                                   bounds.Top + (panel.Height - panel.ClientSize.Height) / 2);  // 面板內容起點
            var state = graphics.Save();  // 保留繪圖裁切範圍
            graphics.SetClip(new Rectangle(origin, panel.ClientSize));
            if (image != null)
                graphics.DrawImageUnscaled(image, origin);
            if (title != null)
                DrawText(graphics, title, origin, true);
            if (coordinate != null && coordinate.Visible)
                DrawText(graphics, coordinate, origin, false);
            graphics.Restore(state);
        }
        #endregion

        #region public function
        // 使用畫布副本合成圖片，避免視窗被遮住時擷取到其他畫面。
        public static void SavePng(string path, Image image, Panel map_panel, Panel color_panel,
                                   Image color_bar, Control title, Control coordinate)
        {
            CreateFolder(path);
            var area = Rectangle.Union(map_panel.Bounds, color_panel.Bounds);  // 兩個面板的完整範圍
            using (var bitmap = new Bitmap(area.Width, area.Height))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(map_panel.Parent.BackColor);
                DrawPanel(graphics, color_panel, color_bar, area);
                DrawPanel(graphics, map_panel, image, area, title, coordinate);
                bitmap.Save(path, ImageFormat.Png);
            }
        }
        public static void SaveTxt(string path, MappingData data, MappingFile file, MappingSetting setting)
        {
            var calculator = new MappingCalculator(data);  // 全片晶圓座標換算
            int width = data.MaxPosX - data.MinPosX + 1;   // 每列字元數
            int height = data.MaxPosY - data.MinPosY + 1;  // 晶圓列數
            var lines = new char[height][];                // BIN 文字圖
            for (int i = 0; i < height; i++)
                lines[i] = new string('.', width).ToCharArray();

            foreach (var row in file.CellInfo.Skip(1))
            {
                var position = GetPosition(row, setting, calculator);  // 輸出欄列
                string bin;  // 晶粒分類
                row.TryGetValue("BIN", out bin);
                lines[position.Y][position.X] = bin == "0" ? 'X' : '1';
            }

            CreateFolder(path);
            using (var writer = new StreamWriter(path))
            {
                foreach (var line in lines)
                    writer.WriteLine(line);
            }
        }
        #endregion
    }
}
