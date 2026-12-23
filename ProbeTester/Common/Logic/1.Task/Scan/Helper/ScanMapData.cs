using System.Collections.Generic;

namespace ProbeTester.Logic
{
    /// <summary>
    /// 依 Mapping 索引存放整片晶圓的晶粒資料。
    /// </summary>
    public class ScanMapData
    {
        #region parameter
        private readonly Dictionary<(int MapX, int MapY), DieData> Dies = new Dictionary<(int MapX, int MapY), DieData>();

        public int Count
        {
            get { return Dies.Count; }
        }
        #endregion

        #region public function
        public void Clear()
        {
            Dies.Clear();
        }
        public void Add(DieData die)
        {
            Dies.Add((die.MapX, die.MapY), die);
        }
        public bool IsExist(int map_x, int map_y)
        {
            return Dies.ContainsKey((map_x, map_y));
        }
        public DieData GetDie(int map_x, int map_y)
        {
            return Dies[(map_x, map_y)];
        }
        public IReadOnlyCollection<DieData> GetAllDies()
        {
            return Dies.Values;
        }
        /// <summary>
        /// Mapping座標轉換，將所有晶粒的 Mapping 座標平移 origin_map_x, origin_map_y。
        /// </summary>
        public void ResetUV(int origin_map_x, int origin_map_y)
        {
            var dies = new List<DieData>(Dies.Values);  // 平移前的晶粒資料
            Dies.Clear();

            foreach (var die in dies)
            {
                Add(new DieData(die.MapX - origin_map_x, die.MapY - origin_map_y,
                                die.MachineX, die.MachineY, die.DistanceToCenter));
            }
        }
        #endregion
    }

    /// <summary>
    /// 單顆晶粒的 Mapping 索引及晶粒中心機械座標。
    /// </summary>
    public class DieData
    {
        public DieData(int map_x, int map_y, double machine_x, double machine_y, double distance_to_center = double.MaxValue)
        {
            MapX = map_x;
            MapY = map_y;
            MachineX = machine_x;
            MachineY = machine_y;
            DistanceToCenter = distance_to_center;
        }

        #region parameter
        public int MapX { get; }                      // Mapping X 索引
        public int MapY { get; }                      // Mapping Y 索引
        public double MachineX { get; set; }          // 機械 X 座標，單位 mm
        public double MachineY { get; set; }          // 機械 Y 座標，單位 mm
        public double DistanceToCenter { get; set; }  // 晶粒距離影像中心的距離，單位 Pixel
        #endregion
    }
}
