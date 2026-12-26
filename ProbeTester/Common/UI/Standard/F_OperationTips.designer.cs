namespace ProbeTester.UI
{
    partial class F_OperationTips
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.Panel_Header = new System.Windows.Forms.Panel();
            this.Labl_Title = new System.Windows.Forms.Label();
            this.Panel_Content = new System.Windows.Forms.Panel();
            this.Panel_Actions = new System.Windows.Forms.Panel();
            this.Btn_Cancel = new System.Windows.Forms.Button();
            this.Btn_Confirm = new System.Windows.Forms.Button();
            this.Panel_Header.SuspendLayout();
            this.Panel_Actions.SuspendLayout();
            this.SuspendLayout();
            // 
            // Panel_Header
            // 
            this.Panel_Header.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(25)))), ((int)(((byte)(54)))), ((int)(((byte)(85)))));
            this.Panel_Header.Controls.Add(this.Labl_Title);
            this.Panel_Header.Location = new System.Drawing.Point(1, 1);
            this.Panel_Header.Name = "Panel_Header";
            this.Panel_Header.Size = new System.Drawing.Size(630, 40);
            this.Panel_Header.TabIndex = 1;
            // 
            // Labl_Title
            // 
            this.Labl_Title.Dock = System.Windows.Forms.DockStyle.Fill;
            this.Labl_Title.Font = new System.Drawing.Font("Microsoft JhengHei UI", 15.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.Labl_Title.ForeColor = System.Drawing.Color.White;
            this.Labl_Title.Location = new System.Drawing.Point(0, 0);
            this.Labl_Title.Name = "Labl_Title";
            this.Labl_Title.Size = new System.Drawing.Size(630, 40);
            this.Labl_Title.TabIndex = 1;
            this.Labl_Title.Text = "Tips";
            this.Labl_Title.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // Panel_Content
            // 
            this.Panel_Content.AutoScroll = true;
            this.Panel_Content.BackColor = System.Drawing.Color.White;
            this.Panel_Content.Location = new System.Drawing.Point(1, 47);
            this.Panel_Content.Name = "Panel_Content";
            this.Panel_Content.Padding = new System.Windows.Forms.Padding(30, 18, 30, 18);
            this.Panel_Content.Size = new System.Drawing.Size(630, 186);
            this.Panel_Content.TabIndex = 2;
            // 
            // Panel_Actions
            // 
            this.Panel_Actions.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(250)))));
            this.Panel_Actions.Controls.Add(this.Btn_Cancel);
            this.Panel_Actions.Controls.Add(this.Btn_Confirm);
            this.Panel_Actions.Location = new System.Drawing.Point(1, 239);
            this.Panel_Actions.Name = "Panel_Actions";
            this.Panel_Actions.Size = new System.Drawing.Size(630, 43);
            this.Panel_Actions.TabIndex = 0;
            // 
            // Btn_Cancel
            // 
            this.Btn_Cancel.BackColor = System.Drawing.Color.White;
            this.Btn_Cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.Btn_Cancel.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(156)))), ((int)(((byte)(174)))), ((int)(((byte)(194)))));
            this.Btn_Cancel.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(228)))), ((int)(((byte)(237)))), ((int)(((byte)(247)))));
            this.Btn_Cancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.Btn_Cancel.Font = new System.Drawing.Font("Microsoft JhengHei UI", 13F, System.Drawing.FontStyle.Bold);
            this.Btn_Cancel.Location = new System.Drawing.Point(501, 3);
            this.Btn_Cancel.Name = "Btn_Cancel";
            this.Btn_Cancel.Size = new System.Drawing.Size(126, 35);
            this.Btn_Cancel.TabIndex = 1;
            this.Btn_Cancel.Text = "Cancel";
            this.Btn_Cancel.UseVisualStyleBackColor = false;
            // 
            // Btn_Confirm
            // 
            this.Btn_Confirm.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(99)))), ((int)(((byte)(193)))));
            this.Btn_Confirm.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.Btn_Confirm.FlatAppearance.BorderSize = 0;
            this.Btn_Confirm.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(11)))), ((int)(((byte)(69)))), ((int)(((byte)(142)))));
            this.Btn_Confirm.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(13)))), ((int)(((byte)(84)))), ((int)(((byte)(166)))));
            this.Btn_Confirm.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.Btn_Confirm.Font = new System.Drawing.Font("Microsoft JhengHei UI", 13F, System.Drawing.FontStyle.Bold);
            this.Btn_Confirm.ForeColor = System.Drawing.Color.White;
            this.Btn_Confirm.Location = new System.Drawing.Point(369, 3);
            this.Btn_Confirm.Name = "Btn_Confirm";
            this.Btn_Confirm.Size = new System.Drawing.Size(126, 35);
            this.Btn_Confirm.TabIndex = 0;
            this.Btn_Confirm.Text = "Confirm";
            this.Btn_Confirm.UseVisualStyleBackColor = false;
            // 
            // F_OperationTips
            // 
            this.AcceptButton = this.Btn_Confirm;
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(25)))), ((int)(((byte)(54)))), ((int)(((byte)(85)))));
            this.CancelButton = this.Btn_Cancel;
            this.ClientSize = new System.Drawing.Size(632, 291);
            this.Controls.Add(this.Panel_Content);
            this.Controls.Add(this.Panel_Actions);
            this.Controls.Add(this.Panel_Header);
            this.Font = new System.Drawing.Font("Microsoft JhengHei UI", 13F);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(49)))), ((int)(((byte)(70)))));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "F_OperationTips";
            this.Padding = new System.Windows.Forms.Padding(1);
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "操作引導";
            this.Panel_Header.ResumeLayout(false);
            this.Panel_Actions.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel Panel_Header;
        private System.Windows.Forms.Label Labl_Title;
        private System.Windows.Forms.Panel Panel_Content;
        private System.Windows.Forms.Panel Panel_Actions;
        private System.Windows.Forms.Button Btn_Cancel;
        private System.Windows.Forms.Button Btn_Confirm;
    }
}
