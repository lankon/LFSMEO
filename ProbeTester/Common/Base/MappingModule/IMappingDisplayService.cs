using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProbeTester.Base.MappingModule
{
    /// <summary>
    /// 提供晶圓圖的顯示與更新功能。
    /// </summary>
    public interface IMappingDisplayService
    {
        /// <summary>
        /// 將晶圓畫布加入指定面板並填滿面板。
        /// </summary>
        void DockDisplayToPanel(Panel container);

        /// <summary>
        /// 清除Mapping圖片上的所有晶粒。
        /// </summary>
        void Clear();

        /// <summary>
        /// 依指定的顯示設定初始化晶圓圖。
        /// </summary>
        void Initialize(MappingViewParameter view);

        /// <summary>
        /// 依座標清單批次新增晶粒。
        /// </summary>
        void AddDies(IReadOnlyList<Point> dies);

        /// <summary>
        /// 以指定座標為新原點，平移所有晶粒座標。
        /// </summary>
        void ResetOrigin(Point origin);

        /// <summary>
        /// 更新指定座標的晶粒顏色。
        /// </summary>
        void UpdateCellColor(int x, int y, Color color);

        /// <summary>
        /// 調整縮放比例，讓晶圓圖完整顯示在視窗內。
        /// </summary>
        void FitWindow();
    }
}
