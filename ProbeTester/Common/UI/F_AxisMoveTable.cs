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
using ProbeTester.Series;

namespace ProbeTester.UI
{
    public partial class F_AxisMoveTable : Form
    {
        public F_AxisMoveTable(IServiceProvider serviceProvider, IFunction_MotionCard function_MotionCard,
                               IMachineContext machineContext)
        {
            InitializeComponent();

            ServiceProvider = serviceProvider;
            DML = function_MotionCard;
            Machine = machineContext;

            InitialForm();
        }

        #region parameter define
        private int Axis1, Axis2, Axis3, Axis4;
        private IFunction_MotionCard DML;
        private IMachineContext Machine;
        IServiceProvider ServiceProvider;
        #endregion

        #region private function
        private void InitialForm()
        {
            ReadAllEnumSetting();
            UpdateEnumSettingToForm();

            ShowHint();

            if (ApplicationSetting.Get_Int_Recipe<eF_Equipment_Setting>((int)eF_Equipment_Setting.Cmbx_ShowFormName) == 1)
                Tool.ShowFormName(this);

            SetAxisDefine();
        }
        void ShowHint()
        {

        }
        private void ReadAllEnumSetting()
        {
            //ApplicationSetting.ReadAllRecipe<eOEMSetting>();
            //ApplicationSetting.ReadAllRecipe<eF_StartForm>();

            //string recipe_name = ApplicationSetting.Get_String_Recipe<eF_Recipe>((int)eF_Recipe.TxtBx_CurRecipeName);
            //ApplicationSetting.ReadAllRecipe<eF_StartFormRecipe>(recipe_name);
        }
        private void UpdateEnumSettingToForm()
        {
            //ApplicationSetting.UpdataRecipeToForm<eF_StartForm>(this);
            //ApplicationSetting.UpdataRecipeToForm<eF_StartFormRecipe>(this);
        }
        private void SaveAllEnumSetting()
        {
            //ApplicationSetting.SaveRecipeFromForm<eF_StartForm>(this);

            //string recipe_name = ApplicationSetting.Get_String_Recipe<eF_Recipe>((int)eF_Recipe.TxtBx_CurRecipeName);
            //ApplicationSetting.SaveRecipeFromForm<eF_StartFormRecipe>(this, recipe_name);
        }
        private void UpdatePage()
        {
            ReadAllEnumSetting();
            UpdateEnumSettingToForm();
        }
        private void LeavePage()
        {
        }
        private void SetAxisDefine()
        {
            Axis1 = Machine.Axis_Y;
            Axis2 = Machine.Axis_X;
            //Axis3 = Machine.Axis_Z;
        }
        #endregion

        #region public function
        public void ShowFormName(bool show)
        {

        }
        #endregion

        private void Btn_MoveMode_Click(object sender, EventArgs e)
        {
            SINGLE_MOVE_MODE current_mode = DML.GetSingleMoveMode();
            int next_mode = ((int)current_mode + 1) % Enum.GetNames(typeof(SINGLE_MOVE_MODE)).Length;

            if ((SINGLE_MOVE_MODE)next_mode == SINGLE_MOVE_MODE.CONTINUOUS_SLOW)
                Btn_MoveMode.Text = "Slow";
            else if ((SINGLE_MOVE_MODE)next_mode == SINGLE_MOVE_MODE.CONTINUOUS_FAST)
                Btn_MoveMode.Text = "Fast";
            else if ((SINGLE_MOVE_MODE)next_mode == SINGLE_MOVE_MODE.CONTINUOUS_NORMAL)
                Btn_MoveMode.Text = "Normal";
            else
                Btn_MoveMode.Text = "Index";

            DML.SetSingleMoveMode((SINGLE_MOVE_MODE)next_mode);
        }

        private void Btn_Axis2_P_MouseUp(object sender, MouseEventArgs e)
        {
            if (DML.GetSingleMoveMode() == SINGLE_MOVE_MODE.INDEX)
                return;

            bool res = DML.StopAxisMove(Axis2);
        }

        private void Btn_Axis1_P_MouseDown(object sender, MouseEventArgs e)
        {
            double index_move_step = 0; // 之後補
            DML.SingleMove(Axis1, 0, index_move_step);
        }

        private void Btn_Axis1_M_MouseDown(object sender, MouseEventArgs e)
        {
            double index_move_step = 0; // 之後補
            DML.SingleMove(Axis1, 1, index_move_step);
        }

        private void Btn_Axis2_M_MouseDown(object sender, MouseEventArgs e)
        {
            double index_move_step = 0; // 之後補
            DML.SingleMove(Axis2, 1, index_move_step);
        }

        private void Btn_Axis1_P_MouseUp(object sender, MouseEventArgs e)
        {
            if (DML.GetSingleMoveMode() == SINGLE_MOVE_MODE.INDEX)
                return;

            bool res = DML.StopAxisMove(Axis1);
        }

        private void Btn_Axis2_P_MouseDown(object sender, MouseEventArgs e)
        {
            double index_move_step = 0; // 之後補
            DML.SingleMove(Axis2, 0, index_move_step);
        }

        private void F_Equipment_Setting_VisibleChanged(object sender, EventArgs e)
        {
            if (!this.Visible)
            {
                SaveAllEnumSetting();
                ReadAllEnumSetting();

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

        
    }
}
