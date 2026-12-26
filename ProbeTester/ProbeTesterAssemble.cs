using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

using RecipeManage.Base;
using RecipeManage.Logic;
using RecipeManage.UI;

using ProbeTester.Base;
using ProbeTester.Base.MappingModule;
using ProbeTester.Logic;
using ProbeTester.UI;
using ProbeTester.UI.MappingModule;
using ProbeTester.Series;
using ProbeTester.Series.VFP;
using ProbeTester.Base.Equipment_Setting;
using ToolFunction;

namespace ProbeTester
{
    public static class ProbeTesterAssemble
    {
        public static IServiceCollection AddProbeTesterServices(this IServiceCollection services)
        {
            //[ProbeTesterMachine]
            services.AddSingleton<IProbeTesterMachine, ProbeTesterMachine>();

            //[Device]
            //services.AddSingleton<ILightEngineCommand, Virtual_LEA_Command>();
            //services.AddSingleton<ILightEngineCommand, Z23A_API_Command>();
            //services.AddSingleton<ILightEngineFunction, LightEngineFunction>();

            //[Thread]
            services.AddSingleton<IBaseMainTask, MainTask>();
            //services.AddSingleton<IBaseMainTaskMulti, MainTaskMulti>();
            services.AddSingleton<IBaseTaskDependence, BaseTaskDependence>();
            
            //[Form]
            services.AddSingleton<F_MainForm>();
            services.AddSingleton<F_StartForm>();
            services.AddSingleton<F_StartForm_ButtonGroup>();
            services.AddSingleton<F_DataCalculate>();
            //services.AddSingleton<F_DAQ_SamplingTest>();
            services.AddSingleton<IF_StatusBox, F_StatusBox>();
            services.AddSingleton<F_ScanTeach>();
            services.AddSingleton<IF_ScanTeach>(sp => sp.GetRequiredService<F_ScanTeach>());
            //services.AddSingleton<IF_ProgressBar, F_ProgressBar>();
            //services.AddSingleton<F_DAQ_Chart>();

            //[Form]
            //退出Form後即close掉,要用再new
            services.AddTransient<F_OEM_Setting>();
            services.AddTransient<F_Equipment_Setting>();
            services.AddTransient<F_ScanParam>();
            services.AddTransient<F_ParameterSetting>();
            services.AddTransient<IF_Recipe, F_Recipe>();
            //services.AddSingleton<IF_ParameterSetting, F_ParameterSetting>();
            services.AddTransient<IF_OperationTips, F_OperationTips>();
            services.AddTransient<IF_StateControl, F_StateControl>();   //一個Thread會有獨立的一個StateControl

            //[Form Logic]
            services.AddSingleton<F_MainFormLogic>();
            services.AddSingleton<F_StartFormLogic>();
            services.AddSingleton<F_DataCalculateLogic>();
            //services.AddSingleton<F_DAQ_ChartLogic>();

            //[Logic]
            //services.AddSingleton<IWriteFile, RGBTesterDataFile>();
            services.AddSingleton<ProbeTesterFunction>();
            services.AddSingleton<ScanMapData>();
            services.AddSingleton<IMappingDisplayService, MappingDisplayService>();
            services.AddSingleton<IMachineContext, MachineContext>();
            services.AddSingleton<IF_RecipeLogic, F_RecipeLogic>();
            //services.AddSingleton<TestResultDataBase>();

            AddSeriesServices(services);


            return services;
        }

        private static void AddSeriesServices(IServiceCollection services)
        {
            ApplicationSetting.ReadAllRecipe<eF_Equipment_Setting>();

            IMachineContext context = new MachineContext();
            services.AddSingleton<IMachineContext>(context);

            eSeries series = context.GetMachineSeriesType();

            switch (series)
            {
                case eSeries.VFP:
                    services.AddVFPServices();
                    break;
                default:
                    throw new NotSupportedException($"Unsupported ProbeTester series: {series}");
            }
        }
    }
}
