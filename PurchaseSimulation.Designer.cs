namespace PisoWifiIncrement
{
    partial class PurchaseSimulation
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
            panel1 = new Panel();
            lblTitle = new Label();
            pnlSuccessPayment = new Panel();
            pnlPayment = new Panel();
            lblDuration = new Label();
            btnCancelPayment = new FontAwesome.Sharp.IconButton();
            lblWaiting = new Label();
            lblAmount = new Label();
            lblPackage = new Label();
            pbQRCode = new PictureBox();
            label4 = new Label();
            label3 = new Label();
            iconPictureBox1 = new FontAwesome.Sharp.IconPictureBox();
            panel1.SuspendLayout();
            pnlSuccessPayment.SuspendLayout();
            pnlPayment.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pbQRCode).BeginInit();
            ((System.ComponentModel.ISupportInitialize)iconPictureBox1).BeginInit();
            SuspendLayout();
            // 
            // panel1
            // 
            panel1.BackColor = Color.FromArgb(0, 125, 254);
            panel1.Controls.Add(lblTitle);
            panel1.Dock = DockStyle.Top;
            panel1.Location = new Point(0, 0);
            panel1.Name = "panel1";
            panel1.Size = new Size(374, 55);
            panel1.TabIndex = 5;
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Work Sans SemiBold", 16.2F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(69, 9);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(230, 41);
            lblTitle.TabIndex = 1;
            lblTitle.Text = "Gcash Payment";
            // 
            // pnlSuccessPayment
            // 
            pnlSuccessPayment.BackColor = Color.FromArgb(212, 237, 218);
            pnlSuccessPayment.Controls.Add(pnlPayment);
            pnlSuccessPayment.Controls.Add(label4);
            pnlSuccessPayment.Controls.Add(label3);
            pnlSuccessPayment.Controls.Add(iconPictureBox1);
            pnlSuccessPayment.Dock = DockStyle.Fill;
            pnlSuccessPayment.Location = new Point(0, 0);
            pnlSuccessPayment.Name = "pnlSuccessPayment";
            pnlSuccessPayment.Size = new Size(374, 474);
            pnlSuccessPayment.TabIndex = 8;
            // 
            // pnlPayment
            // 
            pnlPayment.BackColor = Color.FromArgb(214, 228, 247);
            pnlPayment.Controls.Add(lblDuration);
            pnlPayment.Controls.Add(btnCancelPayment);
            pnlPayment.Controls.Add(lblWaiting);
            pnlPayment.Controls.Add(lblAmount);
            pnlPayment.Controls.Add(lblPackage);
            pnlPayment.Controls.Add(pbQRCode);
            pnlPayment.Dock = DockStyle.Fill;
            pnlPayment.Location = new Point(0, 0);
            pnlPayment.Name = "pnlPayment";
            pnlPayment.Size = new Size(374, 474);
            pnlPayment.TabIndex = 4;
            // 
            // lblDuration
            // 
            lblDuration.AutoSize = true;
            lblDuration.Font = new Font("Segoe UI", 12F);
            lblDuration.ForeColor = Color.Black;
            lblDuration.Location = new Point(59, 333);
            lblDuration.Name = "lblDuration";
            lblDuration.Size = new Size(111, 28);
            lblDuration.TabIndex = 13;
            lblDuration.Text = "Time: 00:00";
            // 
            // btnCancelPayment
            // 
            btnCancelPayment.BackColor = Color.IndianRed;
            btnCancelPayment.ForeColor = Color.White;
            btnCancelPayment.IconChar = FontAwesome.Sharp.IconChar.Cancel;
            btnCancelPayment.IconColor = Color.White;
            btnCancelPayment.IconFont = FontAwesome.Sharp.IconFont.Auto;
            btnCancelPayment.IconSize = 35;
            btnCancelPayment.ImageAlign = ContentAlignment.MiddleLeft;
            btnCancelPayment.Location = new Point(132, 401);
            btnCancelPayment.Name = "btnCancelPayment";
            btnCancelPayment.Size = new Size(107, 61);
            btnCancelPayment.TabIndex = 12;
            btnCancelPayment.Text = "Cancel";
            btnCancelPayment.TextAlign = ContentAlignment.MiddleRight;
            btnCancelPayment.UseVisualStyleBackColor = false;
            btnCancelPayment.Click += btnCancelPayment_Click;
            // 
            // lblWaiting
            // 
            lblWaiting.AutoSize = true;
            lblWaiting.Font = new Font("Work Sans", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblWaiting.ForeColor = Color.FromArgb(253, 126, 20);
            lblWaiting.Location = new Point(95, 382);
            lblWaiting.Name = "lblWaiting";
            lblWaiting.Size = new Size(0, 22);
            lblWaiting.TabIndex = 11;
            // 
            // lblAmount
            // 
            lblAmount.AutoSize = true;
            lblAmount.Font = new Font("Segoe UI", 12F);
            lblAmount.ForeColor = Color.Black;
            lblAmount.Location = new Point(59, 354);
            lblAmount.Name = "lblAmount";
            lblAmount.Size = new Size(141, 28);
            lblAmount.TabIndex = 10;
            lblAmount.Text = "Amount: ?0.00";
            // 
            // lblPackage
            // 
            lblPackage.AutoSize = true;
            lblPackage.Font = new Font("Segoe UI", 12F);
            lblPackage.ForeColor = Color.Black;
            lblPackage.Location = new Point(59, 305);
            lblPackage.Name = "lblPackage";
            lblPackage.Size = new Size(171, 28);
            lblPackage.TabIndex = 9;
            lblPackage.Text = "Package: Standard";
            // 
            // pbQRCode
            // 
            pbQRCode.BackColor = Color.White;
            pbQRCode.Location = new Point(59, 61);
            pbQRCode.Name = "pbQRCode";
            pbQRCode.Size = new Size(250, 241);
            pbQRCode.SizeMode = PictureBoxSizeMode.Zoom;
            pbQRCode.TabIndex = 8;
            pbQRCode.TabStop = false;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Font = new Font("Work Sans", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            label4.ForeColor = Color.FromArgb(0, 64, 0);
            label4.Location = new Point(110, 273);
            label4.Name = "label4";
            label4.Size = new Size(156, 29);
            label4.TabIndex = 3;
            label4.Text = "WiFi Activated!";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Font = new Font("Work Sans SemiBold", 16.2F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label3.ForeColor = Color.FromArgb(0, 64, 0);
            label3.Location = new Point(39, 232);
            label3.Name = "label3";
            label3.Size = new Size(304, 41);
            label3.TabIndex = 2;
            label3.Text = "Payment Successful!";
            // 
            // iconPictureBox1
            // 
            iconPictureBox1.BackColor = Color.FromArgb(212, 237, 218);
            iconPictureBox1.ForeColor = Color.Green;
            iconPictureBox1.IconChar = FontAwesome.Sharp.IconChar.Check;
            iconPictureBox1.IconColor = Color.Green;
            iconPictureBox1.IconFont = FontAwesome.Sharp.IconFont.Auto;
            iconPictureBox1.IconSize = 127;
            iconPictureBox1.Location = new Point(120, 76);
            iconPictureBox1.Name = "iconPictureBox1";
            iconPictureBox1.Size = new Size(131, 127);
            iconPictureBox1.TabIndex = 0;
            iconPictureBox1.TabStop = false;
            // 
            // PurchaseSimulation
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            AutoSize = true;
            ClientSize = new Size(374, 474);
            Controls.Add(panel1);
            Controls.Add(pnlSuccessPayment);
            FormBorderStyle = FormBorderStyle.None;
            Name = "PurchaseSimulation";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "PurchaseSimulation";
            Load += PurchaseSimulation_Load;
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            pnlSuccessPayment.ResumeLayout(false);
            pnlSuccessPayment.PerformLayout();
            pnlPayment.ResumeLayout(false);
            pnlPayment.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pbQRCode).EndInit();
            ((System.ComponentModel.ISupportInitialize)iconPictureBox1).EndInit();
            ResumeLayout(false);
        }

        #endregion
        private Panel panel1;
        private Label lblTitle;
        private Panel pnlSuccessPayment;
        private Label label4;
        private Label label3;
        private FontAwesome.Sharp.IconPictureBox iconPictureBox1;
        private Panel pnlPayment;
        private FontAwesome.Sharp.IconButton btnCancelPayment;
        private Label lblWaiting;
        private Label lblAmount;
        private Label lblPackage;
        private PictureBox pbQRCode;
        private Label lblDuration;
    }
}
