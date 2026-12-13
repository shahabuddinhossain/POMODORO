using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class CompanyAndMasterPasswordForm : Form
    {
        private TextBox txtCompanyName;
        private TextBox txtAdminName;
        private TextBox txtDesignation;
        private TextBox txtMobile;
        private TextBox txtEmail;
        private Button btnSaveCompany;

        private Label lblMasterStatus;
        private TextBox txtCurrentMaster;
        private TextBox txtNewMaster;
        private TextBox txtConfirmMaster;
        private Button btnSaveMaster;

        private ComboBox cboEmployee;
        private DateTimePicker dtpLogDate;
        private NumericUpDown numWorkHours;
        private NumericUpDown numWastedHours;
        private TextBox txtEditReason;
        private TextBox txtGateMaster;
        private Button btnEditDailyLog;

        private PictureBox picLogo;
        private Label lblLogoEmpty;
        private Button btnUploadLogo;
        private Button btnClearLogo;

        private Label lblStatus;

        public CompanyAndMasterPasswordForm()
        {
            InitializeComponent();
        }

        private AdminService Service
        {
            get { return new AdminService(DatabaseService.ConnectionString); }
        }

        private class ComboItem
        {
            public int Id { get; set; }
            public string Name { get; set; }

            public override string ToString()
            {
                return Name;
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Company Information & Master Password Protection";
            this.Size = new Size(1095, 640);
            this.StartPosition = FormStartPosition.CenterParent;

            GroupBox grpCompany = new GroupBox();
            grpCompany.Text = "Company & Administrator Details";
            grpCompany.Location = new Point(20, 15);
            grpCompany.Size = new Size(705, 195);

            txtCompanyName = AddField(grpCompany, "Company Name *:", 25);
            txtAdminName = AddField(grpCompany, "Admin Name *:", 55);
            txtDesignation = AddField(grpCompany, "Designation:", 85);
            txtMobile = AddField(grpCompany, "Mobile:", 115);
            txtEmail = AddField(grpCompany, "Email:", 145);

            btnSaveCompany = new Button();
            btnSaveCompany.Text = "Save Company Info";
            btnSaveCompany.Location = new Point(525, 140);
            btnSaveCompany.Size = new Size(160, 32);
            btnSaveCompany.BackColor = Color.LightGreen;
            btnSaveCompany.Click += new EventHandler(BtnSaveCompany_Click);
            grpCompany.Controls.Add(btnSaveCompany);

            GroupBox grpMaster = new GroupBox();
            grpMaster.Text = "Master Password Configuration (PBKDF2-SHA256)";
            grpMaster.Location = new Point(20, 220);
            grpMaster.Size = new Size(705, 145);

            lblMasterStatus = new Label();
            lblMasterStatus.Text = "Status: Not Set";
            lblMasterStatus.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblMasterStatus.Location = new Point(15, 22);
            lblMasterStatus.Size = new Size(350, 22);
            grpMaster.Controls.Add(lblMasterStatus);

            txtCurrentMaster = AddPasswordField(grpMaster, "Current Master Password:", 50);
            txtNewMaster = AddPasswordField(grpMaster, "New Master Password *:", 80);
            txtConfirmMaster = AddPasswordField(grpMaster, "Confirm Master Password *:", 110);

            btnSaveMaster = new Button();
            btnSaveMaster.Text = "Set / Update Master";
            btnSaveMaster.Location = new Point(525, 104);
            btnSaveMaster.Size = new Size(160, 32);
            btnSaveMaster.BackColor = Color.LightBlue;
            btnSaveMaster.Click += new EventHandler(BtnSaveMaster_Click);
            grpMaster.Controls.Add(btnSaveMaster);

            GroupBox grpLogEdit = new GroupBox();
            grpLogEdit.Text = "Master-Password-Gated Daily Work & Waste Log Correction";
            grpLogEdit.Location = new Point(20, 375);
            grpLogEdit.Size = new Size(705, 175);

            Label lblEmp = new Label { Text = "Employee:", Location = new Point(15, 28), Size = new Size(100, 22) };
            cboEmployee = new ComboBox { Location = new Point(120, 25), Size = new Size(240, 23), DropDownStyle = ComboBoxStyle.DropDownList };

            Label lblDate = new Label { Text = "Date:", Location = new Point(380, 28), Size = new Size(50, 22) };
            dtpLogDate = new DateTimePicker { Location = new Point(435, 25), Size = new Size(150, 23), Format = DateTimePickerFormat.Short };

            Label lblWork = new Label { Text = "Work Hours:", Location = new Point(15, 62), Size = new Size(100, 22) };
            numWorkHours = new NumericUpDown { Location = new Point(120, 59), Size = new Size(80, 23), DecimalPlaces = 2, Maximum = 24, Increment = 0.5m, Value = 5 };

            Label lblWaste = new Label { Text = "Wasted Hours:", Location = new Point(220, 62), Size = new Size(95, 22) };
            numWastedHours = new NumericUpDown { Location = new Point(320, 59), Size = new Size(80, 23), DecimalPlaces = 2, Maximum = 24, Increment = 0.5m, Value = 0 };

            Label lblReason = new Label { Text = "Reason *:", Location = new Point(15, 96), Size = new Size(100, 22) };
            txtEditReason = new TextBox { Location = new Point(120, 93), Size = new Size(565, 23) };

            Label lblGate = new Label { Text = "Master Password *:", Location = new Point(15, 130), Size = new Size(120, 22) };
            txtGateMaster = new TextBox { Location = new Point(140, 127), Size = new Size(260, 23), UseSystemPasswordChar = true };

            btnEditDailyLog = new Button();
            btnEditDailyLog.Text = "Verify & Save Log Edit";
            btnEditDailyLog.Location = new Point(515, 124);
            btnEditDailyLog.Size = new Size(170, 32);
            btnEditDailyLog.BackColor = Color.Khaki;
            btnEditDailyLog.Click += new EventHandler(BtnEditDailyLog_Click);

            grpLogEdit.Controls.Add(lblEmp);
            grpLogEdit.Controls.Add(cboEmployee);
            grpLogEdit.Controls.Add(lblDate);
            grpLogEdit.Controls.Add(dtpLogDate);
            grpLogEdit.Controls.Add(lblWork);
            grpLogEdit.Controls.Add(numWorkHours);
            grpLogEdit.Controls.Add(lblWaste);
            grpLogEdit.Controls.Add(numWastedHours);
            grpLogEdit.Controls.Add(lblReason);
            grpLogEdit.Controls.Add(txtEditReason);
            grpLogEdit.Controls.Add(lblGate);
            grpLogEdit.Controls.Add(txtGateMaster);
            grpLogEdit.Controls.Add(btnEditDailyLog);

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(20, 563);
            lblStatus.Size = new Size(585, 23);

            GroupBox grpLogo = new GroupBox();
            grpLogo.Text = "Company Logo (300px x 300px)";
            grpLogo.Location = new Point(740, 15);
            grpLogo.Size = new Size(325, 415);

            picLogo = new PictureBox();
            picLogo.Location = new Point(12, 24);
            picLogo.Size = new Size(300, 300);
            picLogo.SizeMode = PictureBoxSizeMode.CenterImage;
            picLogo.BorderStyle = BorderStyle.FixedSingle;
            picLogo.BackColor = Color.White;

            lblLogoEmpty = new Label();
            lblLogoEmpty.Text = "No Company Logo\n(300px x 300px)";
            lblLogoEmpty.Location = new Point(20, 130);
            lblLogoEmpty.Size = new Size(284, 50);
            lblLogoEmpty.TextAlign = ContentAlignment.MiddleCenter;
            lblLogoEmpty.ForeColor = Color.Gray;
            lblLogoEmpty.BackColor = Color.White;

            btnUploadLogo = new Button();
            btnUploadLogo.Text = "Upload / Update Logo...";
            btnUploadLogo.Location = new Point(12, 336);
            btnUploadLogo.Size = new Size(185, 34);
            btnUploadLogo.BackColor = Color.LightBlue;
            btnUploadLogo.Click += new EventHandler(BtnUploadLogo_Click);

            btnClearLogo = new Button();
            btnClearLogo.Text = "Clear Logo";
            btnClearLogo.Location = new Point(207, 336);
            btnClearLogo.Size = new Size(105, 34);
            btnClearLogo.Click += new EventHandler(BtnClearLogo_Click);

            Label lblLogoNote = new Label();
            lblLogoNote.Text = "Images are normalized to 300x300 PNG and stored in the portable database.";
            lblLogoNote.Location = new Point(12, 376);
            lblLogoNote.Size = new Size(300, 32);
            lblLogoNote.ForeColor = Color.DimGray;

            grpLogo.Controls.Add(lblLogoEmpty);
            grpLogo.Controls.Add(picLogo);
            grpLogo.Controls.Add(btnUploadLogo);
            grpLogo.Controls.Add(btnClearLogo);
            grpLogo.Controls.Add(lblLogoNote);
            lblLogoEmpty.BringToFront();

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(965, 558);
            btnClose.Size = new Size(100, 30);
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(grpCompany);
            this.Controls.Add(grpMaster);
            this.Controls.Add(grpLogEdit);
            this.Controls.Add(grpLogo);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnClose);

            LoadData();
        }

        private static TextBox AddField(GroupBox parent, string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(15, y + 3), Size = new Size(140, 22) };
            var txt = new TextBox { Location = new Point(160, y), Size = new Size(340, 23) };
            parent.Controls.Add(lbl);
            parent.Controls.Add(txt);
            return txt;
        }

        private static TextBox AddPasswordField(GroupBox parent, string label, int y)
        {
            var lbl = new Label { Text = label, Location = new Point(15, y + 3), Size = new Size(170, 22) };
            var txt = new TextBox { Location = new Point(190, y), Size = new Size(310, 23), UseSystemPasswordChar = true };
            parent.Controls.Add(lbl);
            parent.Controls.Add(txt);
            return txt;
        }

        private void LoadData()
        {
            dynamic info = Service.GetCompanyInfo();
            txtCompanyName.Text = Convert.ToString(info.CompanyName);
            txtAdminName.Text = Convert.ToString(info.AdminName);
            txtDesignation.Text = Convert.ToString(info.Designation);
            txtMobile.Text = Convert.ToString(info.Mobile);
            txtEmail.Text = Convert.ToString(info.Email);

            bool hasMaster = Service.IsMasterPasswordSet();
            lblMasterStatus.Text = hasMaster ? "Status: Master Password Configured" : "Status: Not Set (Recommended: set now)";
            lblMasterStatus.ForeColor = hasMaster ? Color.DarkGreen : Color.DarkOrange;
            txtCurrentMaster.Enabled = hasMaster;

            cboEmployee.Items.Clear();
            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            foreach (dynamic emp in empSvc.GetAllEmployees())
            {
                cboEmployee.Items.Add(new ComboItem
                {
                    Id = Convert.ToInt32(emp.Id),
                    Name = string.Format("{0} {1} ({2})", emp.FirstName, emp.LastName, emp.EmployeeCode).Trim()
                });
            }
            if (cboEmployee.Items.Count > 0)
                cboEmployee.SelectedIndex = 0;

            CompanyLogoHelper.ApplyLogo(picLogo, lblLogoEmpty);
        }

        private void BtnUploadLogo_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Select Company Logo (will be sized to 300px x 300px)";
                dlg.Filter = "Image Files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    string base64 = CompanyLogoHelper.NormalizeImageFileTo300x300PngBase64(dlg.FileName);
                    Service.SaveCompanyLogo(base64, AppSession.UserId);
                    CompanyLogoHelper.ApplyLogo(picLogo, lblLogoEmpty);
                    lblStatus.ForeColor = Color.Green;
                    lblStatus.Text = "Company logo updated (300px x 300px) and saved.";
                }
                catch (Exception ex)
                {
                    lblStatus.ForeColor = Color.Red;
                    lblStatus.Text = ex.Message;
                }
            }
        }

        private void BtnClearLogo_Click(object sender, EventArgs e)
        {
            try
            {
                Service.SaveCompanyLogo(string.Empty, AppSession.UserId);
                CompanyLogoHelper.ApplyLogo(picLogo, lblLogoEmpty);
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Company logo cleared.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnSaveCompany_Click(object sender, EventArgs e)
        {
            try
            {
                Service.SaveCompanyInfo(
                    txtCompanyName.Text, txtAdminName.Text, txtDesignation.Text,
                    txtMobile.Text, txtEmail.Text, AppSession.UserId);
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Company information saved and audited.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnSaveMaster_Click(object sender, EventArgs e)
        {
            if (txtNewMaster.Text != txtConfirmMaster.Text)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "New master password and confirmation do not match.";
                return;
            }

            try
            {
                Service.SetMasterPassword(txtNewMaster.Text, txtCurrentMaster.Text, AppSession.UserId);
                txtCurrentMaster.Clear();
                txtNewMaster.Clear();
                txtConfirmMaster.Clear();
                LoadData();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Master password updated securely.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnEditDailyLog_Click(object sender, EventArgs e)
        {
            ComboItem emp = cboEmployee.SelectedItem as ComboItem;
            if (emp == null)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Select an employee first.";
                return;
            }

            try
            {
                Service.EditDailyPerformanceWithMasterPassword(
                    emp.Id, dtpLogDate.Value.Date, (double)numWorkHours.Value, (double)numWastedHours.Value,
                    txtEditReason.Text, txtGateMaster.Text, AppSession.UserId);
                txtGateMaster.Clear();
                txtEditReason.Clear();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Daily work log updated and recorded in MasterPasswordLog.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }
    }
}
