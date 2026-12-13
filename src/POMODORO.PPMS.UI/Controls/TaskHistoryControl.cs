using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Controls
{
    public class TaskHistoryControl : UserControl
    {
        private Label lblEmp;
        private ComboBox cboEmployee;
        private Label lblPer;
        private ComboBox cboPeriod;
        private Label lblSearch;
        private TextBox txtSearch;
        private Button btnRefresh;
        private Button btnExportSheet;
        private Button btnQuickExport;
        private Button btnOpenSync;
        private Label lblSummary;
        private Label lblCompHeader;
        private DataGridView dgvCompletions;
        private Label lblLedgerHeader;
        private DataGridView dgvLedger;

        public event EventHandler OpenSyncRequested;

        public TaskHistoryControl()
        {
            InitializeComponent();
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

        private int SelectedEmployeeId
        {
            get
            {
                ComboItem item = cboEmployee.SelectedItem as ComboItem;
                return item != null ? item.Id : AppSession.EmployeeId;
            }
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.PageBg;
            this.Padding = new Padding(16);
            this.AutoScroll = true;

            Label lblTitle = new Label();
            lblTitle.Text = "Task Completion Details & Immutable Point Ledger";
            lblTitle.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            lblTitle.ForeColor = AppTheme.HeaderDark;
            lblTitle.Location = new Point(16, 12);
            lblTitle.Size = new Size(650, 30);

            lblEmp = new Label { Text = "Employee:", Location = new Point(16, 52), Size = new Size(70, 22) };
            cboEmployee = new ComboBox { Location = new Point(90, 49), Size = new Size(195, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            cboEmployee.SelectedIndexChanged += new EventHandler(FilterChanged);

            lblPer = new Label { Text = "Period:", Location = new Point(295, 52), Size = new Size(48, 22) };
            cboPeriod = new ComboBox { Location = new Point(346, 49), Size = new Size(105, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            cboPeriod.Items.AddRange(new object[] { "All", "Today", "ThisWeek", "ThisMonth", "ThisYear" });
            cboPeriod.SelectedIndex = 0;
            cboPeriod.SelectedIndexChanged += new EventHandler(FilterChanged);

            lblSearch = new Label { Text = "Search:", Location = new Point(460, 52), Size = new Size(50, 22) };
            txtSearch = new TextBox { Location = new Point(512, 49), Size = new Size(145, 23) };

            btnRefresh = new Button { Text = "Filter", Location = new Point(665, 47), Size = new Size(74, 28) };
            AppTheme.StyleButton(btnRefresh, AppTheme.PrimaryBlue, Color.White);
            btnRefresh.Click += new EventHandler(FilterChanged);

            btnExportSheet = new Button { Text = "CSV / HTML", Location = new Point(744, 47), Size = new Size(100, 28) };
            AppTheme.StyleButton(btnExportSheet, AppTheme.TealAccent, Color.White);
            btnExportSheet.Click += new EventHandler(BtnExportSheet_Click);

            btnQuickExport = new Button { Text = "Sync (.ppme)", Location = new Point(850, 47), Size = new Size(110, 28) };
            AppTheme.StyleButton(btnQuickExport, AppTheme.EmeraldGreen, Color.White);
            btnQuickExport.Click += new EventHandler(BtnQuickExport_Click);

            btnOpenSync = new Button { Text = "Admin Sync", Location = new Point(966, 47), Size = new Size(105, 28) };
            AppTheme.StyleButton(btnOpenSync, AppTheme.VioletAccent, Color.White);
            btnOpenSync.Click += new EventHandler(BtnOpenSync_Click);

            lblSummary = new Label();
            lblSummary.Location = new Point(16, 84);
            lblSummary.Size = new Size(920, 28);
            lblSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblSummary.BackColor = Color.FromArgb(224, 231, 255);
            lblSummary.ForeColor = Color.FromArgb(30, 58, 138);
            lblSummary.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblSummary.TextAlign = ContentAlignment.MiddleLeft;
            lblSummary.Padding = new Padding(8, 0, 0, 0);

            lblCompHeader = new Label();
            lblCompHeader.Text = "Completed Tasks (Standard & Custom Non-Countable) & All Completion Times";
            lblCompHeader.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblCompHeader.ForeColor = AppTheme.SlateText;
            lblCompHeader.Location = new Point(16, 120);
            lblCompHeader.Size = new Size(650, 22);

            dgvCompletions = new DataGridView();
            dgvCompletions.Location = new Point(16, 146);
            dgvCompletions.Size = new Size(920, 250);
            dgvCompletions.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            dgvCompletions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvCompletions.ReadOnly = true;
            dgvCompletions.AllowUserToAddRows = false;
            dgvCompletions.AllowUserToDeleteRows = false;
            dgvCompletions.RowHeadersVisible = false;
            dgvCompletions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvCompletions.Columns.Add("CompletedAt", "Completed At");
            dgvCompletions.Columns.Add("FileReferenceNumber", "File Ref");
            dgvCompletions.Columns.Add("TaskTitle", "Task");
            dgvCompletions.Columns.Add("TaskTypeName", "Type");
            dgvCompletions.Columns.Add("StandardTimeMinutes", "Required (m)");
            dgvCompletions.Columns.Add("ActualTimeMinutes", "Completion (m)");
            dgvCompletions.Columns.Add("VarianceMinutes", "Saved (m)");
            dgvCompletions.Columns.Add("PointsEarned", "Points");
            dgvCompletions.Columns.Add("IsRework", "Rework");
            AppTheme.StyleGrid(dgvCompletions);

            lblLedgerHeader = new Label();
            lblLedgerHeader.Text = "Immutable Point Ledger (Career / Earned File / Reward Points)";
            lblLedgerHeader.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblLedgerHeader.ForeColor = AppTheme.SlateText;
            lblLedgerHeader.Location = new Point(16, 406);
            lblLedgerHeader.Size = new Size(520, 22);

            dgvLedger = new DataGridView();
            dgvLedger.Location = new Point(16, 432);
            dgvLedger.Size = new Size(920, 175);
            dgvLedger.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvLedger.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvLedger.ReadOnly = true;
            dgvLedger.AllowUserToAddRows = false;
            dgvLedger.AllowUserToDeleteRows = false;
            dgvLedger.RowHeadersVisible = false;
            dgvLedger.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvLedger.Columns.Add("PointType", "Point Type");
            dgvLedger.Columns.Add("Points", "Points");
            dgvLedger.Columns.Add("Reason", "Reason");
            dgvLedger.Columns.Add("ReferenceType", "Source");
            dgvLedger.Columns.Add("CreatedAt", "Timestamp");
            AppTheme.StyleGrid(dgvLedger);

            this.Resize += new EventHandler(TaskHistoryControl_Resize);

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblEmp);
            this.Controls.Add(cboEmployee);
            this.Controls.Add(lblPer);
            this.Controls.Add(cboPeriod);
            this.Controls.Add(lblSearch);
            this.Controls.Add(txtSearch);
            this.Controls.Add(btnRefresh);
            this.Controls.Add(btnExportSheet);
            this.Controls.Add(btnQuickExport);
            this.Controls.Add(btnOpenSync);
            this.Controls.Add(lblSummary);
            this.Controls.Add(lblCompHeader);
            this.Controls.Add(dgvCompletions);
            this.Controls.Add(lblLedgerHeader);
            this.Controls.Add(dgvLedger);
        }

        public void Reload()
        {
            ApplyRoleLayout();
            LoadEmployees();
            LoadHistoryData();
        }

        private void ApplyRoleLayout()
        {
            bool isAdmin = AppSession.IsAdministrator;
            lblEmp.Visible = isAdmin;
            cboEmployee.Visible = isAdmin;
            cboEmployee.Width = 175;
            int startX = isAdmin ? 275 : 16;
            lblPer.Location = new Point(startX, 52);
            cboPeriod.Location = new Point(startX + 48, 49);
            lblSearch.Location = new Point(startX + 158, 52);
            txtSearch.Location = new Point(startX + 208, 49);
            txtSearch.Width = 125;
            btnRefresh.Location = new Point(startX + 339, 47);
            btnExportSheet.Location = new Point(startX + 418, 47);
            btnQuickExport.Location = new Point(startX + 523, 47);
            btnOpenSync.Location = new Point(startX + 638, 47);
        }

        private void TaskHistoryControl_Resize(object sender, EventArgs e)
        {
            int availH = Math.Max(220, this.ClientSize.Height - 180);
            int topGridH = (int)(availH * 0.56);
            int bottomGridH = Math.Max(90, availH - topGridH - 36);
            dgvCompletions.Height = topGridH;
            lblLedgerHeader.Top = dgvCompletions.Bottom + 10;
            dgvLedger.Top = lblLedgerHeader.Bottom + 4;
            dgvLedger.Height = bottomGridH;
        }

        private void LoadEmployees()
        {
            int prevId = SelectedEmployeeId;
            cboEmployee.SelectedIndexChanged -= new EventHandler(FilterChanged);
            cboEmployee.Items.Clear();

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int selectedIdx = 0;
            foreach (dynamic emp in empSvc.GetAllEmployees())
            {
                int id = Convert.ToInt32(emp.Id);
                if (!AppSession.IsAdministrator && AppSession.EmployeeId > 0 && id != AppSession.EmployeeId)
                    continue;

                int idx = cboEmployee.Items.Add(new ComboItem
                {
                    Id = id,
                    Name = string.Format("{0} {1} ({2})", emp.FirstName, emp.LastName, emp.EmployeeCode).Trim()
                });
                if (id == prevId || (prevId <= 0 && id == AppSession.EmployeeId))
                    selectedIdx = idx;
            }

            if (cboEmployee.Items.Count > 0)
                cboEmployee.SelectedIndex = selectedIdx;

            cboEmployee.Enabled = AppSession.IsAdministrator;
            cboEmployee.SelectedIndexChanged += new EventHandler(FilterChanged);
        }

        private void FilterChanged(object sender, EventArgs e)
        {
            LoadHistoryData();
        }

        private void LoadHistoryData()
        {
            dgvCompletions.Rows.Clear();
            dgvLedger.Rows.Clear();

            int empId = SelectedEmployeeId;
            if (empId <= 0)
                return;

            try
            {
                string period = cboPeriod.SelectedItem != null ? cboPeriod.SelectedItem.ToString() : "All";
                var taskSvc = new TaskService(DatabaseService.ConnectionString);
                List<dynamic> completions = taskSvc.GetTaskCompletionHistory(empId, period, txtSearch.Text);

                int totalStd = 0;
                int totalAct = 0;
                int stdAct = 0;
                int customAct = 0;
                int totalPts = 0;
                int reworkCount = 0;

                foreach (dynamic c in completions)
                {
                    int std = Convert.ToInt32(c.StandardTimeMinutes);
                    int act = Convert.ToInt32(c.ActualTimeMinutes);
                    int pts = Convert.ToInt32(c.PointsEarned);
                    bool rework = Convert.ToInt32(c.IsRework) == 1;
                    bool isStandard = Convert.ToInt32(c.IsStandard) == 1;

                    totalStd += std;
                    totalAct += act;
                    if (isStandard)
                        stdAct += act;
                    else
                        customAct += act;
                    totalPts += pts;
                    if (rework)
                        reworkCount++;

                    dgvCompletions.Rows.Add(
                        FormatDate(Convert.ToString(c.CompletedAt)),
                        Convert.ToString(c.FileReferenceNumber),
                        Convert.ToString(c.TaskTitle),
                        isStandard ? Convert.ToString(c.TaskTypeName) : "Custom (Non-Countable)",
                        Convert.ToString(std),
                        Convert.ToString(act),
                        Convert.ToString(c.VarianceMinutes),
                        Convert.ToString(pts),
                        rework ? "Yes" : "No");
                }

                dynamic summary = taskSvc.GetEmployeePointSummary(empId);
                lblSummary.Text = string.Format(
                    "Completions: {0} (Rework: {1}) | Required: {2}m | All Completion: {3}m (Std: {4}m, Custom: {5}m) | Pts: {6} | Career: {7} | File: {8} | Reward: {9}",
                    completions.Count, reworkCount, totalStd, totalAct, stdAct, customAct, totalPts,
                    summary.CareerPoints, summary.FilePoints, summary.RewardPoints);

                List<dynamic> ledger = taskSvc.GetPointLedger(empId, 100);
                foreach (dynamic row in ledger)
                {
                    dgvLedger.Rows.Add(
                        Convert.ToString(row.PointType),
                        Convert.ToString(row.Points),
                        Convert.ToString(row.Reason),
                        Convert.ToString(row.ReferenceType),
                        FormatDate(Convert.ToString(row.CreatedAt)));
                }
            }
            catch (Exception ex)
            {
                lblSummary.Text = "Could not load task history: " + ex.Message;
            }
        }

        private void BtnExportSheet_Click(object sender, EventArgs e)
        {
            string empText = cboEmployee.SelectedItem != null ? cboEmployee.SelectedItem.ToString() : "Employee";
            string periodText = cboPeriod.SelectedItem != null ? cboPeriod.SelectedItem.ToString() : "All";
            AppTheme.ExportGridDialog(this,
                "TaskCompletionHistory",
                string.Format("Task Completion Report - {0} ({1})", empText, periodText),
                lblSummary.Text,
                dgvCompletions);
        }

        private void BtnQuickExport_Click(object sender, EventArgs e)
        {
            if (OpenSyncRequested != null)
                OpenSyncRequested(this, EventArgs.Empty);
        }

        private void BtnOpenSync_Click(object sender, EventArgs e)
        {
            if (OpenSyncRequested != null)
                OpenSyncRequested(this, EventArgs.Empty);
        }

        private static string FormatDate(string iso)
        {
            DateTime parsed;
            if (!string.IsNullOrEmpty(iso) && DateTime.TryParse(iso, out parsed))
                return parsed.ToString("yyyy-MM-dd HH:mm");
            return iso ?? string.Empty;
        }
    }
}
