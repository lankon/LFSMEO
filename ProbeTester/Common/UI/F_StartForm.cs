using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using Microsoft.Extensions.DependencyInjection;

using ToolFunction;
using DeviceCore;
using ProbeTester.Base;
using ProbeTester.Base.MappingModule;
using ProbeTester.Logic;

namespace ProbeTester.UI
{
    public partial class F_StartForm : Form
    {
        public F_StartForm(IServiceProvider serviceProvider, IProbeTesterMachine machine,
                           ICameraDisplayService cameraDisplayService, IF_CameraButton cameraButton,
                           IFunction_Camera function_Camera, IMachineContext machineContext,
                           IF_AxisPosTable axisPosTable, IBaseMainTask mainTask,
                           IMappingDisplayService mapping_display_service, 
                           F_ScanTeach f_ScanTeach, F_StartFormLogic startFormLogic)
        {
            InitializeComponent();

            ServiceProvider = serviceProvider;
            Machine = machine;
            StartFormLogic = startFormLogic;
            CameraDisplayService = cameraDisplayService;
            CameraButton = cameraButton;
            FuncCamera = function_Camera;
            MachineContext = machineContext;
            AxisPosTable = axisPosTable;
            MainTask = mainTask;
            MappingDisplayService = mapping_display_service;
            ScanTeach = f_ScanTeach;

            InitialForm();
        }

        #region parameter define
        private F_ScanTeach ScanTeach;
        private F_StartFormLogic StartFormLogic;
        private F_AxisMoveTable AxisTable;
        private IMachineContext MachineContext;
        private ICameraDisplayService CameraDisplayService;
        private IF_CameraButton CameraButton;
        private IFunction_Camera FuncCamera;
        private IServiceProvider ServiceProvider;
        private IProbeTesterMachine Machine;
        private IF_AxisPosTable AxisPosTable;
        private IBaseMainTask MainTask;
        private readonly IMappingDisplayService MappingDisplayService;  // 晶圓顯示服務
        #endregion

        #region private function
        void InitialForm()
        {
            ReadAllEnumRecipe();
            ApplicationSetting.UpdataRecipeToForm<eF_Equipment_Setting>(this);

            CreateDynamicElemet();
            StartFormLogic.SetVirtual_IO_Rule();

            AxisTable = new F_AxisMoveTable(ServiceProvider, Machine.DML, MachineContext);
            Tool.SetForm(Pnl_DockAxisMove, AxisTable);
            AxisTable.Show();

            Tool.SetForm(Pnl_OperateDock, ScanTeach);
            ScanTeach.Show();

            var axis_pos = ServiceProvider.GetRequiredService<IF_AxisPosTable>();
            if (axis_pos is Form form)
            {
                Tool.SetForm(Pnl_CurAxisPosDock, form);
                form.Show();
            }

            ShowHint();

            if (ApplicationSetting.Get_Int_Recipe<eF_Equipment_Setting>((int)eF_Equipment_Setting.Cmbx_ShowFormName) == 1)
                Tool.ShowFormName(this);
        }
        private void ReadAllEnumRecipe()
        {
            ApplicationSetting.ReadAllRecipe<eF_Equipment_Setting>();
            ApplicationSetting.ReadAllRecipe<eF_Equipment_Setting>();
        }
        void ShowHint()
        {
        }
        private void CreateDynamicElemet()
        {
            MappingDisplayService.DockDisplayToPanel(Pnl_MappingDock);
        }
        private void UpdatePage()
        {
            AxisPosTable.StartUpdatePositionInvoke(true);   // 軸位置顯示更新

            // 更新CCD顯示
            CameraDisplayService.SwitchToCameraDisplay(CameraButton.GetCurrentBtnNum());
            CameraDisplayService.DockDisplayToPanel(Pnl_CCD);
            CameraDisplayService.FitWindow(CameraButton.GetCurrentBtnNum());
            FuncCamera.StartLive(CameraButton.GetCurrentBtnNum());
        }
        private void LeavePage()
        {
            AxisPosTable.StartUpdatePositionInvoke(false);
        }
        #endregion

        #region public function
        #endregion

        private void Btn_Start_Click(object sender, EventArgs e)
        {
            MainTask.SetTask<Task_MachineInitialize>();
            MainTask.Run();
        }

        private void F_StartForm_VisibleChanged(object sender, EventArgs e)
        {
            if (!this.Visible)
            {
                //SaveAllEnumSetting();
                //ReadAllEnumSetting();

                LeavePage();
                ////釋放記憶體資源
                //Tool.ReleaseButtonImages(this);
                //this.Close();
                //this.Dispose();
            }
            else
            {
                UpdatePage();
            }
        }

        private void Btn_MILServerTest_Click(object sender, EventArgs e)
        {
            Tool.F_Monitor f_Monitor = new Tool.F_Monitor();
            f_Monitor.Show();
            return;
        }

        private void Btn_Scan_Click(object sender, EventArgs e)
        {
            MainTask.SetTask<Task_Scan>();
            MainTask.Run();
        }

        private void Btn_ResetMappingZoom_Click(object sender, EventArgs e)
        {
            MappingDisplayService.FitWindow();
        }
    }
}
