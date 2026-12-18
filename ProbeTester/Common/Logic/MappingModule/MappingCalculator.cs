using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

using ProbeTester.Base.MappingModule;

namespace ProbeTester.Logic.MappingModule
{
    /// <summary>
    /// 換算晶粒索引與畫布座標。縮放只改變顯示範圍，保留整片晶圓的邊界。
    /// </summary>
    public class MappingCalculator
    {
        public MappingCalculator(MappingData data, Size canvas_size = default(Size), MappingViewParameter view = null)
        {
            bool fixed_view = view?.Mode == MappingViewMode.Fixed;  // 掃描時固定全片範圍
            MinX = fixed_view ? view.MinX : data.MinPosX;
            MaxX = fixed_view ? view.MaxX : data.MaxPosX;
            MinY = fixed_view ? view.MinY : data.MinPosY;
            MaxY = fixed_view ? view.MaxY : data.MaxPosY;
            XDirection = data.XDirection;
            YDirection = data.YDirection;
            CanvasSize = canvas_size;
            FitWindow();
        }

        #region parameter
        private int MinX, MaxX, MinY, MaxY;           // 整片晶圓範圍
        private readonly int XDirection, YDirection;  // 晶粒排列方向
        private int ViewMinX, ViewMaxX;               // 畫面 X 範圍
        private int ViewMinY, ViewMaxY;               // 畫面 Y 範圍
        private Size CanvasSize;                      // 畫布大小
        private double OffsetX, OffsetY;              // 置中偏移量
        public double GridSize { get; private set; }  // 晶粒中心間距，單位 Pixel
        public int DieGap { get; private set; }       // 相鄰晶粒間的留白，單位 Pixel
        #endregion

        private long GetGridIndex(float position, double offset, long last)
        {
            long index = (long)Math.Max(0, Math.Min(last, Math.Floor((position - offset) / GridSize)));
            // 浮點除法可能把邊界算到前一格，依繪圖使用的同一條邊界校正。
            if (index < last && position >= offset + (index + 1) * GridSize)
                index++;
            return index;
        }

        #region public function
        public void Resize(Size canvas_size)
        {
            CanvasSize = canvas_size;
            double columns = (long)ViewMaxX - ViewMinX + 1;  // 顯示欄數
            double rows = (long)ViewMaxY - ViewMinY + 1;     // 顯示列數

            // 各邊至少保留一顆晶粒的空間。
            GridSize = Math.Min(canvas_size.Width / (columns + 2), canvas_size.Height / (rows + 2));
            // 全圖密集時保留原本的填色面積，放大後才留出分隔線。
            DieGap = GridSize < 4 ? 0 : GridSize < 20 ? 1 : 2;
            OffsetX = (canvas_size.Width - columns * GridSize) / 2;
            OffsetY = (canvas_size.Height - rows * GridSize) / 2;
        }
        // 全片與目前縮放的範圍一起平移，保留畫面比例及晶粒位置。
        public void ResetOrigin(Point origin)
        {
            MinX -= origin.X;
            MaxX -= origin.X;
            MinY -= origin.Y;
            MaxY -= origin.Y;
            ViewMinX -= origin.X;
            ViewMaxX -= origin.X;
            ViewMinY -= origin.Y;
            ViewMaxY -= origin.Y;
        }
        public void FitWindow()
        {
            ViewMinX = MinX;
            ViewMaxX = MaxX;
            ViewMinY = MinY;
            ViewMaxY = MaxY;
            Resize(CanvasSize);
        }
        public bool ZoomToArea(Point start, Point end, IEnumerable<Point> dies)
        {
            int min_x = Math.Max(ViewMinX, Math.Min(start.X, end.X));  // 選取最小 X
            int max_x = Math.Min(ViewMaxX, Math.Max(start.X, end.X));  // 選取最大 X
            int min_y = Math.Max(ViewMinY, Math.Min(start.Y, end.Y));  // 選取最小 Y
            int max_y = Math.Min(ViewMaxY, Math.Max(start.Y, end.Y));  // 選取最大 Y
            if (!dies.Any(p => p.X >= min_x && p.X <= max_x && p.Y >= min_y && p.Y <= max_y))
                return false;

            ViewMinX = min_x;
            ViewMaxX = max_x;
            ViewMinY = min_y;
            ViewMaxY = max_y;
            Resize(CanvasSize);
            return true;
        }
        public long GetColumn(int x)
        {
            return XDirection == 1 ? (long)x - ViewMinX : (long)ViewMaxX - x;
        }
        public long GetRow(int y)
        {
            return YDirection == 1 ? (long)ViewMaxY - y : (long)y - ViewMinY;
        }
        public RectangleF GetCellBounds(Point coordinate)
        {
            if (coordinate.X < ViewMinX || coordinate.X > ViewMaxX ||
                coordinate.Y < ViewMinY || coordinate.Y > ViewMaxY)
                return RectangleF.Empty;

            long column = GetColumn(coordinate.X);
            long row = GetRow(coordinate.Y);
            double left = OffsetX + column * GridSize;
            double top = OffsetY + row * GridSize;
            if (DieGap == 0)
                return new RectangleF((float)left, (float)top, (float)GridSize, (float)GridSize);

            // 相鄰格共用同一個整數像素邊界，避免非整數倍率下間隙忽寬忽窄。
            int inset = DieGap / 2;
            return RectangleF.FromLTRB(
                (float)Math.Ceiling(left) + inset, (float)Math.Ceiling(top) + inset,
                (float)Math.Ceiling(OffsetX + (column + 1) * GridSize) - (DieGap - inset),
                (float)Math.Ceiling(OffsetY + (row + 1) * GridSize) - (DieGap - inset));
        }
        public bool TryGetCoordinate(PointF position, out Point coordinate)
        {
            coordinate = Point.Empty;
            if (GridSize <= 0 || position.X < OffsetX || position.Y < OffsetY ||
                position.X >= CanvasSize.Width - OffsetX || position.Y >= CanvasSize.Height - OffsetY)
                return false;

            coordinate = GetCoordinate(position);
            return true;
        }
        // 拖曳超過畫布時，終點限制在目前顯示範圍。
        public Point GetCoordinate(PointF position)
        {
            long column = GetGridIndex(position.X, OffsetX, (long)ViewMaxX - ViewMinX);  // 畫面欄索引
            long row = GetGridIndex(position.Y, OffsetY, (long)ViewMaxY - ViewMinY);     // 畫面列索引
            return new Point((int)(XDirection == 1 ? ViewMinX + column : ViewMaxX - column),
                             (int)(YDirection == 1 ? ViewMaxY - row : ViewMinY + row));
        }
        #endregion
    }
}
