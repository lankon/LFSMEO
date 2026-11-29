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
        public class AxisDefine
        {
            public int Axis_X { get; set; } = -1;
            public int Axis_Y { get; set; } = -1;
            public int Axis_Z { get; set; } = -1;
            public int Axis_A { get; set; } = -1;

            public int Axis_Z1 { get; set; } = -1;
            public int Axis_Z2 { get; set; } = -1;

            private MachineContext Context;

            public void Initialize(MachineContext func)
            {
                Context = func;
            }

            public void SetAxisDefine()
            {
                // 要分辨機型
                eSeries type = Context.GetMachineSeriesType();

                if (type == eSeries.VFP)
                    SetAxisDefine_VFP();

            }

            #region private function
            private void SetAxisDefine_VFP()
            {
                Axis_X = (int)AXIS_NAME.AXIS_X;
                Axis_Y = (int)AXIS_NAME.AXIS_Y;
                Axis_A = (int)AXIS_NAME.AXIS_A;
                Axis_Z1 = (int)AXIS_NAME.AXIS_P;
                Axis_Z2 = (int)AXIS_NAME.AXIS_Q;
            }
            #endregion
        }
    }
}
