using DeviceCore;
using Microsoft.Extensions.DependencyInjection;
using ProbeTester.Base;
using ProbeTester.Base.Equipment_Setting;
using ProbeTester.Series;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ToolFunction;


namespace ProbeTester.Logic
{
    public class F_StartFormLogic
    {
        public F_StartFormLogic(IProbeTesterMachine machine, IServiceProvider serviceProvider,
                                IMachineContext machineContext)
        {
            Machine = machine;
            MachineContext = machineContext;
            ServiceProvider = serviceProvider;
        }

        #region parameter define
        IProbeTesterMachine Machine;
        IServiceProvider ServiceProvider;
        IMachineContext MachineContext;
        #endregion

        #region public function
        
        public void SetVirtual_IO_Rule()
        {
            eSeries series = MachineContext.GetMachineSeriesType();
            
            if(series == eSeries.VFP)
            {
                Machine.DIOL.AddIORule(EIOName.Sphere, true, (EIOName.SphereUpSensor, true), (EIOName.SphereDownSensor, false));
                Machine.DIOL.AddIORule(EIOName.Sphere, false, (EIOName.SphereUpSensor, false), (EIOName.SphereDownSensor, true));
                Machine.DIOL.AddIORule(EIOName.DustCoverIdle, true, (EIOName.DustcoverIdleSensor, true));
                Machine.DIOL.AddIORule(EIOName.DustCoverIdle, false, (EIOName.DustcoverIdleSensor, false));
                Machine.DIOL.AddIORule(EIOName.DustCoverWork, true, (EIOName.DustcoverWorkSensor, true));
                Machine.DIOL.AddIORule(EIOName.DustCoverWork, false, (EIOName.DustcoverWorkSensor, false));
            }
            else
            {
                Machine.DIOL.AddIORule(EIOName.CCD_FiducialMaskWork, true, (EIOName.CCD_FiducialMaskWork_Sensor, true));
                Machine.DIOL.AddIORule(EIOName.CCD_FiducialMaskWork, false, (EIOName.CCD_FiducialMaskWork_Sensor, false));
                Machine.DIOL.AddIORule(EIOName.CCD_FiducialMaskIdle, true, (EIOName.CCD_FiducialMaskIdle_Sensor, true));
                Machine.DIOL.AddIORule(EIOName.CCD_FiducialMaskIdle, false, (EIOName.CCD_FiducialMaskIdle_Sensor, false));
            }
        }
        #endregion

        #region private function
        #endregion
    }
}
