using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class UserListForm : Form
    {
        private DataGridView dgvUsers;
        private Label lblStatus;
        private Button btnAdd;
        private Button btnRefresh;

        public UserListForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "User Management - Employees";
            this.Size = new Size(1000, 600);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblTitle = new Label();
            lblTitle.Text = "USER LIST - Name, Designation, Department, Performance, Points";
            lblTitle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.Size = new Size(940, 30);

            dgvUsers = new DataGridView();
            dgvUsers.Location = new Point(20, 55);
            dgvUsers.Size = new Size(940, 430);
            dgvUsers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvUsers.ReadOnly = true;
            dgvUsers.AllowUserToAddRows = false;
            dgvUsers.AllowUserToDeleteRows = false;
            dgvUsers.AllowUserToResizeRows = false;
            dgvUsers.MultiSelect = false;
            dgvUsers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvUsers.RowHeadersVisible = false;

            dgvUsers.Columns.Add("Id", "ID");
            dgvUsers.Columns.Add("EmployeeCode", "Employee Code");
            dgvUsers.Columns.Add("Name", "Name");
            dgvUsers.Columns.Add("Department", "Department");
            dgvUsers.Columns.Add("Designation", "Designation");
            dgvUsers.Columns.Add("Emoji", "Emoji");
            dgvUsers.Columns.Add("TotalTasks", "Tasks");
            dgvUsers.Columns.Add("CompletedTasks", "Completed");
            dgvUsers.Columns.Add("TotalPoints", "Points");
            dgvUsers.Columns["Emoji"].Visible = false;
            dgvUsers.CellDoubleClick += new DataGridViewCellEventHandler(DgvUsers_CellDoubleClick);

            btnAdd = new Button();
            btnAdd.Text = "Add Employee";
            btnAdd.Location = new Point(20, 500);
            btnAdd.Size = new Size(120, 32);
            btnAdd.BackColor = Color.LightGreen;
            btnAdd.Click += new EventHandler(BtnAdd_Click);

            btnRefresh = new Button();
            btnRefresh.Text = "Refresh";
            btnRefresh.Location = new Point(150, 500);
            btnRefresh.Size = new Size(100, 32);
            btnRefresh.Click += new EventHandler(BtnRefresh_Click);

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(860, 500);
            btnClose.Size = new Size(100, 32);
            btnClose.DialogResult = DialogResult.Cancel;

            lblStatus = new Label();
            lblStatus.Text = "Loading...";
            lblStatus.Location = new Point(20, 540);
            lblStatus.Size = new Size(940, 23);

            this.Controls.Add(lblTitle);
            this.Controls.Add(dgvUsers);
            this.Controls.Add(btnAdd);
            this.Controls.Add(btnRefresh);
            this.Controls.Add(btnClose);
            this.Controls.Add(lblStatus);

            LoadUsers();
        }

        private void LoadUsers()
        {
            dgvUsers.Rows.Clear();

            try
            {
                var employeeService = new EmployeeService(DatabaseService.ConnectionString);
                List<dynamic> employees = employeeService.GetEmployeeOverview();

                foreach (dynamic employee in employees)
                {
                    dgvUsers.Rows.Add(
                        Convert.ToString(employee.Id),
                        Convert.ToString(employee.EmployeeCode),
                        Convert.ToString(employee.Name),
                        Convert.ToString(employee.Department),
                        Convert.ToString(employee.Designation),
                        Convert.ToString(employee.Emoji),
                        Convert.ToString(employee.TotalTasks),
                        Convert.ToString(employee.CompletedTasks),
                        Convert.ToString(employee.TotalPoints));
                }

                lblStatus.ForeColor = Color.Black;
                lblStatus.Text = string.Format("Total employees: {0}", employees.Count);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Could not load employees: " + ex.Message;
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (!AppSession.IsAdministrator)
            {
                MessageBox.Show("Only an administrator can add employees.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var form = new EmployeeForm())
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                    LoadUsers();
            }
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            LoadUsers();
        }

        private void DgvUsers_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            int empId;
            if (int.TryParse(Convert.ToString(dgvUsers.Rows[e.RowIndex].Cells["Id"].Value), out empId) && empId > 0)
            {
                using (var form = new UserDetailReportForm(empId))
                {
                    form.ShowDialog(this);
                }
            }
        }
    }
}
