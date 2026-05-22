using System;
using System.Drawing;
using System.Windows.Forms;

namespace PisoWifiIncrement
{
    /// <summary>
    /// Simple modal dialog for adding or editing a single Kiosk.
    /// Opens from panelKioskLocations via: new FormKioskManagement(_kioskSvc, kioskToEdit).ShowDialog()
    /// Returns DialogResult.OK if saved, Cancel if aborted.
    /// </summary>
    public class FormKioskManagement : Form
    {

        private TextBox txtName, txtLocation, txtOwner, txtContact, txtEmail, txtNotes;
        private CheckBox chkActive;
        private Button btnSave, btnCancel;
        private Label lblTitle, lblRequired;

        // Constructor: pass null for Add mode, existing Kiosk for Edit mode
        // ✅ Public property: parent reads this after DialogResult.OK
        public Kiosk Kiosk { get; private set; }

        // ✅ Constructor: null = Add mode, existing Kiosk = Edit mode
        public FormKioskManagement(Kiosk existingKiosk = null)
        {
            Kiosk = existingKiosk ?? new Kiosk { CreatedDate = DateTime.Now, IsActive = true };
            SetupForm();
            BuildUI();
            LoadData();
        }


        private void SetupForm()
        {
            this.Text = Kiosk.Id == 0 ? "➕ Add New Kiosk" : "✏️ Edit Kiosk";
            this.Size = new Size(460, 520);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Padding = new Padding(20);
            this.AcceptButton = btnSave;
            this.CancelButton = btnCancel;
        }

        private void BuildUI()
        {
            int y = 10;
            const int LabelW = 95, FieldX = 105, FieldW = 315;

            // Title
            lblTitle = new Label
            {
                Text = Kiosk.Id == 0 ? "Create New Kiosk Location" : "Edit Kiosk Details",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(13, 27, 75),
                AutoSize = true,
                Location = new Point(0, y)
            };
            this.Controls.Add(lblTitle);
            y += 30;

            // Helper to add a labeled text field
            TextBox AddField(string labelText, string defaultValue, ref int yPos, bool required = false, bool multiline = false)
            {
                // Label
                var lbl = new Label
                {
                    Text = labelText + (required ? " *" : ""),
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = Color.FromArgb(74, 85, 104),
                    AutoSize = true,
                    Location = new Point(0, yPos + 4)
                };
                this.Controls.Add(lbl);

                // TextBox
                var txt = new TextBox
                {
                    Text = defaultValue,
                    Font = new Font("Segoe UI", 10f),
                    Location = new Point(FieldX, yPos),
                    Size = new Size(FieldW, multiline ? 60 : 28),
                    Margin = new Padding(0, 0, 0, multiline ? 15 : 12),
                    Multiline = multiline,
                    Tag = required // Store required flag for validation
                };
                this.Controls.Add(txt);
                yPos += multiline ? 75 : 42;
                return txt;
            }

            // Form fields (* = required)
            txtName = AddField("Kiosk Name", Kiosk.KioskName, ref y, required: true);
            txtLocation = AddField("Location", Kiosk.Location, ref y);
            txtOwner = AddField("Owner Name", Kiosk.OwnerName, ref y);
            txtContact = AddField("Contact #", Kiosk.ContactNumber, ref y);
            txtEmail = AddField("Email", Kiosk.Email, ref y);
            txtNotes = AddField("Notes", Kiosk.Notes, ref y, multiline: true);

            // Active checkbox
            chkActive = new CheckBox
            {
                Text = "✅ Active (Visible to Customers)",
                Checked = Kiosk.IsActive,
                Font = new Font("Segoe UI", 10f),
                Location = new Point(FieldX, y),
                AutoSize = true
            };
            this.Controls.Add(chkActive);
            y += 30;

            // Required field note
            lblRequired = new Label
            {
                Text = "* Required field",
                Font = new Font("Segoe UI", 8f),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(FieldX, y)
            };
            this.Controls.Add(lblRequired);
            y += 25;

            // Buttons
            btnSave = new Button
            {
                Text = "💾 Save Changes",
                Location = new Point(FieldX, y),
                Size = new Size(110, 36),
                BackColor = Color.FromArgb(13, 27, 75),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                DialogResult = DialogResult.OK
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;
            this.Controls.Add(btnSave);

            btnCancel = new Button
            {
                Text = "❌ Cancel",
                Location = new Point(FieldX + 120, y),
                Size = new Size(95, 36),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(100, 116, 139),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f),
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderSize = 1;
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
            btnCancel.Click += (s, e) => this.Close();
            this.Controls.Add(btnCancel);
        }

        private void LoadData()
        {
            // Add mode: fields already set via constructor defaults
            if (Kiosk.Id == 0) return;

            // Edit mode: populate fields from existing kiosk
            txtName.Text = Kiosk.KioskName;
            txtLocation.Text = Kiosk.Location;
            txtOwner.Text = Kiosk.OwnerName;
            txtContact.Text = Kiosk.ContactNumber;
            txtEmail.Text = Kiosk.Email;
            txtNotes.Text = Kiosk.Notes;
            chkActive.Checked = Kiosk.IsActive;
        }


        private void BtnSave_Click(object sender, EventArgs e)
        {
            // 1. Validate
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("⚠️ Kiosk Name is required.", "Validation",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtName.Focus();
                return; // ⬅️ CRITICAL: stops execution, does NOT close
            }

            try
            {
                // 2. Update the public Kiosk object
                Kiosk.KioskName = txtName.Text.Trim();
                Kiosk.Location = txtLocation.Text.Trim();
                Kiosk.OwnerName = txtOwner.Text.Trim();
                Kiosk.ContactNumber = txtContact.Text.Trim();
                Kiosk.Email = txtEmail.Text.Trim();
                Kiosk.Notes = txtNotes.Text.Trim();
                Kiosk.IsActive = chkActive.Checked;

                // 3. Set DialogResult & Close (DO BOTH EXPLICITLY)
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Save Failed",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            // Simply close without saving
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void ShowSummaryMessageBox(Kiosk kiosk, bool isNew)
        {
            string action = isNew ? "✅ Kiosk Added" : "✅ Kiosk Updated";
            string message =
                $"🏢 {kiosk.KioskName}\n\n" +
                $"📍 Location: {kiosk.Location}\n" +
                $"👤 Owner: {kiosk.OwnerName}\n" +
                $"📞 Contact: {kiosk.ContactNumber}\n" +
                $"✉️ Email: {kiosk.Email}\n" +
                $"📊 Status: {(kiosk.IsActive ? "✅ Active" : "⛔ Inactive")}\n" +
                $"\n💾 Saved at: {DateTime.Now:MMM d, yyyy h:mm tt}";

            MessageBox.Show(message, action,
                           MessageBoxButtons.OK,
                           isNew ? MessageBoxIcon.Information : MessageBoxIcon.Information);
        }
    }
}