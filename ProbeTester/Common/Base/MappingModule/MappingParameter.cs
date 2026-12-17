namespace ProbeTester.Base.MappingModule
{
    public enum MappingViewMode
    {
        Fixed,    // 固定顯示範圍
        AutoFit   // 依載入的晶粒範圍顯示
    }

    public class MappingViewParameter
    {
        public MappingViewMode Mode { get; set; }  // 顯示模式
        public int MinX { get; set; }               // 最小 X 索引
        public int MaxX { get; set; }               // 最大 X 索引
        public int MinY { get; set; }               // 最小 Y 索引
        public int MaxY { get; set; }               // 最大 Y 索引
    }

    /// <summary>
    /// 測試檔格式及晶圓顯示方向。
    /// </summary>
    public class MappingSetting
    {
        public string XKeyWord { get; set; }       // X 座標欄位
        public string YKeyWord { get; set; }       // Y 座標欄位
        public int Customer { get; set; }          // 0 一般、1 AMIDA、2 Poworld
        public int XDirection { get; set; } = 1;   // X 軸方向
        public int YDirection { get; set; } = 1;   // Y 軸方向
    }

    /// <summary>
    /// 各測試項目的繪圖條件，保留使用者輸入的數字格式。
    /// </summary>
    public class MappingCondition
    {
        public string Item { get; set; }   // 測試項目
        public string Start { get; set; }  // 色階起始值
        public string End { get; set; }    // 色階結束值
        public string Step { get; set; }   // 色階間距
    }
}
