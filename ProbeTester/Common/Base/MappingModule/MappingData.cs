using System;
using System.Collections.Generic;
using System.Drawing;

namespace ProbeTester.Base.MappingModule
{
    /// <summary>
    /// 單顆晶粒的 Mapping 座標及顯示顏色。
    /// </summary>
    public class MappingCell
    {
        public int X { get; set; }        // X 索引
        public int Y { get; set; }        // Y 索引
        public Color Color { get; set; }  // 晶粒顏色
    }

    /// <summary>
    /// 整片晶圓的顯示資料。同一座標重複寫入時保留最後的顏色。
    /// </summary>
    public class MappingData
    {
        public MappingData(int x_direction = 1, int y_direction = 1)
        {
            if ((x_direction != 1 && x_direction != -1) || (y_direction != 1 && y_direction != -1))
                throw new ArgumentException("Directions must be 1 or -1.");

            XDirection = x_direction;
            YDirection = y_direction;
        }

        #region parameter
        private readonly Dictionary<Point, Color> Dies = new Dictionary<Point, Color>(MappingPointComparer.Instance);  // 晶粒座標及顏色
        public int XDirection { get; }             // X 正向往右為 1，往左為 -1
        public int YDirection { get; }             // Y 正向往上為 1，往下為 -1
        public int MinPosX { get; private set; }   // 最小 X 索引
        public int MaxPosX { get; private set; }   // 最大 X 索引
        public int MinPosY { get; private set; }   // 最小 Y 索引
        public int MaxPosY { get; private set; }   // 最大 Y 索引
        public int Count { get { return Dies.Count; } }  // 晶粒數量
        #endregion

        #region public function
        public void Add(int x, int y, Color color)
        {
            MinPosX = Count == 0 ? x : Math.Min(MinPosX, x);
            MaxPosX = Count == 0 ? x : Math.Max(MaxPosX, x);
            MinPosY = Count == 0 ? y : Math.Min(MinPosY, y);
            MaxPosY = Count == 0 ? y : Math.Max(MaxPosY, y);
            Dies[new Point(x, y)] = color;
        }
        public void Clear()
        {
            Dies.Clear();
            MinPosX = MaxPosX = MinPosY = MaxPosY = 0;
        }
        public Dictionary<Point, Color> CopyDies()
        {
            return new Dictionary<Point, Color>(Dies, Dies.Comparer);
        }
        #endregion
    }

    // .NET Framework 的 Point 使用 X ^ Y，規則排列的晶粒容易產生大量雜湊碰撞。
    internal sealed class MappingPointComparer : IEqualityComparer<Point>
    {
        public static readonly MappingPointComparer Instance = new MappingPointComparer();

        private MappingPointComparer() { }

        public bool Equals(Point a, Point b) => a.X == b.X && a.Y == b.Y;

        public int GetHashCode(Point point) => unchecked(point.X * 1009 + point.Y);
    }
}
