using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

using ProbeTester.Base;
using ProbeTester.Base.Equipment_Setting;
using ToolFunction;

namespace ProbeTester.Series
{
    public partial class MachineContext
    {
        public MachineContext() 
        {
            InitialObjects();
        }

        #region parameter define
        public AxisDefine Axis { get; private set; } = new AxisDefine();
        #endregion

        #region private function
        private void InitialObjects()
        {
            Axis.Initialize(this);
        }
        #endregion

        #region public function
        public eSeries GetMachineSeriesType()
        {
            eSeries moduleType = (eSeries)ApplicationSetting.Get_Int_Recipe<eF_Equipment_Setting>((int)eF_Equipment_Setting.Cmbx_Series);
        
            return moduleType;
        }
        #endregion
    }
}
