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
using RecipeManage.Base;
using ProbeTester.Base;
using ProbeTester.Logic;

namespace ProbeTester.UI
{
    public partial class F_ScanTeach : Form, IF_ScanTeach
    {
        public F_ScanTeach(IServiceProvider serviceProvider)
        {
            InitializeComponent();

            ServiceProvider = serviceProvider;
            Btn_Teach.Click += Btn_Teach_Click;

            InitialForm();
        }

        #region parameter define
        private string AppPath = AppDomain.CurrentDomain.BaseDirectory;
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

            //Pnl_AlignmentImage.Disposed += (sender, e) => Pnl_AlignmentImage.BackgroundImage?.Dispose();
            //Pnl_StandardImage.Disposed += (sender, e) => Pnl_StandardImage.BackgroundImage?.Dispose();
        }
        private void ShowImage(Panel panel, string image_path)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => ShowImage(panel, image_path)));
                return;
            }

            if (!System.IO.File.Exists(image_path))
                return;

            Image old_image = panel.BackgroundImage; // 原本顯示的圖片
            using (Image image = Image.FromFile(image_path))
            {
                panel.BackgroundImage = new Bitmap(image);
            }
            panel.BackgroundImageLayout = ImageLayout.Zoom;
            old_image?.Dispose();
        }
        void ShowHint()
        {

        }
        private void ReadAllEnumSetting()
        {
            ApplicationSetting.ReadAllRecipe<eF_Recipe>();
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

            UpdateAlignmentImage();
            UpdateStandardImage();
        }
        private void LeavePage()
        {
        }  
        #endregion

        #region public function
        public void ShowFormName(bool show)
        {

        }
        public void UpdateAlignmentImage()
        {
            string cur_recipe_name = ApplicationSetting.Get_String_Recipe<eF_Recipe>((int)eF_Recipe.TxtBx_RecipeName);
            string image_path = AppPath + $"\\Setting\\Package\\{cur_recipe_name}\\AlignmentTemplate.bmp";
            ShowImage(Pnl_AlignmentImage, image_path);
        }
        public void UpdateStandardImage()
        {
            string cur_recipe_name = ApplicationSetting.Get_String_Recipe<eF_Recipe>((int)eF_Recipe.TxtBx_RecipeName);
            string image_path = AppPath + $"\\Setting\\Package\\{cur_recipe_name}\\TeachTemplate.bmp";
            ShowImage(Pnl_StandardImage, image_path);
        }
        #endregion

        private void Btn_Teach_Click(object sender, EventArgs e)
        {
            var main_task = ServiceProvider.GetRequiredService<IBaseMainTask>();   // 主流程
            main_task.SetTask<Task_Teach>();
            main_task.Run();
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
