using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DeviceCore;
using ProbeTester.Base;
using ProbeTester.Base.Equipment_Setting;

namespace ProbeTester.Series
{
    public partial class MachineContext
    {
        // 軸定義

        #region parameter define
        public int Axis_X { get; set; } = -1;
        public int Axis_Y { get; set; } = -1;
        public int Axis_Z { get; set; } = -1;
        public int Axis_A { get; set; } = -1;

        public int Axis_Z1 { get; set; } = -1;
        public int Axis_Z2 { get; set; } = -1;
        #endregion

        public void SetAxisDefine()
        {
            eSeries type = GetMachineSeriesType();

            if (type == eSeries.VFP)
                SetAxisDefine_VFP();
        }

        private void SetAxisDefine_VFP()
        {
            Axis_X = (int)AXIS_NAME.AXIS_X;
            Axis_Y = (int)AXIS_NAME.AXIS_Y;
            Axis_A = (int)AXIS_NAME.AXIS_A;
            Axis_Z1 = (int)AXIS_NAME.AXIS_P;
            Axis_Z2 = (int)AXIS_NAME.AXIS_Q;
        }
    }
}
