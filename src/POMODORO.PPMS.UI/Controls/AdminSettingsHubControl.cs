using System;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.UI.Forms;

namespace POMODORO.PPMS.UI.Controls
{
    public class AdminSettingsHubControl : UserControl
    {
        private TabControl tabs;

        public AdminSettingsHubControl()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.PageBg;
            this.Padding = new Padding(12);

            Label lblTitle = new Label();
            lblTitle.Text = "Admin Settings, Company Branding, Master Password, Rewards & Audit Logs";
            lblTitle.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            lblTitle.ForeColor = AppTheme.HeaderDark;
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 36;

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;

            var tabCompany = new TabPage("Company Info, 300x300 Logo & Master Password");
            var tabRewards = new TabPage("Reward Points Adjustment");
            var tabConfigAudit = new TabPage("System Config, Audit & Master Logs");
            var tabMedals = new TabPage("Medals & Designation Emojis");

            var companyForm = new CompanyAndMasterPasswordForm();
            AppTheme.PrepareEmbeddedForm(companyForm);
            tabCompany.Controls.Add(companyForm);
            companyForm.Show();

            var rewardForm = new RewardPointsForm();
            AppTheme.PrepareEmbeddedForm(rewardForm);
            tabRewards.Controls.Add(rewardForm);
            rewardForm.Show();

            var auditForm = new AuditAndConfigForm(0);
            AppTheme.PrepareEmbeddedForm(auditForm);
            tabConfigAudit.Controls.Add(auditForm);
            auditForm.Show();

            var medalsForm = new MedalsAndEmojisForm();
            AppTheme.PrepareEmbeddedForm(medalsForm);
            tabMedals.Controls.Add(medalsForm);
            medalsForm.Show();

            tabs.TabPages.Add(tabCompany);
            tabs.TabPages.Add(tabRewards);
            tabs.TabPages.Add(tabConfigAudit);
            tabs.TabPages.Add(tabMedals);

            this.Controls.Add(tabs);
            this.Controls.Add(lblTitle);
        }

        public void Reload()
        {
            tabs.TabPages.Clear();

            var tabCompany = new TabPage("Company Info, 300x300 Logo & Master Password");
            var tabRewards = new TabPage("Reward Points Adjustment");
            var tabConfigAudit = new TabPage("System Config, Audit & Master Logs");
            var tabMedals = new TabPage("Medals & Designation Emojis");

            var companyForm = new CompanyAndMasterPasswordForm();
            AppTheme.PrepareEmbeddedForm(companyForm);
            tabCompany.Controls.Add(companyForm);
            companyForm.Show();

            var rewardForm = new RewardPointsForm();
            AppTheme.PrepareEmbeddedForm(rewardForm);
            tabRewards.Controls.Add(rewardForm);
            rewardForm.Show();

            var auditForm = new AuditAndConfigForm(0);
            AppTheme.PrepareEmbeddedForm(auditForm);
            tabConfigAudit.Controls.Add(auditForm);
            auditForm.Show();

            var medalsForm = new MedalsAndEmojisForm();
            AppTheme.PrepareEmbeddedForm(medalsForm);
            tabMedals.Controls.Add(medalsForm);
            medalsForm.Show();

            tabs.TabPages.Add(tabCompany);
            tabs.TabPages.Add(tabRewards);
            tabs.TabPages.Add(tabConfigAudit);
            tabs.TabPages.Add(tabMedals);
        }
    }
}
