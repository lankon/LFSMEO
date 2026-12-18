using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;

using ToolFunction;
using DeviceCore;
using ProbeTester.Base;

namespace ProbeTester.Series.VFP.UI
{
    public partial class F_AxisPosTable_VFP : Form, IF_AxisPosTable
    {
        public F_AxisPosTable_VFP(IServiceProvider serviceProvider, IFunction_MotionCard function_MotionCard,
                                  IMachineContext machineContext)
        {
            InitializeComponent();

            InitialForm();

            ServiceProvider = serviceProvider;
            DML = function_MotionCard;
            MachineContext = machineContext;
        }

        #region parameter define
        List<Panel> PnlPartList = new List<Panel>();
        private int curPnlPart = 0;
        private IServiceProvider ServiceProvider;
        private IFunction_MotionCard DML;
        private IMachineContext MachineContext;
        #endregion

        #region private function
        private void SetHint()
        {
        }
        private void InitialForm()
        {
            SetPnlPartPos(Pnl_Part1);

            SetHint();

            if (ApplicationSetting.Get_Int_Recipe<eF_Equipment_Setting>((int)eF_Equipment_Setting.Cmbx_ShowFormName) == 1)
                Tool.ShowFormName(this);

            PnlPartList.Add(Pnl_Part1);
            PnlPartList.Add(Pnl_Part2);
        }
        private void SetPnlPartPos(Panel pnl)   //應該可以移到ToolFunction
        {
            pnl.Location = new Point(0, 0);
            pnl.BringToFront();
        }
        private int NextPnlPart(List<Panel> list, int index)
        {
            index = index + 1;

            if (index >= list.Count)
                index = 0;

            SetPnlPartPos(list[index]);

            return index;
        }
        private int PreviousPnlPart(List<Panel> list, int index)
        {
            index = index - 1;

            if (index < 0)
                index = 0;

            SetPnlPartPos(list[index]);

            return index;
        }
        private void UpdatePage()
        {
            //var UserPrivilege = ServiceProvider.GetRequiredService<IF_UserPrivilegeLogic>();

            //bool oem = UserPrivilege.AtLeastOEM();
            //bool eng = UserPrivilege.AtLeastEng();

            //Btn_DAQ_Chart.Visible = oem;
            //Btn_OEM_Setting.Enabled = oem;
            //Btn_ParameterSetting.Enabled = eng;
        }
        private void StartUpdatePosition(bool start)
        {
            if (start == true)
                Timer_UpdatePosition.Start();
            else
                Timer_UpdatePosition.Stop();
        }
        #endregion

        #region  public function
        public void StartUpdatePositionInvoke(bool start)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() =>
                {
                    StartUpdatePosition(start);
                }));
            }
            else
            {
                StartUpdatePosition(start);
            }
        }
        #endregion

        private void Btn_PreviousPnlPart_Click(object sender, EventArgs e)
        {
            curPnlPart = PreviousPnlPart(PnlPartList, curPnlPart);
        }

        private void Btn_NextPnlPart_Click(object sender, EventArgs e)
        {
            curPnlPart = NextPnlPart(PnlPartList, curPnlPart);
        }

        private void F_StartForm_ButtonGroup_VisibleChanged(object sender, EventArgs e)
        {
            if (!this.Visible)
            {
                ////儲存參數
                //ApplicationSetting.SaveRecipeFromForm<eF_Equipment_Setting>(this);
                //ApplicationSetting.SaveRecipeFromForm<eMachineSetting>(this);
                ////重新讀取變數值
                //ApplicationSetting.ReadAllRecipe<eF_Equipment_Setting>();
                //ApplicationSetting.ReadAllRecipe<eMachineSetting>();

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

        private void Timer_UpdatePosition_Tick(object sender, EventArgs e)
        {
            TxtBx_XPos.Text = DML.GetPosition(MachineContext.Axis_X).ToString("000.000");
            TxtBx_YPos.Text = DML.GetPosition(MachineContext.Axis_Y).ToString("000.000");
            TxtBx_Z1Pos.Text = DML.GetPosition(MachineContext.Axis_Z1).ToString("000.000");
            TxtBx_Z2Pos.Text = DML.GetPosition(MachineContext.Axis_Z2).ToString("000.000");
            TxtBx_APos.Text = DML.GetPosition(MachineContext.Axis_A).ToString("000.000");
        }
    }
}
