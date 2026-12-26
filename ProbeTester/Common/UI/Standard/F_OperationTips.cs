using System;
using System.Drawing;
using System.Windows.Forms;
using ProbeTester.Base;

namespace ProbeTester.UI
{
    public partial class F_OperationTips : Form, IF_OperationTips
    {
        public F_OperationTips(F_MainForm main_form)
        {
            InitializeComponent();
            MainForm = main_form;

            Panel_Content.Controls.Add(Labl_Message);
            Btn_Confirm.Text = "確認";
            Btn_Cancel.Text = "取消";
            Btn_Confirm.Click += (sender, e) => SetResult(DialogResult.OK);
            Btn_Cancel.Click += (sender, e) => SetResult(DialogResult.Cancel);
        }

        #region parameter define
        private readonly F_MainForm MainForm;           // 主視窗
        private readonly Label Labl_Message = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private volatile DialogResult Result;          // 供 Task 讀取的操作結果
        #endregion

        #region private function
        private void SetResult(DialogResult result)
        {
            HideForm();
            Result = result;
        }
        private void InvokeShowForm(string title, string message)
        {
            Result = DialogResult.None;
            Labl_Title.Text = title;
            Labl_Message.Text = message;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(MainForm.Right - Width - 10, MainForm.Top + 100);
            Show(MainForm);
        }
        #endregion

        #region public function
        public void ShowForm(string title, string message)
        {
            if (MainForm.InvokeRequired)
                MainForm.Invoke(new Action(() => InvokeShowForm(title, message)));
            else
                InvokeShowForm(title, message);
        }
        public void HideForm()
        {
            if (MainForm.InvokeRequired)
                MainForm.Invoke(new Action(Hide));
            else
                Hide();
        }
        public void CloseForm()
        {
            if (MainForm.InvokeRequired)
                MainForm.Invoke(new Action(Close));
            else
                Close();
        }
        public DialogResult GetResult()
        {
            return Result;
        }

        public void ShowFormName(bool show)
        {
            Labl_Title.Text = show ? Name : Text;
        }
        #endregion
    }
}
