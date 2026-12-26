using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

using ProbeTester.Base.MappingModule;

namespace ProbeTester.Logic
{
    /// <summary>
    /// 逐張換算晶粒機械座標，依固定間距及影像偏差建立 Mapping。
    /// </summary>
    public class ScanMapBuilder
    {
        #region parameter
        private ScanMapData WaferMap;           // 整片晶圓的晶粒資料
        private ScanParameter Parameter;         // 本次掃描參數
        private bool IsReferenceSet;             // 是否已建立暫時原點
        private double ReferenceX;               // 暫時原點機械 X 座標，單位 mm
        private double ReferenceY;               // 暫時原點機械 Y 座標，單位 mm
        private double OffsetX;                  // X 累積補正量，單位 mm
        private double OffsetY;                  // Y 累積補正量，單位 mm
        #endregion

        #region private function
        private (int X, int Y) CalculateMapPosition(double machine_x, double machine_y)
        {
            int map_x = (int)Math.Round((machine_x - ReferenceX - OffsetX) / Parameter.PitchX);  // Mapping X 索引
            int map_y = (int)Math.Round((machine_y - ReferenceY - OffsetY) / Parameter.PitchY);  // Mapping Y 索引
            return (map_x, map_y);
        }
        private double GetMedian(double[] values)
        {
            Array.Sort(values);
            int count = values.Length;  // 當張晶粒數量
            return (values[(count - 1) / 2] + values[count / 2]) / 2.0;
        }
        private void CalculateOffset(List<(double X, double Y, double Distance)> positions)
        {
            double[] error_x = new double[positions.Count];  // 各晶粒 X 偏差
            double[] error_y = new double[positions.Count];  // 各晶粒 Y 偏差

            for (int i = 0; i < positions.Count; i++)
            {
                var position = positions[i];                                      // 晶粒實際位置
                var map = CalculateMapPosition(position.X, position.Y);            // 補正前的索引
                double expect_x = ReferenceX + OffsetX + map.X * Parameter.PitchX; // 理論 X 座標
                double expect_y = ReferenceY + OffsetY + map.Y * Parameter.PitchY; // 理論 Y 座標
                error_x[i] = position.X - expect_x;
                error_y[i] = position.Y - expect_y;
            }

            OffsetX += GetMedian(error_x);
            OffsetY += GetMedian(error_y);
        }
        private MappingViewParameter GetFixedView()
        {
            double center_x = Parameter.CenterX - ReferenceX;  // 晶圓中心相對暫時原點的 X 距離
            double center_y = Parameter.CenterY - ReferenceY;  // 晶圓中心相對暫時原點的 Y 距離
            double radius = Parameter.ScanRadius;              // 掃描半徑
            return new MappingViewParameter
            {
                Mode = MappingViewMode.Fixed,
                MinX = (int)Math.Floor((center_x - radius) / Parameter.PitchX),
                MaxX = (int)Math.Ceiling((center_x + radius) / Parameter.PitchX),
                MinY = (int)Math.Floor((center_y - radius) / Parameter.PitchY),
                MaxY = (int)Math.Ceiling((center_y + radius) / Parameter.PitchY)
            };
        }
        private void AddDie(double machine_x, double machine_y, double distance, List<Point> new_dies)
        {
            var map = CalculateMapPosition(machine_x, machine_y);  // 補正後的索引
            if (WaferMap.IsExist(map.X, map.Y))
            {
                var die = WaferMap.GetDie(map.X, map.Y);  // 重疊區域保留較靠近影像中心的資料
                if (distance < die.DistanceToCenter)
                {
                    die.MachineX = machine_x;
                    die.MachineY = machine_y;
                    die.DistanceToCenter = distance;
                }
            }
            else
            {
                WaferMap.Add(new DieData(map.X, map.Y, machine_x, machine_y, distance));
                new_dies.Add(new Point(map.X, map.Y));
            }
        }
        private DieData FindNearestDie()
        {
            DieData nearest = null;
            double min_distance = double.PositiveInfinity;
            foreach (var die in WaferMap.GetAllDies())
            {
                double dx = die.MachineX - Parameter.OriginX;
                double dy = die.MachineY - Parameter.OriginY;
                double distance = dx * dx + dy * dy;
                if (distance < min_distance)
                {
                    min_distance = distance;
                    nearest = die;
                }
            }
            return nearest;
        }
        private bool TryGetOriginMapPosition(DieData nearest, out Point origin)
        {
            origin = Point.Empty;
            double pitch_x = Parameter.PitchX;
            double pitch_y = Parameter.PitchY;
            if (!(pitch_x > 0) || !(pitch_y > 0) || double.IsInfinity(pitch_x) || double.IsInfinity(pitch_y))
                return false;

            // 從最近晶粒的索引推算指定位置相隔幾格，允許原點缺晶或位於掃描範圍外。
            double offset_x = Math.Round((Parameter.OriginX - nearest.MachineX) / pitch_x);
            double offset_y = Math.Round((Parameter.OriginY - nearest.MachineY) / pitch_y);
            double map_x = nearest.MapX + offset_x;
            double map_y = nearest.MapY + offset_y;
            if (map_x < int.MinValue || map_x > int.MaxValue || map_y < int.MinValue || map_y > int.MaxValue)
                return false;

            origin = new Point((int)map_x, (int)map_y);
            return true;
        }
        #endregion

        #region public function
        public void Initialize(ScanMapData wafer_map, ScanParameter parameter)
        {
            WaferMap = wafer_map;
            Parameter = parameter;
            WaferMap.Clear();
            IsReferenceSet = false;
            OffsetX = 0;
            OffsetY = 0;
        }
        public (List<Point> NewDies, MappingViewParameter InitialView) CreateMapping(List<MILServer.PatternMatchResult> results, double capture_x, double capture_y, int image_width, int image_height)
        {
            MappingViewParameter initial_view = null;   // 僅第一張有效影像建立顯示範圍
            List<Point> new_dies = new List<Point>();   // 當張新增的晶粒索引
            
            if (results.Count == 0)
                return (new_dies, initial_view);

            // 影像座標轉換成機械座標
            var positions = new List<(double X, double Y, double Distance)>(results.Count);  // 當張晶粒位置及距離
            foreach (var result in results)
            {
                double pixel_x = result.CenterX - image_width / 2.0;   // 相對影像中心的 X 偏移量
                double pixel_y = result.CenterY - image_height / 2.0;  // 相對影像中心的 Y 偏移量
                double machine_x = capture_x + pixel_x * Parameter.PixelSizeX * Parameter.DirectionX;  // 機械 X 座標
                double machine_y = capture_y + pixel_y * Parameter.PixelSizeY * Parameter.DirectionY;  // 機械 Y 座標
                double distance = Math.Sqrt(pixel_x * pixel_x + pixel_y * pixel_y);  // 距離影像中心的 Pixel 數
                positions.Add((machine_x, machine_y, distance));
            }

            // 建立參考點
            if (!IsReferenceSet)
            {
                var reference = positions.OrderBy(p => p.Distance).First();  // 第一張有效影像中最靠近中心的晶粒
                ReferenceX = reference.X;
                ReferenceY = reference.Y;
                IsReferenceSet = true;
                initial_view = GetFixedView();
            }

            CalculateOffset(positions);
            
            foreach (var position in positions)
            {
                AddDie(position.X, position.Y, position.Distance, new_dies);
            }
            
            return (new_dies, initial_view);
        }
        public bool TryResetOrigin(out Point origin)
        {
            origin = Point.Empty;
            DieData nearest = FindNearestDie();
            if (nearest == null || !TryGetOriginMapPosition(nearest, out origin))
                return false;

            if (!origin.IsEmpty)
                WaferMap.ResetUV(origin.X, origin.Y);
            return true;
        }
        #endregion
    }
}
