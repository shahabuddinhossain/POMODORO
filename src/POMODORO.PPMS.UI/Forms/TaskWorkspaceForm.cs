using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class TaskWorkspaceForm : Form
    {
        private ComboBox cboEmployee;
        private Label lblPointsSummary;
        private TextBox txtFileRef;
        private ComboBox cboTemplate;
        private CheckBox chkTemplateRework;
        private Button btnLoadTemplateTask;
        private TextBox txtCustomTitle;
        private TextBox txtCustomFileRef;
        private NumericUpDown numCustomReqMinutes;
        private Button btnAddCustomTask;
        private DataGridView dgvTasks;
        private Button btnToggleSubTasks;
        private DataGridView dgvSubTasks;
        private NumericUpDown numActualMinutes;
        private CheckBox chkCompleteRework;
        private Button btnCompleteSubTask;
        private Button btnCompleteTask;
        private DataGridView dgvLedger;
        private Label lblStatus;

        private bool _subTasksExpanded;

        public TaskWorkspaceForm()
        {
            _subTasksExpanded = true;
            InitializeComponent();
        }

        private TaskService TaskSvc
        {
            get { return new TaskService(DatabaseService.ConnectionString); }
        }

        private StandardTemplateService TemplateSvc
        {
            get { return new StandardTemplateService(DatabaseService.ConnectionString); }
        }

        private void InitializeComponent()
        {
            this.Text = "Task Workspace - File Tasks, Sub-Tasks & Point Ledger";
            this.Size = new Size(1060, 720);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblEmp = new Label();
            lblEmp.Text = "Employee:";
            lblEmp.Location = new Point(20, 18);
            lblEmp.Size = new Size(70, 23);

            cboEmployee = new ComboBox();
            cboEmployee.Location = new Point(95, 15);
            cboEmployee.Size = new Size(240, 23);
            cboEmployee.DropDownStyle = ComboBoxStyle.DropDownList;
            cboEmployee.SelectedIndexChanged += new EventHandler(CboEmployee_SelectedIndexChanged);

            lblPointsSummary = new Label();
            lblPointsSummary.Text = "Career Points: 0 | Earned File Points: 0 | Reward Points: 0";
            lblPointsSummary.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lblPointsSummary.ForeColor = Color.DarkGreen;
            lblPointsSummary.Location = new Point(355, 16);
            lblPointsSummary.Size = new Size(670, 25);
            lblPointsSummary.TextAlign = ContentAlignment.MiddleRight;

            GroupBox grpStandard = new GroupBox();
            grpStandard.Text = "Load Standard File Task from Template";
            grpStandard.Location = new Point(20, 48);
            grpStandard.Size = new Size(500, 105);

            Label lblFile = new Label();
            lblFile.Text = "File / Ref No:";
            lblFile.Location = new Point(12, 26);
            lblFile.Size = new Size(85, 23);

            txtFileRef = new TextBox();
            txtFileRef.Location = new Point(100, 23);
            txtFileRef.Size = new Size(165, 23);

            chkTemplateRework = new CheckBox();
            chkTemplateRework.Text = "Rework (0 pts)";
            chkTemplateRework.Location = new Point(280, 25);
            chkTemplateRework.Size = new Size(120, 23);

            Label lblTpl = new Label();
            lblTpl.Text = "Template:";
            lblTpl.Location = new Point(12, 60);
            lblTpl.Size = new Size(85, 23);

            cboTemplate = new ComboBox();
            cboTemplate.Location = new Point(100, 57);
            cboTemplate.Size = new Size(220, 23);
            cboTemplate.DropDownStyle = ComboBoxStyle.DropDownList;

            btnLoadTemplateTask = new Button();
            btnLoadTemplateTask.Text = "Load Task";
            btnLoadTemplateTask.Location = new Point(330, 55);
            btnLoadTemplateTask.Size = new Size(155, 28);
            btnLoadTemplateTask.BackColor = Color.LightGreen;
            btnLoadTemplateTask.Click += new EventHandler(BtnLoadTemplateTask_Click);

            grpStandard.Controls.Add(lblFile);
            grpStandard.Controls.Add(txtFileRef);
            grpStandard.Controls.Add(chkTemplateRework);
            grpStandard.Controls.Add(lblTpl);
            grpStandard.Controls.Add(cboTemplate);
            grpStandard.Controls.Add(btnLoadTemplateTask);

            GroupBox grpCustom = new GroupBox();
            grpCustom.Text = "Add Custom / Ad-Hoc Task (0 Career Points)";
            grpCustom.Location = new Point(535, 48);
            grpCustom.Size = new Size(490, 105);

            Label lblCustomTitle = new Label();
            lblCustomTitle.Text = "Task Title:";
            lblCustomTitle.Location = new Point(12, 26);
            lblCustomTitle.Size = new Size(80, 23);

            txtCustomTitle = new TextBox();
            txtCustomTitle.Location = new Point(95, 23);
            txtCustomTitle.Size = new Size(380, 23);

            Label lblCustomRef = new Label();
            lblCustomRef.Text = "Opt. Ref:";
            lblCustomRef.Location = new Point(12, 60);
            lblCustomRef.Size = new Size(70, 23);

            txtCustomFileRef = new TextBox();
            txtCustomFileRef.Location = new Point(95, 57);
            txtCustomFileRef.Size = new Size(125, 23);

            Label lblCustomReq = new Label();
            lblCustomReq.Text = "Req(m):";
            lblCustomReq.Location = new Point(226, 60);
            lblCustomReq.Size = new Size(50, 23);

            numCustomReqMinutes = new NumericUpDown();
            numCustomReqMinutes.Location = new Point(278, 57);
            numCustomReqMinutes.Size = new Size(56, 23);
            numCustomReqMinutes.Minimum = 1;
            numCustomReqMinutes.Maximum = 1440;
            numCustomReqMinutes.Value = 30;

            btnAddCustomTask = new Button();
            btnAddCustomTask.Text = "Add Custom Task";
            btnAddCustomTask.Location = new Point(342, 55);
            btnAddCustomTask.Size = new Size(133, 28);
            btnAddCustomTask.Click += new EventHandler(BtnAddCustomTask_Click);

            grpCustom.Controls.Add(lblCustomTitle);
            grpCustom.Controls.Add(txtCustomTitle);
            grpCustom.Controls.Add(lblCustomRef);
            grpCustom.Controls.Add(txtCustomFileRef);
            grpCustom.Controls.Add(lblCustomReq);
            grpCustom.Controls.Add(numCustomReqMinutes);
            grpCustom.Controls.Add(btnAddCustomTask);

            dgvTasks = new DataGridView();
            dgvTasks.Location = new Point(20, 165);
            dgvTasks.Size = new Size(560, 285);
            dgvTasks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTasks.ReadOnly = true;
            dgvTasks.AllowUserToAddRows = false;
            dgvTasks.AllowUserToDeleteRows = false;
            dgvTasks.MultiSelect = false;
            dgvTasks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTasks.RowHeadersVisible = false;
            dgvTasks.Columns.Add("Id", "ID");
            dgvTasks.Columns.Add("FileReferenceNumber", "File Ref");
            dgvTasks.Columns.Add("TaskTitle", "Task");
            dgvTasks.Columns.Add("StandardTimeMinutes", "Std Min");
            dgvTasks.Columns.Add("ActualTimeMinutes", "Act Min");
            dgvTasks.Columns.Add("Status", "Status");
            dgvTasks.Columns.Add("IsRework", "Rework");
            dgvTasks.Columns["Id"].Visible = false;
            dgvTasks.SelectionChanged += new EventHandler(DgvTasks_SelectionChanged);

            btnToggleSubTasks = new Button();
            btnToggleSubTasks.Text = "Collapse Sub-Tasks";
            btnToggleSubTasks.Location = new Point(595, 165);
            btnToggleSubTasks.Size = new Size(160, 26);
            btnToggleSubTasks.Click += new EventHandler(BtnToggleSubTasks_Click);

            dgvSubTasks = new DataGridView();
            dgvSubTasks.Location = new Point(595, 198);
            dgvSubTasks.Size = new Size(430, 252);
            dgvSubTasks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvSubTasks.ReadOnly = true;
            dgvSubTasks.AllowUserToAddRows = false;
            dgvSubTasks.AllowUserToDeleteRows = false;
            dgvSubTasks.MultiSelect = false;
            dgvSubTasks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvSubTasks.RowHeadersVisible = false;
            dgvSubTasks.Columns.Add("Id", "ID");
            dgvSubTasks.Columns.Add("SortOrder", "#");
            dgvSubTasks.Columns.Add("SubTaskName", "Sub-Task");
            dgvSubTasks.Columns.Add("StandardTimeMinutes", "Std Min");
            dgvSubTasks.Columns.Add("ActualTimeMinutes", "Act Min");
            dgvSubTasks.Columns.Add("Status", "Status");
            dgvSubTasks.Columns["Id"].Visible = false;
            dgvSubTasks.Columns["SortOrder"].FillWeight = 12;

            Label lblActual = new Label();
            lblActual.Text = "Actual Min:";
            lblActual.Location = new Point(20, 463);
            lblActual.Size = new Size(75, 23);

            numActualMinutes = new NumericUpDown();
            numActualMinutes.Location = new Point(100, 460);
            numActualMinutes.Size = new Size(70, 23);
            numActualMinutes.Minimum = 0;
            numActualMinutes.Maximum = 1440;
            numActualMinutes.Value = 20;

            chkCompleteRework = new CheckBox();
            chkCompleteRework.Text = "Mark Rework (0 pts)";
            chkCompleteRework.Location = new Point(185, 462);
            chkCompleteRework.Size = new Size(150, 23);

            btnCompleteSubTask = new Button();
            btnCompleteSubTask.Text = "Complete Sub-Task";
            btnCompleteSubTask.Location = new Point(595, 456);
            btnCompleteSubTask.Size = new Size(165, 32);
            btnCompleteSubTask.Click += new EventHandler(BtnCompleteSubTask_Click);

            btnCompleteTask = new Button();
            btnCompleteTask.Text = "Complete Task";
            btnCompleteTask.Location = new Point(350, 456);
            btnCompleteTask.Size = new Size(155, 32);
            btnCompleteTask.BackColor = Color.LightGreen;
            btnCompleteTask.Click += new EventHandler(BtnCompleteTask_Click);

            Label lblLedger = new Label();
            lblLedger.Text = "Point Ledger (Immutable Career / File / Reward History):";
            lblLedger.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblLedger.Location = new Point(20, 498);
            lblLedger.Size = new Size(420, 22);

            dgvLedger = new DataGridView();
            dgvLedger.Location = new Point(20, 523);
            dgvLedger.Size = new Size(1005, 118);
            dgvLedger.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvLedger.ReadOnly = true;
            dgvLedger.AllowUserToAddRows = false;
            dgvLedger.AllowUserToDeleteRows = false;
            dgvLedger.MultiSelect = false;
            dgvLedger.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvLedger.RowHeadersVisible = false;
            dgvLedger.Columns.Add("PointType", "Type");
            dgvLedger.Columns.Add("Points", "Points");
            dgvLedger.Columns.Add("Reason", "Reason");
            dgvLedger.Columns.Add("CreatedAt", "Timestamp");
            dgvLedger.Columns["PointType"].FillWeight = 15;
            dgvLedger.Columns["Points"].FillWeight = 12;
            dgvLedger.Columns["Reason"].FillWeight = 50;
            dgvLedger.Columns["CreatedAt"].FillWeight = 23;

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(20, 648);
            lblStatus.Size = new Size(890, 23);

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(925, 645);
            btnClose.Size = new Size(100, 30);
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(lblEmp);
            this.Controls.Add(cboEmployee);
            this.Controls.Add(lblPointsSummary);
            this.Controls.Add(grpStandard);
            this.Controls.Add(grpCustom);
            this.Controls.Add(dgvTasks);
            this.Controls.Add(btnToggleSubTasks);
            this.Controls.Add(dgvSubTasks);
            this.Controls.Add(lblActual);
            this.Controls.Add(numActualMinutes);
            this.Controls.Add(chkCompleteRework);
            this.Controls.Add(btnCompleteSubTask);
            this.Controls.Add(btnCompleteTask);
            this.Controls.Add(lblLedger);
            this.Controls.Add(dgvLedger);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnClose);

            LoadEmployees();
            LoadTemplates();
            RefreshWorkspace();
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

        private void LoadEmployees()
        {
            cboEmployee.Items.Clear();
            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            List<dynamic> employees = empSvc.GetAllEmployees();

            int selectedIndex = 0;
            foreach (dynamic emp in employees)
            {
                int id = Convert.ToInt32(emp.Id);
                if (!AppSession.IsAdministrator && AppSession.EmployeeId > 0 && id != AppSession.EmployeeId)
                    continue;

                var item = new ComboItem();
                item.Id = id;
                item.Name = string.Format("{0} {1} ({2})", emp.FirstName, emp.LastName, emp.EmployeeCode).Trim();
                int idx = cboEmployee.Items.Add(item);
                if (id == AppSession.EmployeeId)
                    selectedIndex = idx;
            }

            if (cboEmployee.Items.Count > 0)
                cboEmployee.SelectedIndex = selectedIndex;

            cboEmployee.Enabled = AppSession.IsAdministrator;
        }

        private void LoadTemplates()
        {
            cboTemplate.Items.Clear();
            List<dynamic> templates = TemplateSvc.GetAllTemplates();
            foreach (dynamic tpl in templates)
            {
                var item = new ComboItem();
                item.Id = Convert.ToInt32(tpl.Id);
                item.Name = string.Format("{0} ({1}m)", tpl.TemplateName, tpl.TotalStandardMinutes);
                cboTemplate.Items.Add(item);
            }
            if (cboTemplate.Items.Count > 0)
                cboTemplate.SelectedIndex = 0;
        }

        private void CboEmployee_SelectedIndexChanged(object sender, EventArgs e)
        {
            RefreshWorkspace();
        }

        private void RefreshWorkspace()
        {
            int empId = SelectedEmployeeId;
            if (empId <= 0)
                return;

            LoadTasks(empId);
            LoadPointSummaryAndLedger(empId);
        }

        private void LoadTasks(int empId)
        {
            dgvTasks.Rows.Clear();
            dgvSubTasks.Rows.Clear();

            List<dynamic> tasks = TaskSvc.GetTasksByEmployee(empId);
            foreach (dynamic t in tasks)
            {
                dgvTasks.Rows.Add(
                    Convert.ToString(t.Id),
                    Convert.ToString(t.FileReferenceNumber),
                    Convert.ToString(t.TaskTitle),
                    Convert.ToString(t.StandardTimeMinutes),
                    Convert.ToString(t.ActualTimeMinutes),
                    Convert.ToString(t.Status),
                    Convert.ToInt32(t.IsRework) == 1 ? "Yes" : "No");
            }
        }

        private void LoadPointSummaryAndLedger(int empId)
        {
            dynamic summary = TaskSvc.GetEmployeePointSummary(empId);
            if (summary != null)
            {
                lblPointsSummary.Text = string.Format(
                    "Career Points: {0} | Earned File Points: {1} | Reward Points: {2}",
                    summary.CareerPoints, summary.FilePoints, summary.RewardPoints);
            }

            dgvLedger.Rows.Clear();
            List<dynamic> entries = TaskSvc.GetPointLedger(empId, 30);
            foreach (dynamic row in entries)
            {
                dgvLedger.Rows.Add(
                    Convert.ToString(row.PointType),
                    Convert.ToString(row.Points),
                    Convert.ToString(row.Reason),
                    Convert.ToString(row.CreatedAt));
            }
        }

        private void DgvTasks_SelectionChanged(object sender, EventArgs e)
        {
            dgvSubTasks.Rows.Clear();
            if (dgvTasks.SelectedRows.Count == 0)
                return;

            int taskId;
            if (!int.TryParse(Convert.ToString(dgvTasks.SelectedRows[0].Cells["Id"].Value), out taskId))
                return;

            List<dynamic> subs = TaskSvc.GetSubTasks(taskId);
            foreach (dynamic s in subs)
            {
                dgvSubTasks.Rows.Add(
                    Convert.ToString(s.Id),
                    Convert.ToString(s.SortOrder),
                    Convert.ToString(s.SubTaskName),
                    Convert.ToString(s.StandardTimeMinutes),
                    Convert.ToString(s.ActualTimeMinutes),
                    Convert.ToString(s.Status));
            }
        }

        private void BtnToggleSubTasks_Click(object sender, EventArgs e)
        {
            _subTasksExpanded = !_subTasksExpanded;
            dgvSubTasks.Visible = _subTasksExpanded;
            btnCompleteSubTask.Visible = _subTasksExpanded;
            btnToggleSubTasks.Text = _subTasksExpanded ? "Collapse Sub-Tasks" : "Expand Sub-Tasks";
        }

        private void BtnLoadTemplateTask_Click(object sender, EventArgs e)
        {
            ComboItem tpl = cboTemplate.SelectedItem as ComboItem;
            if (tpl == null)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Create a Standard Task Template first.";
                return;
            }

            try
            {
                int taskId = TaskSvc.CreateTaskFromTemplate(
                    tpl.Id,
                    SelectedEmployeeId,
                    txtFileRef.Text.Trim(),
                    chkTemplateRework.Checked);

                txtFileRef.Clear();
                chkTemplateRework.Checked = false;
                RefreshWorkspace();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = string.Format("Loaded template task #{0} with sub-tasks.", taskId);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnAddCustomTask_Click(object sender, EventArgs e)
        {
            try
            {
                int reqMin = (int)numCustomReqMinutes.Value;
                int taskId = TaskSvc.CreateCustomTaskWithSubTasks(
                    SelectedEmployeeId,
                    txtCustomTitle.Text.Trim(),
                    txtCustomFileRef.Text.Trim(),
                    reqMin,
                    new List<string>());

                txtCustomTitle.Clear();
                txtCustomFileRef.Clear();
                RefreshWorkspace();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = string.Format("Added custom task #{0} (Req {1}m, 0 career points).", taskId, reqMin);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnCompleteSubTask_Click(object sender, EventArgs e)
        {
            if (dgvSubTasks.SelectedRows.Count == 0)
                return;

            try
            {
                int subId = Convert.ToInt32(dgvSubTasks.SelectedRows[0].Cells["Id"].Value);
                TaskSvc.CompleteSubTask(subId, SelectedEmployeeId, (int)numActualMinutes.Value);
                RefreshWorkspace();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Sub-task completed.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnCompleteTask_Click(object sender, EventArgs e)
        {
            if (dgvTasks.SelectedRows.Count == 0)
                return;

            try
            {
                int taskId = Convert.ToInt32(dgvTasks.SelectedRows[0].Cells["Id"].Value);
                int actualMinutes = (int)numActualMinutes.Value;
                int existingActual;
                if (int.TryParse(Convert.ToString(dgvTasks.SelectedRows[0].Cells["ActualTimeMinutes"].Value), out existingActual) && existingActual > 0)
                    actualMinutes = existingActual;

                TaskSvc.CompleteTask(taskId, SelectedEmployeeId, actualMinutes, chkCompleteRework.Checked);
                chkCompleteRework.Checked = false;
                RefreshWorkspace();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Task completed and point ledger updated.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }
    }
}
