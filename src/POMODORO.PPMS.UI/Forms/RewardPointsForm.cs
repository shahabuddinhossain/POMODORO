using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class RewardPointsForm : Form
    {
        private ComboBox cboEmployee;
        private NumericUpDown numPoints;
        private TextBox txtReason;
        private TextBox txtMasterPassword;
        private Button btnApply;
        private DataGridView dgvHistory;
        private Label lblStatus;

        public RewardPointsForm()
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
            this.Text = "Reward Points Adjustment (Admin Only)";
            this.Size = new Size(820, 560);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblTitle = new Label();
            lblTitle.Text = "Admin-Controlled Reward Points (Designation Only; Excluded from Performance)";
            lblTitle.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.Size = new Size(760, 26);

            Label lblEmp = new Label { Text = "Employee:", Location = new Point(20, 56), Size = new Size(110, 22) };
            cboEmployee = new ComboBox { Location = new Point(135, 53), Size = new Size(320, 23), DropDownStyle = ComboBoxStyle.DropDownList };

            Label lblPts = new Label { Text = "Points (+/-):", Location = new Point(475, 56), Size = new Size(85, 22) };
            numPoints = new NumericUpDown { Location = new Point(565, 53), Size = new Size(100, 23), Minimum = -10000, Maximum = 100000, Value = 50 };

            Label lblReason = new Label { Text = "Reason *:", Location = new Point(20, 92), Size = new Size(110, 22) };
            txtReason = new TextBox { Location = new Point(135, 89), Size = new Size(645, 23) };

            Label lblMaster = new Label { Text = "Master Password:", Location = new Point(20, 128), Size = new Size(110, 22) };
            txtMasterPassword = new TextBox { Location = new Point(135, 125), Size = new Size(260, 23), UseSystemPasswordChar = true };

            Label lblMasterHint = new Label { Text = "(Required when Master Password is configured)", ForeColor = Color.Gray, Location = new Point(405, 128), Size = new Size(260, 22) };

            btnApply = new Button();
            btnApply.Text = "Apply Reward";
            btnApply.Location = new Point(650, 122);
            btnApply.Size = new Size(130, 32);
            btnApply.BackColor = Color.LightGreen;
            btnApply.Click += new EventHandler(BtnApply_Click);

            dgvHistory = new DataGridView();
            dgvHistory.Location = new Point(20, 170);
            dgvHistory.Size = new Size(760, 295);
            dgvHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvHistory.ReadOnly = true;
            dgvHistory.AllowUserToAddRows = false;
            dgvHistory.AllowUserToDeleteRows = false;
            dgvHistory.RowHeadersVisible = false;
            dgvHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvHistory.Columns.Add("EmployeeCode", "Code");
            dgvHistory.Columns.Add("EmployeeName", "Employee");
            dgvHistory.Columns.Add("Points", "Points");
            dgvHistory.Columns.Add("Reason", "Reason");
            dgvHistory.Columns.Add("AdjustedBy", "By");
            dgvHistory.Columns.Add("CreatedAt", "Timestamp");

            lblStatus = new Label { Text = "Ready", Location = new Point(20, 480), Size = new Size(640, 23) };

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(680, 476);
            btnClose.Size = new Size(100, 30);
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblEmp);
            this.Controls.Add(cboEmployee);
            this.Controls.Add(lblPts);
            this.Controls.Add(numPoints);
            this.Controls.Add(lblReason);
            this.Controls.Add(txtReason);
            this.Controls.Add(lblMaster);
            this.Controls.Add(txtMasterPassword);
            this.Controls.Add(lblMasterHint);
            this.Controls.Add(btnApply);
            this.Controls.Add(dgvHistory);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnClose);

            LoadEmployees();
            LoadHistory();
        }

        private void LoadEmployees()
        {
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
        }

        private void LoadHistory()
        {
            dgvHistory.Rows.Clear();
            try
            {
                List<dynamic> rows = Service.GetRewardAdjustmentHistory(AppSession.UserId, 100);
                foreach (dynamic r in rows)
                {
                    dgvHistory.Rows.Add(
                        Convert.ToString(r.EmployeeCode),
                        Convert.ToString(r.EmployeeName),
                        Convert.ToString(r.Points),
                        Convert.ToString(r.Reason),
                        Convert.ToString(r.AdjustedBy),
                        Convert.ToString(r.CreatedAt));
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnApply_Click(object sender, EventArgs e)
        {
            ComboItem emp = cboEmployee.SelectedItem as ComboItem;
            if (emp == null)
                return;

            try
            {
                Service.AdjustRewardPoints(
                    emp.Id, (int)numPoints.Value, txtReason.Text, txtMasterPassword.Text,
                    AppSession.UserId, DatabaseService.DataDirectory);

                txtReason.Clear();
                txtMasterPassword.Clear();
                LoadHistory();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Reward points recorded in PointLedger and AuditLog.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }
    }
}
