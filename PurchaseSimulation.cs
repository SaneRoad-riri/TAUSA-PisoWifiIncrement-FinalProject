using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using QRCoder;

namespace PisoWifiIncrement
{
    public partial class PurchaseSimulation : Form
    {

        private readonly string _packageName;
        private readonly string _duration;
        private readonly decimal _amount;
        private bool _paymentCompleted = false;

   
        public PurchaseSimulation(string packageName, string duration, decimal amount)
        {
            InitializeComponent();
            _packageName = packageName;
            _duration = duration;
            _amount = amount;

            this.BackColor = Color.FromArgb(13, 27, 75);
            this.Padding = new Padding(2);
            this.Opacity = 0.0;
            this.StartPosition = FormStartPosition.CenterParent;
        }


        public PurchaseSimulation() : this("Standard", "1 hour", 5.00m) { }

     
        protected override CreateParams CreateParams
        {
            get
            {
                const int CS_DROPSHADOW = 0x20000;
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        private async void PurchaseSimulation_Load(object sender, EventArgs e)
        {
    
            lblPackage.Text = $"Package: {_packageName}";
            lblDuration.Text = $"Time: {_duration}";
            lblAmount.Text = $"Amount: ₱{_amount:F2}";

          
            GenerateQRCode();

            
            for (double i = 0.0; i <= 1.0; i += 0.08)
            {
                this.Opacity = i;
                await Task.Delay(10); 
            }
            this.Opacity = 1.0;

     
            _ = StartPaymentSimulationAsync();
        }

        private void GenerateQRCode()
        {
            try
            {
       
                string refId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
                string timestamp = DateTime.Now.ToString("MMM dd, yyyy hh:mm tt");

               
                string qrData = $"📶 QwikWifi E-Receipt\n" +
                                $"━━━━━━━━━━━━━━━━━━\n" +
                                $"📦 Package: {_packageName}\n" +
                                $"⏱️ Time: {_duration}\n" +
                                $"💰 Amount: ₱{_amount:F2}\n" +
                                $"━━━━━━━━━━━━━━━━━━\n" +
                                $"🔢 Ref ID: {refId}\n" +
                                $"📅 Date: {timestamp}\n" +
                                $"⌛ Status: Waiting for Payment";

            
                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                using (QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrData, QRCodeGenerator.ECCLevel.Q))
                using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
                {
                    byte[] qrImageBytes = qrCode.GetGraphic(20);

         
                    if (pbQRCode.Image != null)
                        pbQRCode.Image.Dispose();

                    using (MemoryStream ms = new MemoryStream(qrImageBytes))
                    {
                        pbQRCode.Image = Image.FromStream(ms);
                    }
                }

    
                this.Text = $"Payment - Ref: {refId}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"QR Generation Error: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task StartPaymentSimulationAsync()
        {
         
            lblWaiting.Text = "Waiting for payment...";
            lblWaiting.ForeColor = Color.FromArgb(253, 126, 20);
            btnCancelPayment.Enabled = true;

   
            await Task.Delay(5000);

  
            await ShowSuccessStateAsync();
        }

        private async Task ShowSuccessStateAsync()
        {
            if (_paymentCompleted) return;
            _paymentCompleted = true;

  
            pnlPayment.Visible = false;
            pnlSuccessPayment.Visible = true;
            pnlSuccessPayment.BringToFront();

        
            await Task.Delay(2000);
            await CloseWithFadeAsync(DialogResult.OK);
        }

        private async Task CloseWithFadeAsync(DialogResult result)
        {
            this.Enabled = false; 
            for (double i = 1.0; i >= 0.0; i -= 0.1)
            {
                this.Opacity = i;
                await Task.Delay(10);
            }

            this.DialogResult = result;
            this.Close();
        }

        private async void btnCancelPayment_Click(object sender, EventArgs e)
        {
            if (!_paymentCompleted)
            {
                DialogResult confirm = MessageBox.Show(
                    "Cancel this payment?",
                    "Confirm Cancel",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirm == DialogResult.Yes)
                {
                    _paymentCompleted = true; 
                    await CloseWithFadeAsync(DialogResult.Cancel);
                }
            }
            else
            {
                await CloseWithFadeAsync(DialogResult.OK);
            }
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Escape && this.Enabled)
            {
                if (!_paymentCompleted)
                {
                    _paymentCompleted = true;
                    _ = CloseWithFadeAsync(DialogResult.Cancel);
                }
                return true;
            }
            return base.ProcessDialogKey(keyData);
        }
    }
}
