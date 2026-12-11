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
        // CCD定義

        #region parameter define
        public int ScanCCD { get; set; } = -1;
        #endregion

        public void SetCCDDefine()
        {
            eSeries type = GetMachineSeriesType();

            if (type == eSeries.VFP)
                SetCCDDefine_VFP();
        }

        private void SetCCDDefine_VFP()
        {
            ScanCCD = (int)CCD_NAME.CCD_0;
        }
    }
}
