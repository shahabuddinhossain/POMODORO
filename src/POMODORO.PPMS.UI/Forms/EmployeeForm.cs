using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class EmployeeForm : Form
    {
        private TextBox txtEmployeeCode;
        private TextBox txtFirstName;
        private TextBox txtLastName;
        private TextBox txtEmail;
        private TextBox txtMobile;
        private TextBox txtDesignation;
        private ComboBox cboDepartment;
        private ComboBox cboRole;
        private TextBox txtUsername;
        private TextBox txtPassword;
        private TextBox txtConfirmPassword;
        private Label lblStatus;

        private class ComboItem
        {
            public int Id { get; set; }
            public string Name { get; set; }

            public override string ToString()
            {
                return Name;
            }
        }

        public EmployeeForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Add Employee";
            this.Size = new Size(560, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            int y = 20;
            int labelX = 25;
            int inputX = 180;
            int inputW = 330;

            Label lblTitle = new Label();
            lblTitle.Text = "New Employee + Login Account";
            lblTitle.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            lblTitle.Location = new Point(25, y);
            lblTitle.Size = new Size(480, 28);
            y += 40;

            AddLabelInput("Employee Code *:", ref txtEmployeeCode, ref y, labelX, inputX, inputW);
            AddLabelInput("First Name *:", ref txtFirstName, ref y, labelX, inputX, inputW);
            AddLabelInput("Last Name:", ref txtLastName, ref y, labelX, inputX, inputW);
            AddLabelInput("Email:", ref txtEmail, ref y, labelX, inputX, inputW);
            AddLabelInput("Mobile:", ref txtMobile, ref y, labelX, inputX, inputW);
            AddLabelInput("Designation:", ref txtDesignation, ref y, labelX, inputX, inputW);

            cboDepartment = AddCombo("Department:", ref y, labelX, inputX, inputW);
            cboRole = AddCombo("Role:", ref y, labelX, inputX, inputW);

            AddLabelInput("Username *:", ref txtUsername, ref y, labelX, inputX, inputW);
            AddLabelInput("Password *:", ref txtPassword, ref y, labelX, inputX, inputW, true);
            AddLabelInput("Confirm Password *:", ref txtConfirmPassword, ref y, labelX, inputX, inputW, true);

            lblStatus = new Label();
            lblStatus.Text = "";
            lblStatus.Location = new Point(25, y + 5);
            lblStatus.Size = new Size(480, 35);
            lblStatus.ForeColor = Color.Red;

            Button btnSave = new Button();
            btnSave.Text = "Save Employee";
            btnSave.Location = new Point(180, y + 45);
            btnSave.Size = new Size(140, 35);
            btnSave.Click += new EventHandler(BtnSave_Click);

            Button btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Location = new Point(330, y + 45);
            btnCancel.Size = new Size(120, 35);
            btnCancel.DialogResult = DialogResult.Cancel;

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnSave);
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnSave;
            this.CancelButton = btnCancel;

            LoadLookups();
            SuggestEmployeeCode();
        }

        private TextBox AddLabelInput(string labelText, ref TextBox textBox, ref int y, int labelX, int inputX, int inputW)
        {
            return AddLabelInput(labelText, ref textBox, ref y, labelX, inputX, inputW, false);
        }

        private TextBox AddLabelInput(string labelText, ref TextBox textBox, ref int y, int labelX, int inputX, int inputW, bool password)
        {
            Label lbl = new Label();
            lbl.Text = labelText;
            lbl.Location = new Point(labelX, y);
            lbl.Size = new Size(150, 23);

            textBox = new TextBox();
            textBox.Location = new Point(inputX, y);
            textBox.Size = new Size(inputW, 23);
            if (password)
                textBox.UseSystemPasswordChar = true;

            this.Controls.Add(lbl);
            this.Controls.Add(textBox);
            y += 31;
            return textBox;
        }

        private ComboBox AddCombo(string labelText, ref int y, int labelX, int inputX, int inputW)
        {
            Label lbl = new Label();
            lbl.Text = labelText;
            lbl.Location = new Point(labelX, y);
            lbl.Size = new Size(150, 23);

            ComboBox combo = new ComboBox();
            combo.Location = new Point(inputX, y);
            combo.Size = new Size(inputW, 23);
            combo.DropDownStyle = ComboBoxStyle.DropDownList;

            this.Controls.Add(lbl);
            this.Controls.Add(combo);
            y += 31;
            return combo;
        }

        private void LoadLookups()
        {
            try
            {
                var employeeService = new EmployeeService(DatabaseService.ConnectionString);
                foreach (dynamic department in employeeService.GetDepartments())
                {
                    cboDepartment.Items.Add(new ComboItem
                    {
                        Id = (int)department.Id,
                        Name = Convert.ToString(department.Name)
                    });
                }

                if (cboDepartment.Items.Count > 0)
                    cboDepartment.SelectedIndex = 0;

                var userService = new UserService(DatabaseService.ConnectionString);
                foreach (dynamic role in userService.GetRoles())
                {
                    cboRole.Items.Add(new ComboItem
                    {
                        Id = (int)role.Id,
                        Name = Convert.ToString(role.Name)
                    });
                }

                for (int i = 0; i < cboRole.Items.Count; i++)
                {
                    if (string.Equals(((ComboItem)cboRole.Items[i]).Name, "Employee", StringComparison.OrdinalIgnoreCase))
                    {
                        cboRole.SelectedIndex = i;
                        break;
                    }
                }

                if (cboRole.SelectedIndex < 0 && cboRole.Items.Count > 0)
                    cboRole.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Could not load departments or roles: " + ex.Message;
            }
        }

        private void SuggestEmployeeCode()
        {
            try
            {
                var employeeService = new EmployeeService(DatabaseService.ConnectionString);
                int count = employeeService.GetAllEmployees().Count + 1;
                txtEmployeeCode.Text = string.Format("EMP{0:000}", count);
            }
            catch
            {
                txtEmployeeCode.Text = "EMP001";
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            lblStatus.Text = string.Empty;

            string employeeCode = txtEmployeeCode.Text.Trim();
            string firstName = txtFirstName.Text.Trim();
            string lastName = txtLastName.Text.Trim();
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;
            string confirm = txtConfirmPassword.Text;

            if (string.IsNullOrEmpty(employeeCode) || string.IsNullOrEmpty(firstName))
            {
                ShowError("Employee code and first name are required.");
                return;
            }

            if (string.IsNullOrEmpty(username))
            {
                ShowError("A login username is required for the employee.");
                return;
            }

            if (password.Length < 6)
            {
                ShowError("Password must be at least 6 characters long.");
                return;
            }

            if (password != confirm)
            {
                ShowError("Password and confirmation do not match.");
                return;
            }

            if (cboRole.SelectedItem == null)
            {
                ShowError("Please select a role.");
                return;
            }

            var userService = new UserService(DatabaseService.ConnectionString);

            if (!userService.IsUsernameAvailable(username))
            {
                ShowError("That username is already taken. Choose another one.");
                txtUsername.Focus();
                return;
            }

            int? departmentId = null;
            if (cboDepartment.SelectedItem != null)
                departmentId = ((ComboItem)cboDepartment.SelectedItem).Id;

            string roleName = ((ComboItem)cboRole.SelectedItem).Name;

            try
            {
                var employeeService = new EmployeeService(DatabaseService.ConnectionString);

                int employeeId = employeeService.CreateEmployee(
                    employeeCode,
                    firstName,
                    lastName,
                    txtEmail.Text.Trim(),
                    txtMobile.Text.Trim(),
                    departmentId,
                    txtDesignation.Text.Trim(),
                    DateTime.Now,
                    string.Empty);

                userService.CreateUser(employeeId, username, password, roleName);

                MessageBox.Show(
                    string.Format("Employee '{0} {1}' created.\nLogin username: {2}", firstName, lastName, username),
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                ShowError("Could not create the employee: " + ex.Message);
            }
        }

        private void ShowError(string message)
        {
            lblStatus.ForeColor = Color.Red;
            lblStatus.Text = message;
        }
    }
}
