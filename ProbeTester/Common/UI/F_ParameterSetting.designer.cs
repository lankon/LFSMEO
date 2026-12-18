
namespace ProbeTester.UI
{
    partial class F_ParameterSetting
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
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
            this.Btn_ScanParameter = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // Btn_ScanParameter
            // 
            this.Btn_ScanParameter.Font = new System.Drawing.Font("微軟正黑體", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.Btn_ScanParameter.Location = new System.Drawing.Point(12, 12);
            this.Btn_ScanParameter.Name = "Btn_ScanParameter";
            this.Btn_ScanParameter.Size = new System.Drawing.Size(188, 34);
            this.Btn_ScanParameter.TabIndex = 0;
            this.Btn_ScanParameter.Text = "Scan Parameter";
            this.Btn_ScanParameter.UseVisualStyleBackColor = true;
            this.Btn_ScanParameter.Click += new System.EventHandler(this.Btn_ScanParameter_Click);
            // 
            // F_ParameterSetting
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(217)))), ((int)(((byte)(217)))), ((int)(((byte)(217)))));
            this.ClientSize = new System.Drawing.Size(1896, 967);
            this.Controls.Add(this.Btn_ScanParameter);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "F_ParameterSetting";
            this.Text = "F_Equipment_Setting";
            this.VisibleChanged += new System.EventHandler(this.F_Equipment_Setting_VisibleChanged);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Button Btn_ScanParameter;
    }
}