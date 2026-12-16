using System;
using System.Collections.Generic;
using System.Linq;

namespace ProbeTester.Logic
{
    /// <summary>
    /// 掃描前由外部設定的 Mapping 參數。
    /// </summary>
    public class ScanMappingParameter
    {
        public double OriginX { get; set; }       // 手動指定原點機械 X 座標，單位 mm
        public double OriginY { get; set; }       // 手動指定原點機械 Y 座標，單位 mm
        public double PitchX { get; set; }        // 晶粒 X 中心間距，單位 mm
        public double PitchY { get; set; }        // 晶粒 Y 中心間距，單位 mm
        public double PixelSizeX { get; set; }    // 影像 X 每個 Pixel 對應的 mm
        public double PixelSizeY { get; set; }    // 影像 Y 每個 Pixel 對應的 mm
        public int DirectionX { get; set; } = 1;  // 影像與機械 X 同向為 1，反向為 -1
        public int DirectionY { get; set; } = 1;  // 影像與機械 Y 同向為 1，反向為 -1
    }

    /// <summary>
    /// 逐張換算晶粒機械座標，依固定間距及影像偏差建立 Mapping。
    /// </summary>
    public class MappingCalculator
    {
        #region parameter
        private WaferMapData WaferMap;           // 整片晶圓的晶粒資料
        private ScanMappingParameter Parameter;  // 本次掃描參數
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

            // 同一張影像先用相同的補正量推算全部晶粒。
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
        private void AddDie(double machine_x, double machine_y, double distance)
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
            }
        }
        #endregion

        #region public function
        public void Initialize(WaferMapData wafer_map, ScanMappingParameter parameter)
        {
            WaferMap = wafer_map;
            Parameter = parameter;
            WaferMap.Clear();
            IsReferenceSet = false;
            OffsetX = 0;
            OffsetY = 0;
        }
        public void CreateMapping(List<MILServer.PatternMatchResult> results, double capture_x, double capture_y,
                                  int image_width, int image_height)
        {
            if (results.Count == 0)
                return;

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

            if (!IsReferenceSet)
            {
                var reference = positions.OrderBy(p => p.Distance).First();  // 第一張有效影像中最靠近中心的晶粒
                ReferenceX = reference.X;
                ReferenceY = reference.Y;
                IsReferenceSet = true;
            }

            CalculateOffset(positions);
            foreach (var position in positions)
            {
                AddDie(position.X, position.Y, position.Distance);
            }
        }
        public void ResetOrigin()
        {
            DieData origin = null;                 // 最靠近手動指定位置的晶粒
            double min_distance = double.MaxValue; // 最短距離平方
            foreach (var die in WaferMap.GetAllDies())
            {
                double dx = die.MachineX - Parameter.OriginX;  // 與指定原點的 X 距離
                double dy = die.MachineY - Parameter.OriginY;  // 與指定原點的 Y 距離
                double distance = dx * dx + dy * dy;           // 距離平方
                if (distance < min_distance)
                {
                    min_distance = distance;
                    origin = die;
                }
            }

            if (origin != null)
                WaferMap.ResetUV(origin.MapX, origin.MapY);
        }
        #endregion
    }
}
