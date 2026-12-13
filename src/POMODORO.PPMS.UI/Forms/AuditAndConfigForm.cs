using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class AuditAndConfigForm : Form
    {
        private TabControl tabControl;
        private DataGridView dgvConfig;
        private TextBox txtConfigKey;
        private TextBox txtConfigValue;
        private Button btnSaveConfig;

        private TextBox txtActionFilter;
        private Button btnFilterAudit;
        private DataGridView dgvAudit;
        private DataGridView dgvMasterLog;
        private Label lblStatus;

        public AuditAndConfigForm(int initialTabIndex)
        {
            InitializeComponent();
            if (initialTabIndex >= 0 && initialTabIndex < tabControl.TabPages.Count)
                tabControl.SelectedIndex = initialTabIndex;
        }

        private AdminService Service
        {
            get { return new AdminService(DatabaseService.ConnectionString); }
        }

        private void InitializeComponent()
        {
            this.Text = "System Configuration & Immutable Audit Logs";
            this.Size = new Size(980, 620);
            this.StartPosition = FormStartPosition.CenterParent;

            tabControl = new TabControl();
            tabControl.Location = new Point(15, 12);
            tabControl.Size = new Size(935, 515);

            TabPage tabConfig = new TabPage("System Configuration");
            TabPage tabAudit = new TabPage("Audit Log Viewer");
            TabPage tabMaster = new TabPage("Master Password Log");

            dgvConfig = CreateGrid();
            dgvConfig.Location = new Point(10, 10);
            dgvConfig.Size = new Size(905, 395);
            dgvConfig.Dock = DockStyle.None;
            dgvConfig.Columns.Add("Key", "Key");
            dgvConfig.Columns.Add("Value", "Value");
            dgvConfig.Columns.Add("Description", "Description");
            dgvConfig.Columns.Add("UpdatedAt", "Updated");
            dgvConfig.SelectionChanged += new EventHandler(DgvConfig_SelectionChanged);

            Label lblKey = new Label { Text = "Key:", Location = new Point(10, 422), Size = new Size(40, 22) };
            txtConfigKey = new TextBox { Location = new Point(55, 419), Size = new Size(250, 23), ReadOnly = true };
            Label lblVal = new Label { Text = "Value:", Location = new Point(320, 422), Size = new Size(45, 22) };
            txtConfigValue = new TextBox { Location = new Point(370, 419), Size = new Size(360, 23) };
            btnSaveConfig = new Button { Text = "Update Setting", Location = new Point(745, 416), Size = new Size(170, 30), BackColor = Color.LightGreen };
            btnSaveConfig.Click += new EventHandler(BtnSaveConfig_Click);

            tabConfig.Controls.Add(dgvConfig);
            tabConfig.Controls.Add(lblKey);
            tabConfig.Controls.Add(txtConfigKey);
            tabConfig.Controls.Add(lblVal);
            tabConfig.Controls.Add(txtConfigValue);
            tabConfig.Controls.Add(btnSaveConfig);

            Label lblFilter = new Label { Text = "Action Filter:", Location = new Point(10, 14), Size = new Size(85, 22) };
            txtActionFilter = new TextBox { Location = new Point(100, 11), Size = new Size(240, 23) };
            btnFilterAudit = new Button { Text = "Refresh / Filter", Location = new Point(350, 9), Size = new Size(130, 27) };
            btnFilterAudit.Click += new EventHandler(BtnFilterAudit_Click);

            dgvAudit = CreateGrid();
            dgvAudit.Dock = DockStyle.None;
            dgvAudit.Location = new Point(10, 44);
            dgvAudit.Size = new Size(905, 430);
            dgvAudit.Columns.Add("Id", "ID");
            dgvAudit.Columns.Add("CreatedAt", "Timestamp");
            dgvAudit.Columns.Add("Username", "User");
            dgvAudit.Columns.Add("Action", "Action");
            dgvAudit.Columns.Add("Entity", "Entity");
            dgvAudit.Columns.Add("OldValues", "Old Values");
            dgvAudit.Columns.Add("NewValues", "New Values");
            dgvAudit.Columns.Add("Machine", "Machine");
            dgvAudit.Columns["Id"].FillWeight = 25;

            tabAudit.Controls.Add(lblFilter);
            tabAudit.Controls.Add(txtActionFilter);
            tabAudit.Controls.Add(btnFilterAudit);
            tabAudit.Controls.Add(dgvAudit);

            dgvMasterLog = CreateGrid();
            dgvMasterLog.Columns.Add("Id", "ID");
            dgvMasterLog.Columns.Add("CreatedAt", "Timestamp");
            dgvMasterLog.Columns.Add("Username", "User");
            dgvMasterLog.Columns.Add("Action", "Action");
            dgvMasterLog.Columns.Add("Entity", "Entity");
            dgvMasterLog.Columns.Add("Reason", "Reason");
            dgvMasterLog.Columns.Add("Machine", "Machine");
            dgvMasterLog.Columns["Id"].FillWeight = 25;
            tabMaster.Controls.Add(dgvMasterLog);

            tabControl.TabPages.Add(tabConfig);
            tabControl.TabPages.Add(tabAudit);
            tabControl.TabPages.Add(tabMaster);

            lblStatus = new Label { Text = "Ready", Location = new Point(15, 540), Size = new Size(810, 23) };

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(850, 536);
            btnClose.Size = new Size(100, 30);
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(tabControl);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnClose);

            LoadAllTabs();
        }

        private static DataGridView CreateGrid()
        {
            var grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            return grid;
        }

        private void LoadAllTabs()
        {
            LoadConfiguration();
            LoadAuditLogs();
            LoadMasterLogs();
        }

        private void LoadConfiguration()
        {
            dgvConfig.Rows.Clear();
            try
            {
                List<dynamic> rows = Service.GetAllConfiguration(AppSession.UserId);
                foreach (dynamic r in rows)
                {
                    dgvConfig.Rows.Add(
                        Convert.ToString(r.Key),
                        Convert.ToString(r.Value),
                        Convert.ToString(r.Description),
                        Convert.ToString(r.UpdatedAt));
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void LoadAuditLogs()
        {
            dgvAudit.Rows.Clear();
            try
            {
                List<dynamic> rows = Service.GetAuditLogs(AppSession.UserId, txtActionFilter.Text, 250);
                foreach (dynamic r in rows)
                {
                    dgvAudit.Rows.Add(
                        Convert.ToString(r.Id),
                        Convert.ToString(r.CreatedAt),
                        Convert.ToString(r.Username),
                        Convert.ToString(r.Action),
                        Convert.ToString(r.Entity),
                        Convert.ToString(r.OldValues),
                        Convert.ToString(r.NewValues),
                        Convert.ToString(r.Machine));
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void LoadMasterLogs()
        {
            dgvMasterLog.Rows.Clear();
            try
            {
                List<dynamic> rows = Service.GetMasterPasswordLogs(AppSession.UserId, 250);
                foreach (dynamic r in rows)
                {
                    dgvMasterLog.Rows.Add(
                        Convert.ToString(r.Id),
                        Convert.ToString(r.CreatedAt),
                        Convert.ToString(r.Username),
                        Convert.ToString(r.Action),
                        Convert.ToString(r.Entity),
                        Convert.ToString(r.Reason),
                        Convert.ToString(r.Machine));
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void DgvConfig_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvConfig.SelectedRows.Count == 0)
                return;
            txtConfigKey.Text = Convert.ToString(dgvConfig.SelectedRows[0].Cells["Key"].Value);
            txtConfigValue.Text = Convert.ToString(dgvConfig.SelectedRows[0].Cells["Value"].Value);
        }

        private void BtnSaveConfig_Click(object sender, EventArgs e)
        {
            try
            {
                Service.UpdateConfiguration(txtConfigKey.Text, txtConfigValue.Text, AppSession.UserId);
                LoadAllTabs();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = string.Format("Updated configuration '{0}'.", txtConfigKey.Text);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnFilterAudit_Click(object sender, EventArgs e)
        {
            LoadAuditLogs();
            lblStatus.ForeColor = Color.Black;
            lblStatus.Text = string.Format("Loaded {0} audit record(s).", dgvAudit.Rows.Count);
        }
    }
}
