using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Controls
{
    public class DetailedReportsControl : UserControl
    {
        private Label lblEmp;
        private ComboBox cboEmployee;
        private Button btnRefresh;
        private Button btnExportSheet;
        private Label lblHeaderCard;
        private Label lblRanksCard;
        private TabControl tabs;
        private TabPage tabOrg;
        private DataGridView dgvMatrix;
        private DataGridView dgvDaily;
        private DataGridView dgvAchievements;
        private DataGridView dgvLeaderboard;
        private DataGridView dgvDepartments;

        public DetailedReportsControl()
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
            lblTitle.Text = "Detailed Performance Reports, Ranks & Analytics";
            lblTitle.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            lblTitle.ForeColor = AppTheme.HeaderDark;
            lblTitle.Location = new Point(16, 12);
            lblTitle.Size = new Size(650, 30);

            lblEmp = new Label { Text = "Employee:", Location = new Point(16, 50), Size = new Size(70, 22) };
            cboEmployee = new ComboBox { Location = new Point(90, 47), Size = new Size(260, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            cboEmployee.SelectedIndexChanged += new EventHandler(CboEmployee_SelectedIndexChanged);

            btnRefresh = new Button { Text = "Refresh Reports", Location = new Point(362, 45), Size = new Size(140, 28) };
            AppTheme.StyleButton(btnRefresh, AppTheme.PrimaryBlue, Color.White);
            btnRefresh.Click += new EventHandler(BtnRefresh_Click);

            btnExportSheet = new Button { Text = "Export CSV / HTML", Location = new Point(510, 45), Size = new Size(160, 28) };
            AppTheme.StyleButton(btnExportSheet, AppTheme.EmeraldGreen, Color.White);
            btnExportSheet.Click += new EventHandler(BtnExportSheet_Click);

            lblHeaderCard = new Label();
            lblHeaderCard.Location = new Point(16, 82);
            lblHeaderCard.Size = new Size(920, 30);
            lblHeaderCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblHeaderCard.BackColor = Color.FromArgb(236, 253, 245);
            lblHeaderCard.ForeColor = Color.FromArgb(6, 95, 70);
            lblHeaderCard.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblHeaderCard.TextAlign = ContentAlignment.MiddleLeft;
            lblHeaderCard.Padding = new Padding(8, 0, 0, 0);

            lblRanksCard = new Label();
            lblRanksCard.Location = new Point(16, 116);
            lblRanksCard.Size = new Size(920, 28);
            lblRanksCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblRanksCard.BackColor = Color.FromArgb(245, 243, 255);
            lblRanksCard.ForeColor = Color.FromArgb(91, 33, 182);
            lblRanksCard.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblRanksCard.TextAlign = ContentAlignment.MiddleLeft;
            lblRanksCard.Padding = new Padding(8, 0, 0, 0);

            tabs = new TabControl();
            tabs.Location = new Point(16, 152);
            tabs.Size = new Size(920, 480);
            tabs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            TabPage tabMatrix = new TabPage("Template & Custom Breakdown (All Completion Times)");
            TabPage tabDaily = new TabPage("Daily Performance History");
            TabPage tabBadges = new TabPage("Earned Medals & Achievements");
            tabOrg = new TabPage("Company & Department Comparison");

            dgvMatrix = CreateFillGrid();
            dgvMatrix.Columns.Add("CategoryName", "Standard Template / Task Type");
            dgvMatrix.Columns.Add("Kind", "Category");
            dgvMatrix.Columns.Add("TotalCount", "All-Time");
            dgvMatrix.Columns.Add("ThisYear", "This Year");
            dgvMatrix.Columns.Add("ThisMonth", "This Month");
            dgvMatrix.Columns.Add("ThisWeek", "This Week");
            dgvMatrix.Columns.Add("Today", "Today");
            dgvMatrix.Columns.Add("CompletedCount", "Completed");
            dgvMatrix.Columns.Add("TotalRequiredMinutes", "Required (m)");
            dgvMatrix.Columns.Add("TotalCompletionMinutes", "Completion Time (m)");
            tabMatrix.Controls.Add(dgvMatrix);

            dgvDaily = CreateFillGrid();
            dgvDaily.Columns.Add("PerformanceDate", "Date");
            dgvDaily.Columns.Add("WorkHours", "Work Hours");
            dgvDaily.Columns.Add("WastedHours", "Wasted Hours");
            dgvDaily.Columns.Add("PerformanceScore", "Score %");
            tabDaily.Controls.Add(dgvDaily);

            dgvAchievements = CreateFillGrid();
            dgvAchievements.Columns.Add("AchievementName", "Achievement");
            dgvAchievements.Columns.Add("BadgeType", "Badge");
            dgvAchievements.Columns.Add("EarlyCompletionPercent", "Early %");
            dgvAchievements.Columns.Add("EarnedAt", "Earned At");
            tabBadges.Controls.Add(dgvAchievements);

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Vertical;
            split.SplitterDistance = 580;

            dgvLeaderboard = CreateFillGrid();
            dgvLeaderboard.Columns.Add("Name", "Employee");
            dgvLeaderboard.Columns.Add("Designation", "Designation");
            dgvLeaderboard.Columns.Add("CompletedTasks", "Completed");
            dgvLeaderboard.Columns.Add("TotalPoints", "Points");
            split.Panel1.Controls.Add(dgvLeaderboard);

            dgvDepartments = CreateFillGrid();
            dgvDepartments.Columns.Add("Department", "Department");
            dgvDepartments.Columns.Add("EmployeeCount", "Employees");
            dgvDepartments.Columns.Add("TotalTasks", "Total Tasks");
            dgvDepartments.Columns.Add("CompletedTasks", "Completed");
            dgvDepartments.Columns.Add("TotalPoints", "Points");
            split.Panel2.Controls.Add(dgvDepartments);
            tabOrg.Controls.Add(split);

            tabs.TabPages.Add(tabMatrix);
            tabs.TabPages.Add(tabDaily);
            tabs.TabPages.Add(tabBadges);
            tabs.TabPages.Add(tabOrg);

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblEmp);
            this.Controls.Add(cboEmployee);
            this.Controls.Add(btnRefresh);
            this.Controls.Add(btnExportSheet);
            this.Controls.Add(lblHeaderCard);
            this.Controls.Add(lblRanksCard);
            this.Controls.Add(tabs);
        }

        private static DataGridView CreateFillGrid()
        {
            var grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            AppTheme.StyleGrid(grid);
            return grid;
        }

        public void Reload(int? focusEmployeeId)
        {
            ApplyRoleVisibility();
            LoadEmployees(focusEmployeeId);
            LoadReportData();
        }

        private void ApplyRoleVisibility()
        {
            bool isAdmin = AppSession.IsAdministrator;
            lblEmp.Visible = isAdmin;
            cboEmployee.Visible = isAdmin;
            btnRefresh.Location = isAdmin ? new Point(362, 45) : new Point(16, 45);
            btnExportSheet.Location = new Point(btnRefresh.Right + 8, 45);

            if (isAdmin)
            {
                if (!tabs.TabPages.Contains(tabOrg))
                    tabs.TabPages.Add(tabOrg);
            }
            else
            {
                if (tabs.TabPages.Contains(tabOrg))
                    tabs.TabPages.Remove(tabOrg);
            }
        }

        private void LoadEmployees(int? focusEmployeeId)
        {
            int targetId = focusEmployeeId.HasValue && focusEmployeeId.Value > 0
                ? focusEmployeeId.Value
                : SelectedEmployeeId;

            cboEmployee.SelectedIndexChanged -= new EventHandler(CboEmployee_SelectedIndexChanged);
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
                if (id == targetId || (targetId <= 0 && id == AppSession.EmployeeId))
                    selectedIdx = idx;
            }

            if (cboEmployee.Items.Count > 0)
                cboEmployee.SelectedIndex = selectedIdx;

            cboEmployee.Enabled = AppSession.IsAdministrator;
            cboEmployee.SelectedIndexChanged += new EventHandler(CboEmployee_SelectedIndexChanged);
        }

        private void CboEmployee_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadReportData();
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            LoadReportData();
        }

        private void BtnExportSheet_Click(object sender, EventArgs e)
        {
            DataGridView targetGrid = dgvMatrix;
            string tabTitle = "Detailed Report";
            if (tabs.SelectedTab != null)
            {
                tabTitle = tabs.SelectedTab.Text;
                if (tabs.SelectedTab.Controls.Contains(dgvDaily))
                    targetGrid = dgvDaily;
                else if (tabs.SelectedTab.Controls.Contains(dgvAchievements))
                    targetGrid = dgvAchievements;
                else if (tabs.SelectedTab == tabOrg)
                    targetGrid = dgvLeaderboard;
            }

            AppTheme.ExportGridDialog(this,
                "DetailedReport",
                tabTitle,
                lblHeaderCard.Text + " | " + lblRanksCard.Text,
                targetGrid);
        }

        private void LoadReportData()
        {
            dgvMatrix.Rows.Clear();
            dgvDaily.Rows.Clear();
            dgvAchievements.Rows.Clear();
            dgvLeaderboard.Rows.Clear();
            dgvDepartments.Rows.Clear();

            int empId = SelectedEmployeeId;
            try
            {
                var reportSvc = new ReportService(DatabaseService.ConnectionString);
                var perfSvc = new PerformanceService(DatabaseService.ConnectionString);
                var achSvc = new AchievementService(DatabaseService.ConnectionString);

                if (empId > 0)
                {
                    dynamic hdr = reportSvc.GetEmployeeDetailHeader(empId);
                    if (hdr != null)
                    {
                        lblHeaderCard.Text = string.Format(
                            "{0} ({1})  |  Designation: {2}  |  Department: {3}  |  Total Files: {4}",
                            hdr.FullName, hdr.EmployeeCode, hdr.Designation, hdr.DepartmentName, hdr.TotalFiles);
                    }

                    dynamic rank = perfSvc.GetEmployeeRankSummary(empId);
                    string emoji;
                    string animalTitle;
                    string tagline;
                    perfSvc.GetAnimalDisplayInfo(Convert.ToDouble(rank.LatestScore), out emoji, out animalTitle, out tagline);
                    lblRanksCard.Text = string.Format(
                        "Career: {0} ({1} pts)  |  File Points: {2}  |  Reward Points: {3}  |  Military: {4}  |  Animal: {5} {6} ({7:0.#}%)  |  Medals: {8}",
                        rank.CareerRank, rank.CareerPoints, rank.FilePoints, rank.RewardPoints,
                        rank.MilitaryRank, emoji, rank.AnimalRank, rank.LatestScore, rank.MedalCount);

                    int totalCompletionAll = 0;
                    int customCompletionAll = 0;
                    foreach (dynamic r in reportSvc.GetEmployeeTaskBreakdownMatrix(empId))
                    {
                        int compMins = Convert.ToInt32(r.TotalCompletionMinutes);
                        totalCompletionAll += compMins;
                        if (Convert.ToString(r.Kind) != "Standard")
                            customCompletionAll += compMins;

                        dgvMatrix.Rows.Add(
                            Convert.ToString(r.CategoryName),
                            Convert.ToString(r.Kind),
                            Convert.ToString(r.TotalCount),
                            Convert.ToString(r.ThisYear),
                            Convert.ToString(r.ThisMonth),
                            Convert.ToString(r.ThisWeek),
                            Convert.ToString(r.Today),
                            Convert.ToString(r.CompletedCount),
                            Convert.ToString(r.TotalRequiredMinutes),
                            Convert.ToString(compMins));
                    }

                    if (hdr != null)
                    {
                        lblHeaderCard.Text = string.Format(
                            "{0} ({1})  |  Designation: {2}  |  Total Files: {3}  |  All Completion Time: {4}m (Custom: {5}m)",
                            hdr.FullName, hdr.EmployeeCode, hdr.Designation, hdr.TotalFiles,
                            totalCompletionAll, customCompletionAll);
                    }

                    foreach (dynamic d in perfSvc.GetPerformanceReport(empId, "ThisYear"))
                    {
                        dgvDaily.Rows.Add(
                            Convert.ToString(d.PerformanceDate),
                            Convert.ToString(d.WorkHours),
                            Convert.ToString(d.WastedHours),
                            Convert.ToString(d.PerformanceScore));
                    }

                    foreach (dynamic a in achSvc.GetEmployeeAchievements(empId))
                    {
                        dgvAchievements.Rows.Add(
                            Convert.ToString(a.AchievementName),
                            Convert.ToString(a.BadgeType),
                            Convert.ToString(a.EarlyCompletionPercent) + "%",
                            Convert.ToString(a.EarnedAt));
                    }
                }

                foreach (dynamic p in reportSvc.GetTopPerformers(100))
                {
                    dgvLeaderboard.Rows.Add(
                        Convert.ToString(p.Name),
                        Convert.ToString(p.Designation),
                        Convert.ToString(p.CompletedTasks),
                        Convert.ToString(p.TotalPoints));
                }

                foreach (dynamic dept in reportSvc.GetDepartmentComparison())
                {
                    dgvDepartments.Rows.Add(
                        Convert.ToString(dept.Department),
                        Convert.ToString(dept.EmployeeCount),
                        Convert.ToString(dept.TotalTasks),
                        Convert.ToString(dept.CompletedTasks),
                        Convert.ToString(dept.TotalPoints));
                }
            }
            catch (Exception ex)
            {
                lblHeaderCard.Text = "Could not load reports: " + ex.Message;
            }
        }
    }
}
