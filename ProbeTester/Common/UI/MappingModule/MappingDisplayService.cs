using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

using ProbeTester.Base.MappingModule;

namespace ProbeTester.UI.MappingModule
{
    public class MappingDisplayService : IMappingDisplayService
    {
        #region parameter
        private MappingDisplayPanel DisplayPanel;  // 晶圓畫布
        private SynchronizationContext UIContext;  // 建立畫布的 UI 執行緒
        #endregion

        #region private function
        // 依掃描順序執行清圖、新增晶粒及原點平移。
        private void Post(Action action)
        {
            UIContext.Post(_ =>
            {
                if (!DisplayPanel.IsDisposed)
                    action();
            }, null);
        }
        #endregion

        #region public function
        public void DockDisplayToPanel(Panel container)
        {
            DisplayPanel = new MappingDisplayPanel { Dock = DockStyle.Fill };
            container.Controls.Add(DisplayPanel);
            UIContext = SynchronizationContext.Current;
        }
        public void Clear()
        {
            Post(DisplayPanel.Clear);
        }
        public void Initialize(MappingViewParameter view)
        {
            Post(() => DisplayPanel.SetMappingData(new MappingData(-1,-1), view));
        }
        public void AddDies(IReadOnlyList<Point> dies)
        {
            if (dies.Count > 0)
                Post(() => DisplayPanel.AddCells(dies, Color.White));
        }
        public void ResetOrigin(Point origin)
        {
            Post(() => DisplayPanel.ResetOrigin(origin));
        }
        public void UpdateCellColor(int x, int y, Color color)
        {
            Post(() => DisplayPanel.UpdateCellColor(x, y, color));
        }
        public void FitWindow()
        {
            Post(DisplayPanel.FitWindow);
        }
        #endregion
    }
}
