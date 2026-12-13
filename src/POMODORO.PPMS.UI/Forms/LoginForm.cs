using System;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class LoginForm : Form
    {
        private TextBox txtUsername;
        private TextBox txtPassword;
        private Button btnLogin;
        private Button btnSetAdmin;
        private Label lblStatus;
        private Label lblCompany;
        private bool _databaseReady;

        public string LoggedInUsername { get; private set; }
        public string LoggedInRole { get; private set; }

        public LoginForm()
        {
            LoggedInUsername = string.Empty;
            LoggedInRole = string.Empty;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "POMODORO PPMS - Login";
            this.Size = new Size(440, 355);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = AppTheme.PageBg;
            try { this.Icon = CompanyLogoHelper.GetApplicationOrCompanyIcon(); } catch { }

            Panel pnlTop = new Panel();
            pnlTop.Location = new Point(0, 0);
            pnlTop.Size = new Size(440, 72);
            pnlTop.BackColor = AppTheme.HeaderDark;

            Label lblTitle = new Label();
            lblTitle.Text = "POMODORO PPMS";
            lblTitle.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(20, 10);
            lblTitle.Size = new Size(400, 30);
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;

            lblCompany = new Label();
            lblCompany.Text = "Productivity & Performance Workspace";
            lblCompany.Location = new Point(20, 42);
            lblCompany.Size = new Size(400, 22);
            lblCompany.TextAlign = ContentAlignment.MiddleCenter;
            lblCompany.ForeColor = Color.FromArgb(147, 197, 253);
            lblCompany.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            pnlTop.Controls.Add(lblTitle);
            pnlTop.Controls.Add(lblCompany);

            Label lblUsername = new Label();
            lblUsername.Text = "Username:";
            lblUsername.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblUsername.ForeColor = AppTheme.SlateText;
            lblUsername.Location = new Point(45, 96);
            lblUsername.Size = new Size(100, 23);

            txtUsername = new TextBox();
            txtUsername.Location = new Point(150, 93);
            txtUsername.Size = new Size(225, 24);
            txtUsername.Font = new Font("Segoe UI", 10f);

            Label lblPassword = new Label();
            lblPassword.Text = "Password:";
            lblPassword.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblPassword.ForeColor = AppTheme.SlateText;
            lblPassword.Location = new Point(45, 138);
            lblPassword.Size = new Size(100, 23);

            txtPassword = new TextBox();
            txtPassword.Location = new Point(150, 135);
            txtPassword.Size = new Size(225, 24);
            txtPassword.Font = new Font("Segoe UI", 10f);
            txtPassword.UseSystemPasswordChar = true;

            btnLogin = new Button();
            btnLogin.Text = "Login";
            btnLogin.Location = new Point(150, 180);
            btnLogin.Size = new Size(105, 34);
            AppTheme.StyleButton(btnLogin, AppTheme.PrimaryBlue, Color.White);
            btnLogin.Click += new EventHandler(BtnLogin_Click);

            btnSetAdmin = new Button();
            btnSetAdmin.Text = "SET ADMIN";
            btnSetAdmin.Location = new Point(265, 180);
            btnSetAdmin.Size = new Size(110, 34);
            AppTheme.StyleButton(btnSetAdmin, AppTheme.EmeraldGreen, Color.White);
            btnSetAdmin.Visible = false;
            btnSetAdmin.Click += new EventHandler(BtnSetAdmin_Click);

            lblStatus = new Label();
            lblStatus.Text = "";
            lblStatus.Location = new Point(35, 228);
            lblStatus.Size = new Size(365, 70);
            lblStatus.ForeColor = AppTheme.CoralRed;

            this.Controls.Add(pnlTop);
            this.Controls.Add(lblUsername);
            this.Controls.Add(txtUsername);
            this.Controls.Add(lblPassword);
            this.Controls.Add(txtPassword);
            this.Controls.Add(btnLogin);
            this.Controls.Add(btnSetAdmin);
            this.Controls.Add(lblStatus);

            this.AcceptButton = btnLogin;
            this.Shown += new EventHandler(LoginForm_Shown);
        }

        private void LoginForm_Shown(object sender, EventArgs e)
        {
            PrepareDatabase();
        }

        private void PrepareDatabase()
        {
            try
            {
                DatabaseService.Initialize();
                _databaseReady = true;
            }
            catch (Exception ex)
            {
                _databaseReady = false;
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Database could not be prepared: " + ex.Message;
                btnLogin.Enabled = false;
                return;
            }

            try
            {
                dynamic company = DbHelper.QueryFirstOrDefault(
                    DatabaseService.ConnectionString,
                    "SELECT Value FROM Configuration WHERE Key = 'CompanyName'");

                if (company != null && !string.IsNullOrEmpty(Convert.ToString(company.Value)))
                    lblCompany.Text = Convert.ToString(company.Value);
            }
            catch { }

            RefreshAdminState();
        }

        private void RefreshAdminState()
        {
            bool adminExists = false;

            try
            {
                adminExists = DatabaseService.AdminExists();
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Database check failed: " + ex.Message;
                return;
            }

            btnLogin.Enabled = true;
            btnSetAdmin.Visible = !adminExists;

            if (adminExists)
            {
                txtUsername.Focus();
            }
            else
            {
                lblStatus.ForeColor = Color.DarkOrange;
                lblStatus.Text = "No administrator account exists yet. Click SET ADMIN to register the company and first administrator.";
            }
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            lblStatus.Text = string.Empty;
            lblStatus.ForeColor = Color.Red;

            if (!_databaseReady)
            {
                PrepareDatabase();
                if (!_databaseReady)
                {
                    lblStatus.Text = "Database is not available. Cannot sign in.";
                    return;
                }
            }

            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                lblStatus.Text = "Please enter both username and password.";
                return;
            }

            try
            {
                var authService = new AuthService(DatabaseService.ConnectionString);
                bool isValid = authService.ValidateUser(username, password);

                if (isValid)
                {
                    var userService = new UserService(DatabaseService.ConnectionString);
                    dynamic user = userService.GetUserByUsername(username);

                    if (user == null)
                    {
                        lblStatus.Text = "The account record could not be loaded.";
                        return;
                    }

                    AppSession.SignIn(
                        (int)user.Id,
                        (int)user.EmployeeId,
                        Convert.ToString(user.Username),
                        Convert.ToString(user.RoleName));

                    LoggedInUsername = Convert.ToString(user.Username);
                    LoggedInRole = Convert.ToString(user.RoleName);

                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    lblStatus.Text = "Invalid username or password.";
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Login failed: " + ex.Message;
            }
        }

        private void BtnSetAdmin_Click(object sender, EventArgs e)
        {
            using (var adminForm = new AdminSetupForm())
            {
                DialogResult result = adminForm.ShowDialog(this);

                if (result == DialogResult.OK)
                {
                    lblStatus.ForeColor = Color.Green;
                    lblStatus.Text = "Administrator created successfully. Please sign in with the new credentials.";
                    txtPassword.Clear();
                    txtUsername.Clear();
                    RefreshAdminState();
                    txtUsername.Focus();
                }
            }
        }
    }
}
