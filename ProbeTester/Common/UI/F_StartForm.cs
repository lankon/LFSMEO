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
using ProbeTester.Logic;

namespace ProbeTester.UI
{
    public partial class F_StartForm : Form
    {
        public F_StartForm(IServiceProvider serviceProvider, IProbeTesterMachine machine,
                           ICameraDisplayService cameraDisplayService, IF_CameraButton cameraButton,
                           IFunction_Camera function_Camera, IMachineContext machineContext,
                           IF_AxisPosTable axisPosTable,
                           F_StartFormLogic startFormLogic)
        {
            InitializeComponent();
            Disposed += (sender, args) => MILServerMatcher.Dispose();

            ServiceProvider = serviceProvider;
            Machine = machine;
            StartFormLogic = startFormLogic;
            CameraDisplayService = cameraDisplayService;
            CameraButton = cameraButton;
            FuncCamera = function_Camera;
            MachineContext = machineContext;
            AxisPosTable = axisPosTable;

            InitialForm();
        }

        #region parameter define
        private F_StartFormLogic StartFormLogic;
        private F_AxisMoveTable AxisTable;
        private IMachineContext MachineContext;
        private ICameraDisplayService CameraDisplayService;
        private IF_CameraButton CameraButton;
        private IFunction_Camera FuncCamera;
        private IServiceProvider ServiceProvider;
        private IProbeTesterMachine Machine;
        private IF_AxisPosTable AxisPosTable;
        private readonly MILServer MILServerMatcher = new MILServer();
        private string MILServerTemplateFile;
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
            //CameraDisplay = new CameraDisplayPanel();
            //this.panel1.Controls.Add(CameraDisplay);
            //CameraDisplay.Dock = System.Windows.Forms.DockStyle.Fill;
            //CameraDisplay.Location = new System.Drawing.Point(0, 0);
            //CameraDisplay.Name = "CameraDisplay_1";
            //CameraDisplay.Size = new System.Drawing.Size(807, 523);
            //CameraDisplay.TabIndex = 0;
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
            //GC.Collect();

            //using (OpenFileDialog ofd = new OpenFileDialog())
            //{
            //    //ofd.Filter = "Image Files|*.bmp;*.jpg;*.png;*.tif";
            //    //if (ofd.ShowDialog() == DialogResult.OK)
            //    {
            //        // 讀取圖片檔案
            //        // 注意：直接 new Bitmap(path) 會導致檔案被程式鎖住
            //        // 建議用以下方式讀取，讀完後檔案就不會被佔用
            //        string fileName = "C:\\Users\\lankon\\Desktop\\Desktop.PNG";
            //        using (FileStream fs = new FileStream(fileName, FileMode.Open, FileAccess.Read))
            //        {
            //            Bitmap bmp = new Bitmap(fs);

            //            // 丟進你的 Panel 測試
            //            CameraDisplay.CurrentImage = (Bitmap)bmp.Clone();
            //        }
            //    }
            //}
            var MainTask = ServiceProvider.GetRequiredService<IBaseMainTask>();
            
            //MainTask.SetTask<TaskInitial>();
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

        private async void Btn_MILServerTest_Click(object sender, EventArgs e)
        {
            Tool.F_Monitor f_Monitor = new Tool.F_Monitor();
            f_Monitor.Show();
            return;


            string save_path = AppDomain.CurrentDomain.BaseDirectory + "\\Setting\\Teach.bmp";
            CameraDisplayService.SaveFullImage(MachineContext.ScanCCD, save_path);


            return;

            string templateFile;
            string sourceFile;

            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "圖片檔案|*.bmp;*.png;*.jpg;*.jpeg;*.tif;*.tiff|所有檔案|*.*";
                dialog.Multiselect = false;
                dialog.Title = "選擇樣板圖";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                templateFile = dialog.FileName;

                dialog.FileName = string.Empty;
                dialog.Title = "選擇待搜尋圖";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                sourceFile = dialog.FileName;
            }

            Btn_MILServerTest.Enabled = false;
            try
            {
                //比對放到背景執行，避免影像處理期間凍結表單。
                MILServerTestResult testResult = await Task.Run(
                    () => RunMILServerTest(templateFile, sourceFile));

                if (IsDisposed || Disposing)
                    return;
                List<MILServer.PatternMatchResult> results = testResult.Matches;
                StringBuilder message = new StringBuilder();
                message.AppendLine("樣板圖：" + Path.GetFileName(templateFile));
                message.AppendLine("待搜尋圖：" + Path.GetFileName(sourceFile));
                message.AppendLine("找到數量：" + results.Count);

                if (results.Count == 0)
                    message.AppendLine("沒有找到符合條件的樣板。");

                for (int i = 0; i < results.Count; i++)
                {
                    MILServer.PatternMatchResult result = results[i];
                    message.AppendLine(string.Format(
                        "{0}. CenterX={1:F2}, CenterY={2:F2}, Angle={3:F2}, Score={4:F2} (RawX={5:F2}, RawY={6:F2})",
                        i + 1, result.CenterX, result.CenterY,
                        result.Angle, result.Score, result.X, result.Y));
                }

                message.AppendLine("結果圖片：" + testResult.ImageFile);

                MessageBox.Show(this, message.ToString(), "PatternMatch測試",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing)
                    MessageBox.Show(this, "PatternMatch測試失敗：" + ex.Message,
                        "PatternMatch測試", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed && !Disposing)
                    Btn_MILServerTest.Enabled = true;
            }
        }

        //[重用樣板；每次搜尋影像的讀取、鎖定與釋放皆由MILServer處理]
        private MILServerTestResult RunMILServerTest(string templateFile, string sourceFile)
        {
            if (!string.Equals(MILServerTemplateFile, templateFile, StringComparison.OrdinalIgnoreCase))
            {
                MILServerMatcher.SetTemplate(templateFile);
                MILServerTemplateFile = templateFile;
            }

            MILServerMatcher.ScoreMin = 40;
            MILServerMatcher.MaxSearch = 100;
            MILServerMatcher.StartAngle = 0;
            MILServerMatcher.AngleRange = 5;

            string imageFile = CreateMILServerResultImageFile();
            long record_time;
            // 計時包含搜尋圖讀取、比對與結果存圖。
            Tool.ResetTimeCount(out record_time);
            List<MILServer.PatternMatchResult> results = MILServerMatcher.PatternMatch(sourceFile, imageFile);
            Tool.GetTime(record_time, "us");
            return new MILServerTestResult { Matches = results, ImageFile = imageFile };
        }

        private class MILServerTestResult
        {
            public List<MILServer.PatternMatchResult> Matches { get; set; }
            public string ImageFile { get; set; }
        }

        //[應用層只決定結果圖片的儲存位置]
        private static string CreateMILServerResultImageFile()
        {
            string directory = @"C:\Users\User\Desktop\Image";
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, "wafer_match_result_" +
                DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" +
                Guid.NewGuid().ToString("N").Substring(0, 8) + ".bmp");
        }

        private void Btn_Scan_Click(object sender, EventArgs e)
        {
            var MainTask = ServiceProvider.GetRequiredService<IBaseMainTask>();
            MainTask.SetTask<Task_Scan>();
            MainTask.Run();
        }

        
    }
}
