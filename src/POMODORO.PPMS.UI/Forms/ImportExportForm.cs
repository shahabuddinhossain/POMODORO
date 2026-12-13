using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class ImportExportForm : Form
    {
        private Label lblEmpTarget;
        private TextBox txtMasterPassword;
        private ComboBox cboEmployee;
        private CheckBox chkIncAuth;
        private CheckBox chkIncTemplates;
        private CheckBox chkIncHolidays;
        private CheckBox chkIncSchedule;
        private CheckBox chkIncConfig;
        private CheckBox chkIncRewards;
        private Button btnExportAdmin;
        private Button btnExportEmployee;
        private Button btnExportBackup;
        private TextBox txtImportPath;
        private Button btnBrowseImport;
        private Button btnInspect;
        private ComboBox cboConflictPolicy;
        private Button btnExecuteImport;
        private Label lblPreviewSummary;
        private DataGridView dgvConflicts;
        private DataGridView dgvHistory;
        private Label lblStatus;

        public ImportExportForm()
        {
            InitializeComponent();
        }

        private ImportExportService Service
        {
            get { return new ImportExportService(DatabaseService.ConnectionString, DatabaseService.DataDirectory); }
        }

        private void InitializeComponent()
        {
            this.Text = "Encrypted Import / Export & Backup (AES-256-CBC + HMAC-SHA256)";
            this.Size = new Size(980, 680);
            this.StartPosition = FormStartPosition.CenterParent;
            this.AutoScroll = true;
            this.Icon = CompanyLogoHelper.GetApplicationOrCompanyIcon();

            Label lblMaster = new Label();
            lblMaster.Text = "Master Password:";
            lblMaster.Location = new Point(20, 18);
            lblMaster.Size = new Size(115, 23);

            txtMasterPassword = new TextBox();
            txtMasterPassword.Location = new Point(140, 15);
            txtMasterPassword.Size = new Size(260, 23);
            txtMasterPassword.UseSystemPasswordChar = true;

            Label lblSecNote = new Label();
            lblSecNote.Text = "(Never stored or logged; used only in memory to encrypt/verify)";
            lblSecNote.ForeColor = Color.Gray;
            lblSecNote.Location = new Point(410, 18);
            lblSecNote.Size = new Size(530, 23);

            GroupBox grpExport = new GroupBox();
            grpExport.Text = "Encrypted Export (Share Templates with Users or Task History with Admin)";
            grpExport.Location = new Point(20, 48);
            grpExport.Size = new Size(925, 130);
            grpExport.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            chkIncAuth = new CheckBox { Text = "Admin Login Hash", Checked = true, Location = new Point(15, 22), Size = new Size(135, 22) };
            chkIncTemplates = new CheckBox { Text = "Standard Templates", Checked = true, Location = new Point(155, 22), Size = new Size(145, 22) };
            chkIncHolidays = new CheckBox { Text = "Holidays", Checked = true, Location = new Point(305, 22), Size = new Size(85, 22) };
            chkIncSchedule = new CheckBox { Text = "Weekday Schedule", Checked = true, Location = new Point(395, 22), Size = new Size(140, 22) };
            chkIncConfig = new CheckBox { Text = "User Settings", Checked = true, Location = new Point(540, 22), Size = new Size(110, 22) };
            chkIncRewards = new CheckBox { Text = "Reward Points", Checked = true, Location = new Point(655, 22), Size = new Size(120, 22) };

            lblEmpTarget = new Label { Text = "Task History Employee:", Location = new Point(15, 54), Size = new Size(135, 22) };
            cboEmployee = new ComboBox { Location = new Point(155, 51), Size = new Size(275, 23), DropDownStyle = ComboBoxStyle.DropDownList };

            btnExportAdmin = new Button();
            btnExportAdmin.Text = "Export Admin Package (.ppme)";
            btnExportAdmin.Location = new Point(15, 86);
            btnExportAdmin.Size = new Size(230, 32);
            btnExportAdmin.BackColor = Color.LightBlue;
            btnExportAdmin.Enabled = AppSession.IsAdministrator;
            btnExportAdmin.Click += new EventHandler(BtnExportAdmin_Click);

            btnExportEmployee = new Button();
            btnExportEmployee.Text = "Export Task History (.ppme)";
            btnExportEmployee.Location = new Point(260, 86);
            btnExportEmployee.Size = new Size(230, 32);
            btnExportEmployee.BackColor = Color.LightGreen;
            btnExportEmployee.Enabled = AppSession.EmployeeId > 0 || AppSession.IsAdministrator;
            btnExportEmployee.Click += new EventHandler(BtnExportEmployee_Click);

            btnExportBackup = new Button();
            btnExportBackup.Text = "Full Encrypted DB Backup (.ppme)";
            btnExportBackup.Location = new Point(505, 86);
            btnExportBackup.Size = new Size(230, 32);
            btnExportBackup.Enabled = AppSession.IsAdministrator;
            btnExportBackup.Click += new EventHandler(BtnExportBackup_Click);

            grpExport.Controls.Add(chkIncAuth);
            grpExport.Controls.Add(chkIncTemplates);
            grpExport.Controls.Add(chkIncHolidays);
            grpExport.Controls.Add(chkIncSchedule);
            grpExport.Controls.Add(chkIncConfig);
            grpExport.Controls.Add(chkIncRewards);
            grpExport.Controls.Add(lblEmpTarget);
            grpExport.Controls.Add(cboEmployee);
            grpExport.Controls.Add(btnExportAdmin);
            grpExport.Controls.Add(btnExportEmployee);
            grpExport.Controls.Add(btnExportBackup);

            GroupBox grpImport = new GroupBox();
            grpImport.Text = "Conflict-Safe Encrypted Import (Templates from Admin or Task History from Users)";
            grpImport.Location = new Point(20, 185);
            grpImport.Size = new Size(925, 260);
            grpImport.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label lblFile = new Label();
            lblFile.Text = "Package File:";
            lblFile.Location = new Point(15, 28);
            lblFile.Size = new Size(90, 23);

            txtImportPath = new TextBox();
            txtImportPath.Location = new Point(110, 25);
            txtImportPath.Size = new Size(540, 23);
            txtImportPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            btnBrowseImport = new Button();
            btnBrowseImport.Text = "Browse...";
            btnBrowseImport.Location = new Point(660, 23);
            btnBrowseImport.Size = new Size(90, 27);
            btnBrowseImport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseImport.Click += new EventHandler(BtnBrowseImport_Click);

            btnInspect = new Button();
            btnInspect.Text = "Inspect Package";
            btnInspect.Location = new Point(760, 23);
            btnInspect.Size = new Size(145, 27);
            btnInspect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnInspect.Click += new EventHandler(BtnInspect_Click);

            lblPreviewSummary = new Label();
            lblPreviewSummary.Text = "Select an encrypted .ppme package and click Inspect Package to preview conflicts.";
            lblPreviewSummary.Location = new Point(15, 60);
            lblPreviewSummary.Size = new Size(890, 23);
            lblPreviewSummary.ForeColor = Color.DarkBlue;
            lblPreviewSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            dgvConflicts = new DataGridView();
            dgvConflicts.Location = new Point(15, 86);
            dgvConflicts.Size = new Size(890, 122);
            dgvConflicts.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            dgvConflicts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvConflicts.ReadOnly = true;
            dgvConflicts.AllowUserToAddRows = false;
            dgvConflicts.AllowUserToDeleteRows = false;
            dgvConflicts.RowHeadersVisible = false;
            dgvConflicts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvConflicts.Columns.Add("EntityType", "Entity");
            dgvConflicts.Columns.Add("Key", "Key");
            dgvConflicts.Columns.Add("ExistingSummary", "Existing Local Value");
            dgvConflicts.Columns.Add("IncomingSummary", "Incoming Value");

            Label lblPolicy = new Label();
            lblPolicy.Text = "Conflict Policy:";
            lblPolicy.Location = new Point(15, 222);
            lblPolicy.Size = new Size(95, 23);

            cboConflictPolicy = new ComboBox();
            cboConflictPolicy.Location = new Point(115, 219);
            cboConflictPolicy.Size = new Size(240, 23);
            cboConflictPolicy.DropDownStyle = ComboBoxStyle.DropDownList;
            cboConflictPolicy.Items.Add("Abort (Make No Changes on Conflict)");
            cboConflictPolicy.Items.Add("Skip (Keep Existing Local Records)");
            cboConflictPolicy.Items.Add("Merge (Update Templates/Config/Holidays)");
            cboConflictPolicy.SelectedIndex = 0;

            btnExecuteImport = new Button();
            btnExecuteImport.Text = "Execute Import";
            btnExecuteImport.Location = new Point(745, 217);
            btnExecuteImport.Size = new Size(160, 32);
            btnExecuteImport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnExecuteImport.BackColor = Color.Khaki;
            btnExecuteImport.Click += new EventHandler(BtnExecuteImport_Click);

            grpImport.Controls.Add(lblFile);
            grpImport.Controls.Add(txtImportPath);
            grpImport.Controls.Add(btnBrowseImport);
            grpImport.Controls.Add(btnInspect);
            grpImport.Controls.Add(lblPreviewSummary);
            grpImport.Controls.Add(dgvConflicts);
            grpImport.Controls.Add(lblPolicy);
            grpImport.Controls.Add(cboConflictPolicy);
            grpImport.Controls.Add(btnExecuteImport);

            Label lblHistory = new Label();
            lblHistory.Text = "Import / Export History:";
            lblHistory.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblHistory.Location = new Point(20, 454);
            lblHistory.Size = new Size(240, 22);

            dgvHistory = new DataGridView();
            dgvHistory.Location = new Point(20, 478);
            dgvHistory.Size = new Size(925, 115);
            dgvHistory.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            dgvHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvHistory.ReadOnly = true;
            dgvHistory.AllowUserToAddRows = false;
            dgvHistory.AllowUserToDeleteRows = false;
            dgvHistory.RowHeadersVisible = false;
            dgvHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvHistory.Columns.Add("ActionType", "Action");
            dgvHistory.Columns.Add("FileName", "File");
            dgvHistory.Columns.Add("Username", "User");
            dgvHistory.Columns.Add("RecordsAffected", "Records");
            dgvHistory.Columns.Add("Status", "Status");
            dgvHistory.Columns.Add("ConflictPolicy", "Policy");
            dgvHistory.Columns.Add("CreatedAt", "Timestamp");

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(20, 603);
            lblStatus.Size = new Size(810, 23);
            lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(845, 600);
            btnClose.Size = new Size(100, 30);
            btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(lblMaster);
            this.Controls.Add(txtMasterPassword);
            this.Controls.Add(lblSecNote);
            this.Controls.Add(grpExport);
            this.Controls.Add(grpImport);
            this.Controls.Add(lblHistory);
            this.Controls.Add(dgvHistory);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnClose);

            RefreshView();
        }

        private class EmpComboItem
        {
            public int Id { get; set; }
            public string Name { get; set; }

            public override string ToString()
            {
                return Name;
            }
        }

        public void RefreshView()
        {
            ApplyRoleVisibility();
            LoadEmployees();
            LoadHistory();
        }

        private void ApplyRoleVisibility()
        {
            bool isAdmin = AppSession.IsAdministrator;
            chkIncAuth.Visible = isAdmin;
            chkIncTemplates.Visible = isAdmin;
            chkIncHolidays.Visible = isAdmin;
            chkIncSchedule.Visible = isAdmin;
            chkIncConfig.Visible = isAdmin;
            chkIncRewards.Visible = isAdmin;
            btnExportAdmin.Visible = isAdmin;
            btnExportBackup.Visible = isAdmin;
            lblEmpTarget.Visible = isAdmin;
            cboEmployee.Visible = isAdmin;

            if (!isAdmin)
            {
                btnExportEmployee.Location = new Point(15, 36);
            }
            else
            {
                btnExportEmployee.Location = new Point(260, 86);
            }
        }

        private void LoadEmployees()
        {
            cboEmployee.Items.Clear();
            try
            {
                var empSvc = new EmployeeService(DatabaseService.ConnectionString);
                int selIdx = 0;
                foreach (dynamic emp in empSvc.GetAllEmployees())
                {
                    int id = Convert.ToInt32(emp.Id);
                    if (!AppSession.IsAdministrator && AppSession.EmployeeId > 0 && id != AppSession.EmployeeId)
                        continue;

                    int idx = cboEmployee.Items.Add(new EmpComboItem
                    {
                        Id = id,
                        Name = string.Format("{0} {1} ({2})", emp.FirstName, emp.LastName, emp.EmployeeCode).Trim()
                    });
                    if (id == AppSession.EmployeeId)
                        selIdx = idx;
                }
                if (cboEmployee.Items.Count > 0)
                    cboEmployee.SelectedIndex = selIdx;
                cboEmployee.Enabled = AppSession.IsAdministrator;
            }
            catch { }
        }

        private bool ValidateMasterPassword()
        {
            if (string.IsNullOrEmpty(txtMasterPassword.Text))
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Please enter the master password.";
                txtMasterPassword.Focus();
                return false;
            }
            return true;
        }

        private int? CurrentUserId
        {
            get { return AppSession.UserId > 0 ? (int?)AppSession.UserId : null; }
        }

        private void BtnExportAdmin_Click(object sender, EventArgs e)
        {
            if (!AppSession.IsAdministrator || !ValidateMasterPassword())
                return;

            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "Encrypted PPMS Package (*.ppme)|*.ppme";
                dlg.FileName = string.Format("ppms_admin_{0:yyyyMMdd_HHmm}.ppme", DateTime.Now);
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    var opts = new AdminExportOptions
                    {
                        IncludeAdminAuth = chkIncAuth.Checked,
                        IncludeTemplates = chkIncTemplates.Checked,
                        IncludeHolidays = chkIncHolidays.Checked,
                        IncludeWeekdaySchedules = chkIncSchedule.Checked,
                        IncludeConfiguration = chkIncConfig.Checked,
                        IncludeRewardPoints = chkIncRewards.Checked
                    };
                    Service.ExportAdminPackage(dlg.FileName, txtMasterPassword.Text, opts, CurrentUserId);
                    lblStatus.ForeColor = Color.Green;
                    lblStatus.Text = "Encrypted admin package exported.";
                    LoadHistory();
                }
                catch (Exception ex)
                {
                    lblStatus.ForeColor = Color.Red;
                    lblStatus.Text = ex.Message;
                }
            }
        }

        private void BtnExportEmployee_Click(object sender, EventArgs e)
        {
            EmpComboItem emp = cboEmployee.SelectedItem as EmpComboItem;
            int targetEmpId = emp != null ? emp.Id : AppSession.EmployeeId;
            if (targetEmpId <= 0 || !ValidateMasterPassword())
                return;

            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "Encrypted PPMS Package (*.ppme)|*.ppme";
                dlg.FileName = string.Format("ppms_task_history_{0:yyyyMMdd_HHmm}.ppme", DateTime.Now);
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    Service.ExportEmployeePackage(dlg.FileName, txtMasterPassword.Text, targetEmpId, CurrentUserId);
                    lblStatus.ForeColor = Color.Green;
                    lblStatus.Text = "Encrypted task history package exported (completions, ledger, achievements, daily performance).";
                    LoadHistory();
                }
                catch (Exception ex)
                {
                    lblStatus.ForeColor = Color.Red;
                    lblStatus.Text = ex.Message;
                }
            }
        }

        private void BtnExportBackup_Click(object sender, EventArgs e)
        {
            if (!AppSession.IsAdministrator || !ValidateMasterPassword())
                return;

            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "Encrypted PPMS Backup (*.ppme)|*.ppme";
                dlg.FileName = string.Format("ppms_backup_{0:yyyyMMdd_HHmm}.ppme", DateTime.Now);
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    Service.ExportDatabase(dlg.FileName, txtMasterPassword.Text, CurrentUserId);
                    lblStatus.ForeColor = Color.Green;
                    lblStatus.Text = "Encrypted database backup created.";
                    LoadHistory();
                }
                catch (Exception ex)
                {
                    lblStatus.ForeColor = Color.Red;
                    lblStatus.Text = ex.Message;
                }
            }
        }

        private void BtnBrowseImport_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "Encrypted PPMS Package (*.ppme)|*.ppme|All Files (*.*)|*.*";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    txtImportPath.Text = dlg.FileName;
            }
        }

        private void BtnInspect_Click(object sender, EventArgs e)
        {
            if (!ValidateMasterPassword())
                return;

            dgvConflicts.Rows.Clear();
            try
            {
                ImportPreviewResult preview = Service.InspectImportPackage(txtImportPath.Text.Trim(), txtMasterPassword.Text);
                lblPreviewSummary.Text = string.Format(
                    "Type: {0} | Source: {1} | New: {2} | Duplicate Tx Auto-Skipped: {3} | Conflicts: {4}",
                    preview.PackageType, preview.SourceLabel, preview.NewRecordsCount,
                    preview.DuplicateTransactionsSkipped, preview.Conflicts.Count);

                foreach (ImportConflictItem c in preview.Conflicts)
                {
                    dgvConflicts.Rows.Add(c.EntityType, c.Key, c.ExistingSummary, c.IncomingSummary);
                }

                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Package verified (HMAC-SHA256 OK). Review conflicts before executing import.";
            }
            catch (Exception ex)
            {
                lblPreviewSummary.Text = "Package inspection failed.";
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnExecuteImport_Click(object sender, EventArgs e)
        {
            if (!ValidateMasterPassword())
                return;

            ImportConflictResolution policy = ImportConflictResolution.Abort;
            if (cboConflictPolicy.SelectedIndex == 1)
                policy = ImportConflictResolution.Skip;
            else if (cboConflictPolicy.SelectedIndex == 2)
                policy = ImportConflictResolution.Merge;

            try
            {
                ImportExecutionResult result = Service.ExecuteImportPackage(
                    txtImportPath.Text.Trim(), txtMasterPassword.Text, policy, CurrentUserId);

                lblStatus.ForeColor = result.Status == "Success" ? Color.Green : Color.DarkOrange;
                lblStatus.Text = result.Message;
                LoadHistory();
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void LoadHistory()
        {
            dgvHistory.Rows.Clear();
            try
            {
                List<dynamic> rows = Service.GetImportExportHistory(25);
                foreach (dynamic r in rows)
                {
                    dgvHistory.Rows.Add(
                        Convert.ToString(r.ActionType),
                        Convert.ToString(r.FileName),
                        Convert.ToString(r.Username),
                        Convert.ToString(r.RecordsAffected),
                        Convert.ToString(r.Status),
                        Convert.ToString(r.ConflictPolicy),
                        Convert.ToString(r.CreatedAt));
                }
            }
            catch { }
        }
    }
}
