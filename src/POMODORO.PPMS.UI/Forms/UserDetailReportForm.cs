using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class UserDetailReportForm : Form
    {
        private readonly int _employeeId;
        private Label lblHeader;
        private Label lblRanks;
        private DataGridView dgvMatrix;

        public UserDetailReportForm(int employeeId)
        {
            _employeeId = employeeId;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "User Task & File Breakdown Report";
            this.Size = new Size(880, 520);
            this.StartPosition = FormStartPosition.CenterParent;

            lblHeader = new Label();
            lblHeader.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblHeader.Location = new Point(20, 15);
            lblHeader.Size = new Size(825, 45);

            lblRanks = new Label();
            lblRanks.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            lblRanks.ForeColor = Color.DarkGreen;
            lblRanks.Location = new Point(20, 62);
            lblRanks.Size = new Size(825, 25);

            dgvMatrix = new DataGridView();
            dgvMatrix.Location = new Point(20, 96);
            dgvMatrix.Size = new Size(825, 330);
            dgvMatrix.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvMatrix.ReadOnly = true;
            dgvMatrix.AllowUserToAddRows = false;
            dgvMatrix.AllowUserToDeleteRows = false;
            dgvMatrix.RowHeadersVisible = false;
            dgvMatrix.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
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

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(745, 438);
            btnClose.Size = new Size(100, 32);
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(lblHeader);
            this.Controls.Add(lblRanks);
            this.Controls.Add(dgvMatrix);
            this.Controls.Add(btnClose);

            LoadDetails();
        }

        private void LoadDetails()
        {
            try
            {
                var reportSvc = new ReportService(DatabaseService.ConnectionString);
                dynamic hdr = reportSvc.GetEmployeeDetailHeader(_employeeId);
                if (hdr != null)
                {
                    lblHeader.Text = string.Format(
                        "{0} ({1}) | Designation: {2} | Dept: {3}\nTotal Files: {4} | Email: {5} | Mobile: {6}",
                        hdr.FullName, hdr.EmployeeCode, hdr.Designation, hdr.DepartmentName,
                        hdr.TotalFiles, hdr.Email, hdr.Mobile);
                }

                var perfSvc = new PerformanceService(DatabaseService.ConnectionString);
                dynamic rank = perfSvc.GetEmployeeRankSummary(_employeeId);
                lblRanks.Text = string.Format(
                    "Career Rank: {0} ({1} pts) | File Points: {2} | Reward Points: {3} | Military: {4} | Animal: {5} | Medals: {6}",
                    rank.CareerRank, rank.CareerPoints, rank.FilePoints, rank.RewardPoints,
                    rank.MilitaryRank, rank.AnimalRank, rank.MedalCount);

                dgvMatrix.Rows.Clear();
                List<dynamic> rows = reportSvc.GetEmployeeTaskBreakdownMatrix(_employeeId);
                foreach (dynamic r in rows)
                {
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
                        Convert.ToString(r.TotalCompletionMinutes));
                }
            }
            catch (Exception ex)
            {
                lblHeader.Text = "Could not load user report: " + ex.Message;
            }
        }
    }
}
