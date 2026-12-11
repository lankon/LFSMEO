
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using ProbeTester.Base.Equipment_Setting;

namespace ProbeTester.Series
{
    public interface IMachineContext
    {
        eSeries GetMachineSeriesType();

        // 軸定義
        void SetAxisDefine();
        int Axis_X { get; set; }
        int Axis_Y { get; set; }
        int Axis_Z { get; set; }
        int Axis_A { get; set; }

        int Axis_Z1 { get; set; }
        int Axis_Z2 { get; set; }

        // CCD定義
        void SetCCDDefine();
        int ScanCCD { get; set; }
    }
}
