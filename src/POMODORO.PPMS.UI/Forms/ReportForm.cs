using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class ReportForm : Form
    {
        private TabControl tabControl;
        private DataGridView dgvEmployee;
        private DataGridView dgvDepartment;
        private DataGridView dgvMonthly;
        private DataGridView dgvAchievements;
        private Label lblRankSummary;
        private Label lblStatus;

        public ReportForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Reports & Performance Comparison";
            this.Size = new Size(1000, 650);
            this.StartPosition = FormStartPosition.CenterParent;

            tabControl = new TabControl();
            tabControl.Location = new Point(10, 10);
            tabControl.Size = new Size(970, 540);

            TabPage tabEmployee = new TabPage("Employee Performance");
            TabPage tabDepartment = new TabPage("Department Comparison");
            TabPage tabMonthly = new TabPage("Monthly Trend (me)");
            TabPage tabRanks = new TabPage("My Ranks & Achievements");

            dgvEmployee = CreateGrid();
            dgvEmployee.Columns.Add("Name", "Name");
            dgvEmployee.Columns.Add("Designation", "Designation");
            dgvEmployee.Columns.Add("CompletedTasks", "Completed Tasks");
            dgvEmployee.Columns.Add("TotalPoints", "Points");
            tabEmployee.Controls.Add(dgvEmployee);

            dgvDepartment = CreateGrid();
            dgvDepartment.Columns.Add("Department", "Department");
            dgvDepartment.Columns.Add("EmployeeCount", "Employees");
            dgvDepartment.Columns.Add("TotalTasks", "Total Tasks");
            dgvDepartment.Columns.Add("CompletedTasks", "Completed");
            dgvDepartment.Columns.Add("TotalPoints", "Points");
            tabDepartment.Controls.Add(dgvDepartment);

            dgvMonthly = CreateGrid();
            dgvMonthly.Columns.Add("Month", "Month");
            dgvMonthly.Columns.Add("AvgPerformance", "Avg Performance %");
            dgvMonthly.Columns.Add("TotalWorkHours", "Work Hours");
            tabMonthly.Controls.Add(dgvMonthly);

            lblRankSummary = new Label();
            lblRankSummary.Text = "Career Rank: - | Military Rank: - | Animal Rank: - | Medals: 0";
            lblRankSummary.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lblRankSummary.Dock = DockStyle.Top;
            lblRankSummary.Height = 32;
            lblRankSummary.TextAlign = ContentAlignment.MiddleLeft;

            dgvAchievements = CreateGrid();
            dgvAchievements.Columns.Add("AchievementName", "Achievement");
            dgvAchievements.Columns.Add("BadgeType", "Badge");
            dgvAchievements.Columns.Add("EarlyCompletionPercent", "Early %");
            dgvAchievements.Columns.Add("EarnedAt", "Earned At");

            tabRanks.Controls.Add(dgvAchievements);
            tabRanks.Controls.Add(lblRankSummary);

            tabControl.TabPages.Add(tabEmployee);
            tabControl.TabPages.Add(tabDepartment);
            tabControl.TabPages.Add(tabMonthly);
            tabControl.TabPages.Add(tabRanks);

            lblStatus = new Label();
            lblStatus.Text = "Loading reports...";
            lblStatus.Location = new Point(10, 560);
            lblStatus.Size = new Size(760, 23);

            Button btnRefresh = new Button();
            btnRefresh.Text = "Refresh";
            btnRefresh.Location = new Point(770, 560);
            btnRefresh.Size = new Size(100, 30);
            btnRefresh.Click += new EventHandler(BtnRefresh_Click);

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(880, 560);
            btnClose.Size = new Size(100, 30);
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(tabControl);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnRefresh);
            this.Controls.Add(btnClose);

            LoadReports();
        }

        private static DataGridView CreateGrid()
        {
            DataGridView grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            return grid;
        }

        private void LoadReports()
        {
            dgvEmployee.Rows.Clear();
            dgvDepartment.Rows.Clear();
            dgvMonthly.Rows.Clear();
            dgvAchievements.Rows.Clear();

            try
            {
                var reportService = new ReportService(DatabaseService.ConnectionString);

                List<dynamic> employees = reportService.GetTopPerformers(500);
                foreach (dynamic employee in employees)
                {
                    dgvEmployee.Rows.Add(
                        Convert.ToString(employee.Name),
                        Convert.ToString(employee.Designation),
                        Convert.ToString(employee.CompletedTasks),
                        Convert.ToString(employee.TotalPoints));
                }

                List<dynamic> departments = reportService.GetDepartmentComparison();
                foreach (dynamic department in departments)
                {
                    dgvDepartment.Rows.Add(
                        Convert.ToString(department.Department),
                        Convert.ToString(department.EmployeeCount),
                        Convert.ToString(department.TotalTasks),
                        Convert.ToString(department.CompletedTasks),
                        Convert.ToString(department.TotalPoints));
                }

                int employeeId = AppSession.EmployeeId;
                if (employeeId > 0)
                {
                    List<dynamic> months = reportService.GetMonthlyTrend(employeeId, 12);
                    foreach (dynamic month in months)
                    {
                        dgvMonthly.Rows.Add(
                            Convert.ToString(month.Month),
                            FormatNumber(month.AvgPerformance),
                            FormatNumber(month.TotalWorkHours));
                    }

                    var perfService = new PerformanceService(DatabaseService.ConnectionString);
                    dynamic rankSummary = perfService.GetEmployeeRankSummary(employeeId);
                    lblRankSummary.Text = string.Format(
                        "Career: {0} ({1} pts) | Military: {2} | Animal: {3} ({4}%) | Medals: {5}",
                        rankSummary.CareerRank, rankSummary.CareerPoints, rankSummary.MilitaryRank,
                        rankSummary.AnimalRank, FormatNumber(rankSummary.LatestScore), rankSummary.MedalCount);

                    var achService = new AchievementService(DatabaseService.ConnectionString);
                    List<dynamic> achievements = achService.GetEmployeeAchievements(employeeId);
                    foreach (dynamic ach in achievements)
                    {
                        dgvAchievements.Rows.Add(
                            Convert.ToString(ach.AchievementName),
                            Convert.ToString(ach.BadgeType),
                            Convert.ToString(ach.EarlyCompletionPercent) + "%",
                            Convert.ToString(ach.EarnedAt));
                    }
                }

                lblStatus.ForeColor = Color.Black;
                lblStatus.Text = string.Format(
                    "Employees: {0} | Departments: {1} | Monthly rows: {2}",
                    employees.Count, departments.Count, dgvMonthly.Rows.Count);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Could not load reports: " + ex.Message;
            }
        }

        private static string FormatNumber(object value)
        {
            if (value == null)
                return "0";

            double number;
            if (double.TryParse(Convert.ToString(value), out number))
                return number.ToString("0.##");

            return Convert.ToString(value);
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            LoadReports();
        }
    }
}
