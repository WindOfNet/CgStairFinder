namespace CgStairFinder
{
    partial class Main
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
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Main));
            this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
            this.timer1 = new System.Windows.Forms.Timer(this.components);
            this.tableLayoutPanel2 = new System.Windows.Forms.TableLayoutPanel();
            this.dirButton = new CgStairFinder.ModernButton();
            this.topButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.pinButton = new CgStairFinder.ModernButton();
            this.themeButton = new CgStairFinder.ModernButton();
            this.comboBox1 = new CgStairFinder.FlatComboBox();
            this.flowLayoutPanel1 = new System.Windows.Forms.FlowLayoutPanel();
            this.button3 = new CgStairFinder.ModernButton();
            this.button4 = new CgStairFinder.ModernButton();
            this.statusCard = new CgStairFinder.StatusCard();
            this.listPanel = new System.Windows.Forms.Panel();
            this.listBox1 = new System.Windows.Forms.ListBox();
            this.flowLayoutPanel2 = new System.Windows.Forms.FlowLayoutPanel();
            this.button1 = new CgStairFinder.ModernButton();
            this.checkBox1 = new System.Windows.Forms.CheckBox();
            this.linkLabel1 = new System.Windows.Forms.LinkLabel();
            this.tableLayoutPanel2.SuspendLayout();
            this.topButtons.SuspendLayout();
            this.flowLayoutPanel1.SuspendLayout();
            this.listPanel.SuspendLayout();
            this.flowLayoutPanel2.SuspendLayout();
            this.SuspendLayout();
            //
            // timer1
            //
            this.timer1.Interval = 1000;
            this.timer1.Tick += new System.EventHandler(this.Timer1_Tick);
            //
            // tableLayoutPanel2
            //
            this.tableLayoutPanel2.ColumnCount = 2;
            this.tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tableLayoutPanel2.Controls.Add(this.dirButton, 0, 0);
            this.tableLayoutPanel2.Controls.Add(this.topButtons, 1, 0);
            this.tableLayoutPanel2.Controls.Add(this.comboBox1, 0, 1);
            this.tableLayoutPanel2.Controls.Add(this.flowLayoutPanel1, 0, 2);
            this.tableLayoutPanel2.Controls.Add(this.statusCard, 0, 3);
            this.tableLayoutPanel2.Controls.Add(this.listPanel, 0, 4);
            this.tableLayoutPanel2.Controls.Add(this.flowLayoutPanel2, 0, 5);
            this.tableLayoutPanel2.Controls.Add(this.linkLabel1, 0, 6);
            this.tableLayoutPanel2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel2.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel2.Name = "tableLayoutPanel2";
            this.tableLayoutPanel2.Padding = new System.Windows.Forms.Padding(8);
            this.tableLayoutPanel2.RowCount = 7;
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel2.Size = new System.Drawing.Size(264, 430);
            this.tableLayoutPanel2.TabIndex = 14;
            //
            // dirButton
            //
            this.dirButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dirButton.Kind = CgStairFinder.ButtonKind.Subtle;
            this.dirButton.Location = new System.Drawing.Point(11, 11);
            this.dirButton.Name = "dirButton";
            this.dirButton.Size = new System.Drawing.Size(170, 30);
            this.dirButton.TabIndex = 5;
            this.dirButton.Text = "未設定魔力寶貝目錄";
            this.dirButton.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.dirButton.Click += new System.EventHandler(this.DirButton_Click);
            //
            // topButtons
            //
            this.topButtons.AutoSize = true;
            this.topButtons.Controls.Add(this.pinButton);
            this.topButtons.Controls.Add(this.themeButton);
            this.topButtons.Location = new System.Drawing.Point(184, 8);
            this.topButtons.Margin = new System.Windows.Forms.Padding(0);
            this.topButtons.Name = "topButtons";
            this.topButtons.Size = new System.Drawing.Size(72, 36);
            this.topButtons.TabIndex = 19;
            this.topButtons.WrapContents = false;
            //
            // pinButton
            //
            this.pinButton.Kind = CgStairFinder.ButtonKind.Subtle;
            this.pinButton.Location = new System.Drawing.Point(3, 3);
            this.pinButton.Name = "pinButton";
            this.pinButton.Size = new System.Drawing.Size(30, 30);
            this.pinButton.TabIndex = 6;
            this.pinButton.Click += new System.EventHandler(this.PinButton_Click);
            //
            // themeButton
            //
            this.themeButton.Kind = CgStairFinder.ButtonKind.Subtle;
            this.themeButton.Location = new System.Drawing.Point(39, 3);
            this.themeButton.Name = "themeButton";
            this.themeButton.Size = new System.Drawing.Size(30, 30);
            this.themeButton.TabIndex = 7;
            this.themeButton.Click += new System.EventHandler(this.ThemeButton_Click);
            //
            // comboBox1
            //
            this.tableLayoutPanel2.SetColumnSpan(this.comboBox1, 2);
            this.comboBox1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.comboBox1.Location = new System.Drawing.Point(11, 47);
            this.comboBox1.Name = "comboBox1";
            this.comboBox1.Size = new System.Drawing.Size(242, 28);
            this.comboBox1.TabIndex = 11;
            //
            // flowLayoutPanel1
            //
            this.flowLayoutPanel1.AutoSize = true;
            this.tableLayoutPanel2.SetColumnSpan(this.flowLayoutPanel1, 2);
            this.flowLayoutPanel1.Controls.Add(this.button3);
            this.flowLayoutPanel1.Controls.Add(this.button4);
            this.flowLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flowLayoutPanel1.Location = new System.Drawing.Point(8, 81);
            this.flowLayoutPanel1.Margin = new System.Windows.Forms.Padding(0, 3, 0, 0);
            this.flowLayoutPanel1.Name = "flowLayoutPanel1";
            this.flowLayoutPanel1.Size = new System.Drawing.Size(248, 34);
            this.flowLayoutPanel1.TabIndex = 14;
            //
            // button3
            //
            this.button3.Location = new System.Drawing.Point(3, 3);
            this.button3.Name = "button3";
            this.button3.Size = new System.Drawing.Size(118, 30);
            this.button3.TabIndex = 12;
            this.button3.Text = "切換視窗";
            this.button3.Click += new System.EventHandler(this.Button3_Click);
            //
            // button4
            //
            this.button4.Location = new System.Drawing.Point(127, 3);
            this.button4.Name = "button4";
            this.button4.Size = new System.Drawing.Size(118, 30);
            this.button4.TabIndex = 13;
            this.button4.Text = "紀錄";
            this.button4.Click += new System.EventHandler(this.Button4_Click);
            //
            // statusCard
            //
            this.tableLayoutPanel2.SetColumnSpan(this.statusCard, 2);
            this.statusCard.Dock = System.Windows.Forms.DockStyle.Fill;
            this.statusCard.Location = new System.Drawing.Point(11, 121);
            this.statusCard.Margin = new System.Windows.Forms.Padding(3, 6, 3, 3);
            this.statusCard.Name = "statusCard";
            this.statusCard.Size = new System.Drawing.Size(242, 84);
            this.statusCard.TabIndex = 16;
            //
            // listPanel
            //
            this.tableLayoutPanel2.SetColumnSpan(this.listPanel, 2);
            this.listPanel.Controls.Add(this.listBox1);
            this.listPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listPanel.Location = new System.Drawing.Point(11, 214);
            this.listPanel.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.listPanel.Name = "listPanel";
            this.listPanel.Padding = new System.Windows.Forms.Padding(1);
            this.listPanel.Size = new System.Drawing.Size(242, 140);
            this.listPanel.TabIndex = 17;
            //
            // listBox1
            //
            this.listBox1.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.listBox1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listBox1.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.listBox1.FormattingEnabled = true;
            this.listBox1.IntegralHeight = false;
            this.listBox1.ItemHeight = 30;
            this.listBox1.Location = new System.Drawing.Point(1, 1);
            this.listBox1.Name = "listBox1";
            this.listBox1.SelectionMode = System.Windows.Forms.SelectionMode.None;
            this.listBox1.Size = new System.Drawing.Size(240, 138);
            this.listBox1.TabIndex = 15;
            this.listBox1.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.ListBox_DrawItem);
            //
            // flowLayoutPanel2
            //
            this.flowLayoutPanel2.AutoSize = true;
            this.tableLayoutPanel2.SetColumnSpan(this.flowLayoutPanel2, 2);
            this.flowLayoutPanel2.Controls.Add(this.button1);
            this.flowLayoutPanel2.Controls.Add(this.checkBox1);
            this.flowLayoutPanel2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flowLayoutPanel2.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flowLayoutPanel2.Location = new System.Drawing.Point(11, 363);
            this.flowLayoutPanel2.Name = "flowLayoutPanel2";
            this.flowLayoutPanel2.Size = new System.Drawing.Size(242, 38);
            this.flowLayoutPanel2.TabIndex = 14;
            //
            // button1
            //
            this.button1.Kind = CgStairFinder.ButtonKind.Primary;
            this.button1.Location = new System.Drawing.Point(129, 3);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(110, 32);
            this.button1.TabIndex = 7;
            this.button1.Text = "開始偵測";
            this.button1.Click += new System.EventHandler(this.Button1_Click);
            //
            // checkBox1
            //
            this.checkBox1.AutoSize = true;
            this.checkBox1.Location = new System.Drawing.Point(51, 9);
            this.checkBox1.Margin = new System.Windows.Forms.Padding(3, 9, 12, 3);
            this.checkBox1.Name = "checkBox1";
            this.checkBox1.Size = new System.Drawing.Size(63, 20);
            this.checkBox1.TabIndex = 8;
            this.checkBox1.Text = "小地圖";
            this.checkBox1.UseVisualStyleBackColor = true;
            this.checkBox1.CheckedChanged += new System.EventHandler(this.CheckBox1_CheckedChanged);
            //
            // linkLabel1
            //
            this.linkLabel1.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.linkLabel1.AutoSize = true;
            this.tableLayoutPanel2.SetColumnSpan(this.linkLabel1, 2);
            this.linkLabel1.Location = new System.Drawing.Point(185, 407);
            this.linkLabel1.Name = "linkLabel1";
            this.linkLabel1.Size = new System.Drawing.Size(68, 16);
            this.linkLabel1.TabIndex = 18;
            this.linkLabel1.TabStop = true;
            this.linkLabel1.Text = "關於本程式";
            this.linkLabel1.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.LinkLabel1_LinkClicked);
            //
            // Main
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(264, 430);
            this.Controls.Add(this.tableLayoutPanel2);
            this.Font = new System.Drawing.Font("微軟正黑體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(280, 440);
            this.Name = "Main";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Main_FormClosing);
            this.Load += new System.EventHandler(this.Main_Load);
            this.tableLayoutPanel2.ResumeLayout(false);
            this.tableLayoutPanel2.PerformLayout();
            this.topButtons.ResumeLayout(false);
            this.flowLayoutPanel1.ResumeLayout(false);
            this.listPanel.ResumeLayout(false);
            this.flowLayoutPanel2.ResumeLayout(false);
            this.flowLayoutPanel2.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.ToolTip toolTip1;
        private System.Windows.Forms.Timer timer1;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel2;
        private CgStairFinder.ModernButton dirButton;
        private System.Windows.Forms.FlowLayoutPanel topButtons;
        private CgStairFinder.ModernButton pinButton;
        private CgStairFinder.ModernButton themeButton;
        private CgStairFinder.FlatComboBox comboBox1;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanel1;
        private CgStairFinder.ModernButton button3;
        private CgStairFinder.ModernButton button4;
        private CgStairFinder.StatusCard statusCard;
        private System.Windows.Forms.Panel listPanel;
        private System.Windows.Forms.ListBox listBox1;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanel2;
        private CgStairFinder.ModernButton button1;
        private System.Windows.Forms.CheckBox checkBox1;
        private System.Windows.Forms.LinkLabel linkLabel1;
    }
}
