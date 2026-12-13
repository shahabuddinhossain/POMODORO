using System;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class AdminSetupForm : Form
    {
        private TextBox txtCompanyName;
        private TextBox txtAdminName;
        private TextBox txtUsername;
        private TextBox txtDesignation;
        private TextBox txtMobile;
        private TextBox txtEmail;
        private TextBox txtPassword;
        private TextBox txtConfirmPassword;

        public AdminSetupForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "SET ADMIN - Company Registration";
            this.Size = new Size(520, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            int y = 20;
            int labelX = 30;
            int inputX = 190;
            int inputW = 280;

            Label lblTitle = new Label();
            lblTitle.Text = "Admin First-Time Setup";
            lblTitle.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            lblTitle.Location = new Point(160, y);
            lblTitle.Size = new Size(240, 30);
            y += 45;

            AddLabelInput("Company Name *:", ref txtCompanyName, ref y, labelX, inputX, inputW);
            AddLabelInput("Admin Name *:", ref txtAdminName, ref y, labelX, inputX, inputW);
            AddLabelInput("Login Username *:", ref txtUsername, ref y, labelX, inputX, inputW);
            AddLabelInput("Designation:", ref txtDesignation, ref y, labelX, inputX, inputW);
            AddLabelInput("Mobile:", ref txtMobile, ref y, labelX, inputX, inputW);
            AddLabelInput("Email:", ref txtEmail, ref y, labelX, inputX, inputW);
            AddLabelInput("Password *:", ref txtPassword, ref y, labelX, inputX, inputW, true);
            AddLabelInput("Confirm Password *:", ref txtConfirmPassword, ref y, labelX, inputX, inputW, true);

            Button btnSave = new Button();
            btnSave.Text = "Save Admin";
            btnSave.Location = new Point(190, y + 10);
            btnSave.Size = new Size(120, 35);
            btnSave.Click += new EventHandler(BtnSave_Click);

            Button btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Location = new Point(320, y + 10);
            btnCancel.Size = new Size(120, 35);
            btnCancel.DialogResult = DialogResult.Cancel;

            this.Controls.Add(lblTitle);
            this.Controls.Add(btnSave);
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnSave;
            this.CancelButton = btnCancel;
        }

        private void AddLabelInput(string labelText, ref TextBox textBox, ref int y, int labelX, int inputX, int inputW)
        {
            AddLabelInput(labelText, ref textBox, ref y, labelX, inputX, inputW, false);
        }

        private void AddLabelInput(string labelText, ref TextBox textBox, ref int y, int labelX, int inputX, int inputW, bool password)
        {
            Label lbl = new Label();
            lbl.Text = labelText;
            lbl.Location = new Point(labelX, y);
            lbl.Size = new Size(155, 23);

            textBox = new TextBox();
            textBox.Location = new Point(inputX, y);
            textBox.Size = new Size(inputW, 23);
            if (password)
                textBox.UseSystemPasswordChar = true;

            this.Controls.Add(lbl);
            this.Controls.Add(textBox);
            y += 33;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            string companyName = txtCompanyName.Text.Trim();
            string adminName = txtAdminName.Text.Trim();
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;
            string confirm = txtConfirmPassword.Text;

            if (string.IsNullOrEmpty(companyName) || string.IsNullOrEmpty(adminName) || string.IsNullOrEmpty(username))
            {
                ShowWarning("Company name, admin name and login username are required.");
                return;
            }

            if (password.Length < 6)
            {
                ShowWarning("Password must be at least 6 characters long.");
                return;
            }

            if (password != confirm)
            {
                ShowWarning("Password and confirmation do not match.");
                return;
            }

            try
            {
                DatabaseService.CreateAdministrator(
                    companyName,
                    adminName,
                    username,
                    txtDesignation.Text.Trim(),
                    txtMobile.Text.Trim(),
                    txtEmail.Text.Trim(),
                    password);

                MessageBox.Show(
                    string.Format("Administrator '{0}' created successfully.\n\nYou can now sign in with this username and password.", username),
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not create the administrator.\n\n" + ex.Message,
                    "Setup Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowWarning(string message)
        {
            MessageBox.Show(message, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
