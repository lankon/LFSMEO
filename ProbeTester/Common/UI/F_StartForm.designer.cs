
namespace ProbeTester.UI
{
    partial class F_StartForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(F_StartForm));
            this.Pnl_CCD = new System.Windows.Forms.Panel();
            this.Pnl_MainButton = new System.Windows.Forms.Panel();
            this.tableLayoutPanel4 = new System.Windows.Forms.TableLayoutPanel();
            this.Btn_Start = new System.Windows.Forms.Button();
            this.label6 = new System.Windows.Forms.Label();
            this.Btn_Scan = new System.Windows.Forms.Button();
            this.label5 = new System.Windows.Forms.Label();
            this.Pnl_CurAxisPosDock = new System.Windows.Forms.Panel();
            this.Pnl_MappingDock = new System.Windows.Forms.Panel();
            this.Pnl_OperateDock = new System.Windows.Forms.Panel();
            this.panel4 = new System.Windows.Forms.Panel();
            this.Btn_ResetMappingZoom = new System.Windows.Forms.Button();
            this.Pnl_DockAxisMove = new System.Windows.Forms.Panel();
            this.Pnl_MainButton.SuspendLayout();
            this.tableLayoutPanel4.SuspendLayout();
            this.panel4.SuspendLayout();
            this.SuspendLayout();
            // 
            // Pnl_CCD
            // 
            this.Pnl_CCD.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.Pnl_CCD.BackColor = System.Drawing.Color.Black;
            this.Pnl_CCD.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.Pnl_CCD.Location = new System.Drawing.Point(7, 41);
            this.Pnl_CCD.Name = "Pnl_CCD";
            this.Pnl_CCD.Size = new System.Drawing.Size(920, 690);
            this.Pnl_CCD.TabIndex = 0;
            // 
            // Pnl_MainButton
            // 
            this.Pnl_MainButton.AutoScroll = true;
            this.Pnl_MainButton.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.Pnl_MainButton.Controls.Add(this.tableLayoutPanel4);
            this.Pnl_MainButton.Location = new System.Drawing.Point(7, 792);
            this.Pnl_MainButton.Name = "Pnl_MainButton";
            this.Pnl_MainButton.Size = new System.Drawing.Size(920, 172);
            this.Pnl_MainButton.TabIndex = 1;
            // 
            // tableLayoutPanel4
            // 
            this.tableLayoutPanel4.ColumnCount = 9;
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tableLayoutPanel4.Controls.Add(this.Btn_Start, 0, 0);
            this.tableLayoutPanel4.Controls.Add(this.label6, 0, 1);
            this.tableLayoutPanel4.Controls.Add(this.Btn_Scan, 1, 0);
            this.tableLayoutPanel4.Controls.Add(this.label5, 1, 1);
            this.tableLayoutPanel4.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel4.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel4.Name = "tableLayoutPanel4";
            this.tableLayoutPanel4.RowCount = 2;
            this.tableLayoutPanel4.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            this.tableLayoutPanel4.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel4.Size = new System.Drawing.Size(918, 170);
            this.tableLayoutPanel4.TabIndex = 58;
            // 
            // Btn_Start
            // 
            this.Btn_Start.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("Btn_Start.BackgroundImage")));
            this.Btn_Start.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.Btn_Start.Font = new System.Drawing.Font("微軟正黑體", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.Btn_Start.ForeColor = System.Drawing.SystemColors.ControlText;
            this.Btn_Start.Location = new System.Drawing.Point(3, 3);
            this.Btn_Start.Name = "Btn_Start";
            this.Btn_Start.Size = new System.Drawing.Size(124, 124);
            this.Btn_Start.TabIndex = 5;
            this.Btn_Start.UseVisualStyleBackColor = true;
            this.Btn_Start.Click += new System.EventHandler(this.Btn_Start_Click);
            // 
            // label6
            // 
            this.label6.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.label6.Font = new System.Drawing.Font("微軟正黑體", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label6.Location = new System.Drawing.Point(3, 130);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(124, 40);
            this.label6.TabIndex = 48;
            this.label6.Text = "Initial";
            this.label6.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // Btn_Scan
            // 
            this.Btn_Scan.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(217)))), ((int)(((byte)(217)))), ((int)(((byte)(217)))));
            this.Btn_Scan.BackgroundImage = global::ProbeTester.Properties.Resources.WaferScan;
            this.Btn_Scan.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.Btn_Scan.Font = new System.Drawing.Font("微軟正黑體", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.Btn_Scan.ForeColor = System.Drawing.SystemColors.ControlText;
            this.Btn_Scan.Location = new System.Drawing.Point(133, 3);
            this.Btn_Scan.Name = "Btn_Scan";
            this.Btn_Scan.Size = new System.Drawing.Size(124, 124);
            this.Btn_Scan.TabIndex = 49;
            this.Btn_Scan.UseVisualStyleBackColor = false;
            this.Btn_Scan.Click += new System.EventHandler(this.Btn_Scan_Click);
            // 
            // label5
            // 
            this.label5.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.label5.Font = new System.Drawing.Font("微軟正黑體", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label5.Location = new System.Drawing.Point(133, 130);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(124, 40);
            this.label5.TabIndex = 50;
            this.label5.Text = "Scan";
            this.label5.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // Pnl_CurAxisPosDock
            // 
            this.Pnl_CurAxisPosDock.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.Pnl_CurAxisPosDock.Location = new System.Drawing.Point(6, 737);
            this.Pnl_CurAxisPosDock.Name = "Pnl_CurAxisPosDock";
            this.Pnl_CurAxisPosDock.Size = new System.Drawing.Size(920, 49);
            this.Pnl_CurAxisPosDock.TabIndex = 3;
            // 
            // Pnl_MappingDock
            // 
            this.Pnl_MappingDock.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.Pnl_MappingDock.Location = new System.Drawing.Point(1243, 3);
            this.Pnl_MappingDock.Name = "Pnl_MappingDock";
            this.Pnl_MappingDock.Size = new System.Drawing.Size(650, 650);
            this.Pnl_MappingDock.TabIndex = 4;
            // 
            // Pnl_OperateDock
            // 
            this.Pnl_OperateDock.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.Pnl_OperateDock.Location = new System.Drawing.Point(931, 3);
            this.Pnl_OperateDock.Name = "Pnl_OperateDock";
            this.Pnl_OperateDock.Size = new System.Drawing.Size(306, 728);
            this.Pnl_OperateDock.TabIndex = 5;
            // 
            // panel4
            // 
            this.panel4.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panel4.Controls.Add(this.Btn_ResetMappingZoom);
            this.panel4.Location = new System.Drawing.Point(1245, 659);
            this.panel4.Name = "panel4";
            this.panel4.Size = new System.Drawing.Size(648, 303);
            this.panel4.TabIndex = 6;
            // 
            // Btn_ResetMappingZoom
            // 
            this.Btn_ResetMappingZoom.Font = new System.Drawing.Font("微軟正黑體", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.Btn_ResetMappingZoom.Location = new System.Drawing.Point(8, 8);
            this.Btn_ResetMappingZoom.Name = "Btn_ResetMappingZoom";
            this.Btn_ResetMappingZoom.Size = new System.Drawing.Size(144, 44);
            this.Btn_ResetMappingZoom.TabIndex = 0;
            this.Btn_ResetMappingZoom.Text = "Reset Zoom";
            this.Btn_ResetMappingZoom.UseVisualStyleBackColor = true;
            this.Btn_ResetMappingZoom.Click += new System.EventHandler(this.Btn_ResetMappingZoom_Click);
            // 
            // Pnl_DockAxisMove
            // 
            this.Pnl_DockAxisMove.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.Pnl_DockAxisMove.Location = new System.Drawing.Point(931, 737);
            this.Pnl_DockAxisMove.Name = "Pnl_DockAxisMove";
            this.Pnl_DockAxisMove.Size = new System.Drawing.Size(306, 227);
            this.Pnl_DockAxisMove.TabIndex = 7;
            // 
            // F_StartForm
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(217)))), ((int)(((byte)(217)))), ((int)(((byte)(217)))));
            this.ClientSize = new System.Drawing.Size(1896, 967);
            this.Controls.Add(this.Pnl_DockAxisMove);
            this.Controls.Add(this.panel4);
            this.Controls.Add(this.Pnl_OperateDock);
            this.Controls.Add(this.Pnl_MappingDock);
            this.Controls.Add(this.Pnl_CurAxisPosDock);
            this.Controls.Add(this.Pnl_MainButton);
            this.Controls.Add(this.Pnl_CCD);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "F_StartForm";
            this.Text = "F_StartForm";
            this.VisibleChanged += new System.EventHandler(this.F_StartForm_VisibleChanged);
            this.Pnl_MainButton.ResumeLayout(false);
            this.tableLayoutPanel4.ResumeLayout(false);
            this.panel4.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel Pnl_CCD;
        private System.Windows.Forms.Panel Pnl_MainButton;
        private System.Windows.Forms.Button Btn_Start;
        private System.Windows.Forms.Panel Pnl_CurAxisPosDock;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel4;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Panel Pnl_MappingDock;
        private System.Windows.Forms.Panel Pnl_OperateDock;
        private System.Windows.Forms.Panel panel4;
        private System.Windows.Forms.Button Btn_ResetMappingZoom;
        private System.Windows.Forms.Button Btn_Scan;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Panel Pnl_DockAxisMove;
    }
}
