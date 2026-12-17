using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProbeTester.Base.MappingModule
{
    public interface IMappingDisplayService
    {
        void DockDisplayToPanel(Panel container);
        void Clear();
        void Initialize(MappingViewParameter view);
        void AddDies(IReadOnlyList<Point> dies);
        void ResetOrigin(Point origin);
        void UpdateCellColor(int x, int y, Color color);
        void FitWindow();
    }
}
