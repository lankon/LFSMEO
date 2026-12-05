using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

using AAMachine.Base;
using AAMachine.Logic;
using AAMachine.UI;
using AAMachine.Machine;

using AAMachine.Machine.BDSA.Task;
using AAMachine.Machine.BDSA.UI;
using AAMachine.Machine.DETester.Task;

namespace AAMachine
{
    public static class AAMachineAssemble
    {
        public static IServiceCollection AddAAMachineServices(this IServiceCollection services)
        {
            //[AAMachineMachine]
            services.AddSingleton<IAAMachineMachine, AAMachineMachine>();

            //[Device]
            //services.AddSingleton<ILightEngineCommand, Virtual_LEA_Command>();
            //services.AddSingleton<ILightEngineCommand, Z23A_API_Command>();
            //services.AddSingleton<ILightEngineFunction, LightEngineFunction>();

            //[Thread]
            services.AddSingleton<IBaseMainTask, MainTask>();
            //services.AddSingleton<IBaseMainTaskMulti, MainTaskMulti>();
            services.AddSingleton<IBaseTaskDependence, BaseTaskDependence>();
            // 要再想一下,不應該所有機型的Thread都要在這邊定義
            services.AddTransient<Task_MotionInitialize_MirrorAA>();
            services.AddTransient<Task_MotionInitialize_DETester>();
            services.AddSingleton<MachineContext>();
            services.AddTransient<Task_MotionInitialize_BDSA>();

            //[Form]
            services.AddSingleton<F_MainForm>();
            services.AddSingleton<F_StartForm>();
            services.AddSingleton<F_ImageProcessing>();
            services.AddSingleton<F_StartForm_ButtonGroup>();
            //services.AddSingleton<F_DataCalculate>();
            //services.AddSingleton<F_Recipe>();
            //services.AddSingleton<F_DAQ_SamplingTest>();
            //services.AddSingleton<IF_StatusBox, F_StatusBox>();
            //services.AddSingleton<IF_ProgressBar, F_ProgressBar>();
            //services.AddSingleton<F_DAQ_Chart>();

            //[Form]
            //退出Form後即close掉,要用再new
            services.AddTransient<F_OEM_Setting>();
            services.AddTransient<F_Equipment_Setting>();
            //services.AddSingleton<IF_ParameterSetting, F_ParameterSetting>();
            services.AddTransient<IF_StateControl, F_StateControl>();   //一個Thread會有獨立的一個StateControl

            //[Form Logic]
            services.AddSingleton<F_MainFormLogic>();
            services.AddSingleton<F_StartFormLogic>();
            //services.AddSingleton<F_DataCalculateLogic>();
            //services.AddSingleton<F_DAQ_ChartLogic>();

            //[Logic]
            services.AddSingleton<MachineContext>();
            //services.AddSingleton<IWriteFile, RGBTesterDataFile>();
            //services.AddSingleton<ProbeTesterFunction>();
            //services.AddSingleton<TestResultDataBase>();

            return services;
        }
    
    
        public static void AddAAMachineServices_BDSA(this IServiceCollection services)
        {
            //[Form]
            //退出Form後即close掉,要用再new
            //services.AddTransient<F_BackSetting>();
        }
    }
}
