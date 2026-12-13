using System;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class AdminPanel : Form
    {
        private PictureBox picCompanyLogo;
        private Label lblLogoPlaceholder;
        private Label lblCompanyName;

        public AdminPanel()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Admin Dashboard - Configuration & Security";
            this.Size = new Size(720, 520);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblTitle = new Label();
            lblTitle.Text = "Admin Dashboard";
            lblTitle.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            lblTitle.Location = new Point(30, 18);
            lblTitle.Size = new Size(320, 32);

            Button btnCompany = new Button();
            btnCompany.Text = "Company Info, Logo & Master Password";
            btnCompany.Location = new Point(30, 72);
            btnCompany.Size = new Size(290, 42);
            btnCompany.Click += new EventHandler((s, e) =>
            {
                using (var form = new CompanyAndMasterPasswordForm())
                {
                    form.ShowDialog(this);
                }
                RefreshBranding();
            });

            Button btnTemplates = new Button();
            btnTemplates.Text = "Standard Task Templates";
            btnTemplates.Location = new Point(30, 126);
            btnTemplates.Size = new Size(290, 42);
            btnTemplates.Click += new EventHandler((s, e) => { using (var form = new StandardTemplateForm()) { form.ShowDialog(this); } });

            Button btnReward = new Button();
            btnReward.Text = "Reward Points Adjustment";
            btnReward.Location = new Point(30, 180);
            btnReward.Size = new Size(290, 42);
            btnReward.Click += new EventHandler((s, e) => { using (var form = new RewardPointsForm()) { form.ShowDialog(this); } });

            Button btnConfig = new Button();
            btnConfig.Text = "System Configuration";
            btnConfig.Location = new Point(30, 234);
            btnConfig.Size = new Size(290, 42);
            btnConfig.Click += new EventHandler((s, e) => { using (var form = new AuditAndConfigForm(0)) { form.ShowDialog(this); } });

            Button btnAudit = new Button();
            btnAudit.Text = "Audit & Master Password Logs";
            btnAudit.Location = new Point(30, 288);
            btnAudit.Size = new Size(290, 42);
            btnAudit.Click += new EventHandler((s, e) => { using (var form = new AuditAndConfigForm(1)) { form.ShowDialog(this); } });

            Button btnExport = new Button();
            btnExport.Text = "Encrypted Export / Import";
            btnExport.Location = new Point(30, 342);
            btnExport.Size = new Size(290, 42);
            btnExport.BackColor = Color.LightBlue;
            btnExport.Click += new EventHandler((s, e) => { using (var form = new ImportExportForm()) { form.ShowDialog(this); } });

            lblCompanyName = new Label();
            lblCompanyName.Text = "Company Logo";
            lblCompanyName.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblCompanyName.Location = new Point(365, 38);
            lblCompanyName.Size = new Size(300, 26);
            lblCompanyName.TextAlign = ContentAlignment.MiddleCenter;

            picCompanyLogo = new PictureBox();
            picCompanyLogo.Location = new Point(365, 72);
            picCompanyLogo.Size = new Size(300, 300);
            picCompanyLogo.SizeMode = PictureBoxSizeMode.CenterImage;
            picCompanyLogo.BorderStyle = BorderStyle.FixedSingle;
            picCompanyLogo.BackColor = Color.White;

            lblLogoPlaceholder = new Label();
            lblLogoPlaceholder.Text = "No Company Logo\n(300px x 300px)";
            lblLogoPlaceholder.Location = new Point(375, 190);
            lblLogoPlaceholder.Size = new Size(280, 50);
            lblLogoPlaceholder.TextAlign = ContentAlignment.MiddleCenter;
            lblLogoPlaceholder.ForeColor = Color.Gray;
            lblLogoPlaceholder.BackColor = Color.White;

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(565, 425);
            btnClose.Size = new Size(100, 32);
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(lblTitle);
            this.Controls.Add(btnCompany);
            this.Controls.Add(btnTemplates);
            this.Controls.Add(btnReward);
            this.Controls.Add(btnConfig);
            this.Controls.Add(btnAudit);
            this.Controls.Add(btnExport);
            this.Controls.Add(lblCompanyName);
            this.Controls.Add(picCompanyLogo);
            this.Controls.Add(lblLogoPlaceholder);
            this.Controls.Add(btnClose);
            lblLogoPlaceholder.BringToFront();

            RefreshBranding();
        }

        private void RefreshBranding()
        {
            try
            {
                var adminSvc = new AdminService(DatabaseService.ConnectionString);
                dynamic info = adminSvc.GetCompanyInfo();
                string name = Convert.ToString(info.CompanyName);
                lblCompanyName.Text = string.IsNullOrEmpty(name) ? "Company Logo (300x300)" : name;
            }
            catch { }

            CompanyLogoHelper.ApplyLogo(picCompanyLogo, lblLogoPlaceholder);
        }
    }
}
