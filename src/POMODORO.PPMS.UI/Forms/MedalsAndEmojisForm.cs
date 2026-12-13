using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public class MedalsAndEmojisForm : Form
    {
        private ComboBox cboEmployee;
        private TextBox txtDesignation;
        private TextBox txtEmoji;
        private Button btnSaveEmpEmoji;

        private DataGridView dgvMedals;
        private TextBox txtMedalName;
        private ComboBox cboBadgeType;
        private NumericUpDown numEarlyPercent;
        private TextBox txtMedalDesc;
        private Button btnSaveMedal;
        private Button btnNewMedal;
        private Button btnGrantMedal;
        private Label lblStatus;

        private int _editingMedalId;

        public MedalsAndEmojisForm()
        {
            _editingMedalId = 0;
            InitializeComponent();
        }

        private AdminService Service
        {
            get { return new AdminService(DatabaseService.ConnectionString); }
        }

        private class EmpItem
        {
            public int Id { get; set; }
            public string Display { get; set; }
            public string Designation { get; set; }
            public string Emoji { get; set; }

            public override string ToString()
            {
                return Display;
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Medals & Designation Emojis Manager";
            this.Size = new Size(920, 580);
            this.StartPosition = FormStartPosition.CenterParent;

            GroupBox grpEmp = new GroupBox();
            grpEmp.Text = "Employee Designation & Emoji Assignment";
            grpEmp.Location = new Point(15, 12);
            grpEmp.Size = new Size(875, 130);

            Label lblEmp = new Label { Text = "Employee:", Location = new Point(15, 28), Size = new Size(80, 22) };
            cboEmployee = new ComboBox { Location = new Point(100, 25), Size = new Size(290, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            cboEmployee.SelectedIndexChanged += new EventHandler(CboEmployee_SelectedIndexChanged);

            Label lblDesig = new Label { Text = "Designation:", Location = new Point(410, 28), Size = new Size(85, 22) };
            txtDesignation = new TextBox { Location = new Point(500, 25), Size = new Size(210, 23) };

            Label lblEmoji = new Label { Text = "User Emoji:", Location = new Point(15, 64), Size = new Size(80, 22) };
            txtEmoji = new TextBox { Location = new Point(100, 61), Size = new Size(100, 23) };

            string[] quickEmojis = new string[] { "\u2B50", "\uD83C\uDFC6", "\uD83E\uDD47", "\uD83D\uDE80", "\uD83D\uDCBC", "\u26A1", "\uD83D\uDD25", "\uD83D\uDC51", "\uD83E\uDD81", "\uD83D\uDC09" };
            int ex = 210;
            for (int i = 0; i < quickEmojis.Length; i++)
            {
                string val = quickEmojis[i];
                var btnQuick = new Button { Text = val, Location = new Point(ex, 59), Size = new Size(34, 28) };
                btnQuick.Click += new EventHandler((s, e) => { txtEmoji.Text = val; });
                grpEmp.Controls.Add(btnQuick);
                ex += 38;
            }

            btnSaveEmpEmoji = new Button { Text = "Save Designation & Emoji", Location = new Point(660, 88), Size = new Size(195, 32) };
            AppTheme.StyleButton(btnSaveEmpEmoji, AppTheme.EmeraldGreen, Color.White);
            btnSaveEmpEmoji.Click += new EventHandler(BtnSaveEmpEmoji_Click);

            grpEmp.Controls.Add(lblEmp);
            grpEmp.Controls.Add(cboEmployee);
            grpEmp.Controls.Add(lblDesig);
            grpEmp.Controls.Add(txtDesignation);
            grpEmp.Controls.Add(lblEmoji);
            grpEmp.Controls.Add(txtEmoji);
            grpEmp.Controls.Add(btnSaveEmpEmoji);

            GroupBox grpMedals = new GroupBox();
            grpMedals.Text = "Achievement Medals & Early-Completion Thresholds";
            grpMedals.Location = new Point(15, 152);
            grpMedals.Size = new Size(875, 345);

            dgvMedals = new DataGridView();
            dgvMedals.Location = new Point(15, 24);
            dgvMedals.Size = new Size(470, 265);
            dgvMedals.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvMedals.ReadOnly = true;
            dgvMedals.AllowUserToAddRows = false;
            dgvMedals.AllowUserToDeleteRows = false;
            dgvMedals.MultiSelect = false;
            dgvMedals.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvMedals.RowHeadersVisible = false;
            dgvMedals.Columns.Add("Id", "ID");
            dgvMedals.Columns.Add("AchievementName", "Medal Name");
            dgvMedals.Columns.Add("BadgeType", "Badge");
            dgvMedals.Columns.Add("EarlyCompletionPercent", "Early %");
            dgvMedals.Columns["Id"].Visible = false;
            dgvMedals.SelectionChanged += new EventHandler(DgvMedals_SelectionChanged);
            AppTheme.StyleGrid(dgvMedals);

            Label lblMName = new Label { Text = "Medal Name *:", Location = new Point(505, 28), Size = new Size(100, 22) };
            txtMedalName = new TextBox { Location = new Point(610, 25), Size = new Size(245, 23) };

            Label lblBadge = new Label { Text = "Badge Type:", Location = new Point(505, 62), Size = new Size(100, 22) };
            cboBadgeType = new ComboBox { Location = new Point(610, 59), Size = new Size(245, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            cboBadgeType.Items.AddRange(new object[] { "Hero", "Medal", "Trophy", "Sword" });
            cboBadgeType.SelectedIndex = 1;

            Label lblPct = new Label { Text = "Early % Req:", Location = new Point(505, 96), Size = new Size(100, 22) };
            numEarlyPercent = new NumericUpDown { Location = new Point(610, 93), Size = new Size(90, 23), Minimum = 0, Maximum = 100, Value = 15 };

            Label lblDesc = new Label { Text = "Description:", Location = new Point(505, 130), Size = new Size(100, 22) };
            txtMedalDesc = new TextBox { Location = new Point(610, 127), Size = new Size(245, 58), Multiline = true };

            btnNewMedal = new Button { Text = "New Medal", Location = new Point(505, 200), Size = new Size(105, 32) };
            AppTheme.StyleButton(btnNewMedal, AppTheme.SidebarHover, Color.White);
            btnNewMedal.Click += new EventHandler(BtnNewMedal_Click);

            btnSaveMedal = new Button { Text = "Save Medal Definition", Location = new Point(620, 200), Size = new Size(165, 32) };
            AppTheme.StyleButton(btnSaveMedal, AppTheme.PrimaryBlue, Color.White);
            btnSaveMedal.Click += new EventHandler(BtnSaveMedal_Click);

            btnGrantMedal = new Button { Text = "Grant Selected Medal to Selected Employee", Location = new Point(505, 246), Size = new Size(350, 34) };
            AppTheme.StyleButton(btnGrantMedal, AppTheme.VioletAccent, Color.White);
            btnGrantMedal.Click += new EventHandler(BtnGrantMedal_Click);

            grpMedals.Controls.Add(dgvMedals);
            grpMedals.Controls.Add(lblMName);
            grpMedals.Controls.Add(txtMedalName);
            grpMedals.Controls.Add(lblBadge);
            grpMedals.Controls.Add(cboBadgeType);
            grpMedals.Controls.Add(lblPct);
            grpMedals.Controls.Add(numEarlyPercent);
            grpMedals.Controls.Add(lblDesc);
            grpMedals.Controls.Add(txtMedalDesc);
            grpMedals.Controls.Add(btnNewMedal);
            grpMedals.Controls.Add(btnSaveMedal);
            grpMedals.Controls.Add(btnGrantMedal);

            lblStatus = new Label { Text = "Ready", Location = new Point(15, 506), Size = new Size(760, 23) };

            Button btnClose = new Button { Text = "Close", Location = new Point(790, 502), Size = new Size(100, 30), DialogResult = DialogResult.Cancel };

            this.Controls.Add(grpEmp);
            this.Controls.Add(grpMedals);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnClose);

            LoadData();
        }

        private void LoadData()
        {
            cboEmployee.Items.Clear();
            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            foreach (dynamic emp in empSvc.GetAllEmployees())
            {
                cboEmployee.Items.Add(new EmpItem
                {
                    Id = Convert.ToInt32(emp.Id),
                    Display = string.Format("{0} {1} ({2})", emp.FirstName, emp.LastName, emp.EmployeeCode).Trim(),
                    Designation = Convert.ToString(emp.Designation),
                    Emoji = Convert.ToString(emp.Emoji)
                });
            }
            if (cboEmployee.Items.Count > 0)
                cboEmployee.SelectedIndex = 0;

            LoadMedals();
        }

        private void LoadMedals()
        {
            dgvMedals.Rows.Clear();
            try
            {
                List<dynamic> medals = Service.GetAllAchievements(AppSession.UserId);
                foreach (dynamic m in medals)
                {
                    dgvMedals.Rows.Add(
                        Convert.ToString(m.Id),
                        Convert.ToString(m.AchievementName),
                        Convert.ToString(m.BadgeType),
                        Convert.ToString(m.EarlyCompletionPercent) + "%");
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void CboEmployee_SelectedIndexChanged(object sender, EventArgs e)
        {
            EmpItem emp = cboEmployee.SelectedItem as EmpItem;
            if (emp == null)
                return;
            txtDesignation.Text = emp.Designation;
            txtEmoji.Text = emp.Emoji;
        }

        private void BtnSaveEmpEmoji_Click(object sender, EventArgs e)
        {
            EmpItem emp = cboEmployee.SelectedItem as EmpItem;
            if (emp == null)
                return;

            try
            {
                Service.UpdateEmployeeDesignationAndEmoji(emp.Id, txtDesignation.Text, txtEmoji.Text, AppSession.UserId);
                emp.Designation = txtDesignation.Text.Trim();
                emp.Emoji = txtEmoji.Text.Trim();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Updated employee designation and emoji.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void DgvMedals_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvMedals.SelectedRows.Count == 0)
                return;

            int id;
            if (!int.TryParse(Convert.ToString(dgvMedals.SelectedRows[0].Cells["Id"].Value), out id))
                return;

            _editingMedalId = id;
            txtMedalName.Text = Convert.ToString(dgvMedals.SelectedRows[0].Cells["AchievementName"].Value);
            string badge = Convert.ToString(dgvMedals.SelectedRows[0].Cells["BadgeType"].Value);
            int idx = cboBadgeType.Items.IndexOf(badge);
            if (idx >= 0)
                cboBadgeType.SelectedIndex = idx;

            string pctStr = Convert.ToString(dgvMedals.SelectedRows[0].Cells["EarlyCompletionPercent"].Value).Replace("%", "");
            int pct;
            if (int.TryParse(pctStr, out pct))
                numEarlyPercent.Value = Math.Min(100, Math.Max(0, pct));
        }

        private void BtnNewMedal_Click(object sender, EventArgs e)
        {
            _editingMedalId = 0;
            dgvMedals.ClearSelection();
            txtMedalName.Clear();
            txtMedalDesc.Clear();
            numEarlyPercent.Value = 15;
            txtMedalName.Focus();
        }

        private void BtnSaveMedal_Click(object sender, EventArgs e)
        {
            try
            {
                string badge = cboBadgeType.SelectedItem != null ? cboBadgeType.SelectedItem.ToString() : "Medal";
                _editingMedalId = Service.SaveAchievementDefinition(
                    _editingMedalId > 0 ? (int?)_editingMedalId : null,
                    txtMedalName.Text, badge, (int)numEarlyPercent.Value, txtMedalDesc.Text, AppSession.UserId);
                LoadMedals();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Saved medal definition.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnGrantMedal_Click(object sender, EventArgs e)
        {
            EmpItem emp = cboEmployee.SelectedItem as EmpItem;
            if (emp == null || dgvMedals.SelectedRows.Count == 0)
                return;

            int medalId = Convert.ToInt32(dgvMedals.SelectedRows[0].Cells["Id"].Value);
            try
            {
                bool granted = Service.GrantEmployeeMedal(emp.Id, medalId, AppSession.UserId);
                lblStatus.ForeColor = granted ? Color.Green : Color.DarkOrange;
                lblStatus.Text = granted ? "Medal granted to employee." : "Employee already holds this medal.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }
    }
}
