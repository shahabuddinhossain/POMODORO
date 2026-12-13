using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class StandardTemplateForm : Form
    {
        private DataGridView dgvTemplates;
        private TextBox txtTemplateName;
        private ComboBox cboTaskType;
        private TextBox txtDescription;
        private TextBox txtSubTaskName;
        private NumericUpDown numSubTaskMinutes;
        private DataGridView dgvSubTasks;
        private Button btnNew;
        private Button btnDeleteTemplate;
        private Button btnAddSubTask;
        private Button btnRemoveSubTask;
        private Button btnMoveUp;
        private Button btnMoveDown;
        private Button btnSave;
        private Label lblStatus;

        private int _editingTemplateId;

        public StandardTemplateForm()
        {
            _editingTemplateId = 0;
            InitializeComponent();
        }

        private StandardTemplateService Service
        {
            get { return new StandardTemplateService(DatabaseService.ConnectionString); }
        }

        private void InitializeComponent()
        {
            this.Text = "Standard Task Template Maker";
            this.Size = new Size(980, 620);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblTitle = new Label();
            lblTitle.Text = "Standard Task Templates (Admin Only)";
            lblTitle.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.Size = new Size(460, 30);

            dgvTemplates = new DataGridView();
            dgvTemplates.Location = new Point(20, 55);
            dgvTemplates.Size = new Size(420, 440);
            dgvTemplates.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTemplates.ReadOnly = true;
            dgvTemplates.AllowUserToAddRows = false;
            dgvTemplates.AllowUserToDeleteRows = false;
            dgvTemplates.MultiSelect = false;
            dgvTemplates.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTemplates.RowHeadersVisible = false;
            dgvTemplates.Columns.Add("Id", "ID");
            dgvTemplates.Columns.Add("TemplateName", "Template");
            dgvTemplates.Columns.Add("TaskTypeName", "Type");
            dgvTemplates.Columns.Add("SubTaskCount", "Steps");
            dgvTemplates.Columns.Add("TotalStandardMinutes", "Std Min");
            dgvTemplates.Columns["Id"].Visible = false;
            dgvTemplates.SelectionChanged += new EventHandler(DgvTemplates_SelectionChanged);

            btnNew = new Button();
            btnNew.Text = "New Template";
            btnNew.Location = new Point(20, 505);
            btnNew.Size = new Size(125, 32);
            btnNew.Click += new EventHandler(BtnNew_Click);

            btnDeleteTemplate = new Button();
            btnDeleteTemplate.Text = "Delete Selected";
            btnDeleteTemplate.Location = new Point(155, 505);
            btnDeleteTemplate.Size = new Size(125, 32);
            btnDeleteTemplate.Click += new EventHandler(BtnDeleteTemplate_Click);

            Label lblName = new Label();
            lblName.Text = "Template Name:";
            lblName.Location = new Point(465, 58);
            lblName.Size = new Size(110, 23);

            txtTemplateName = new TextBox();
            txtTemplateName.Location = new Point(580, 55);
            txtTemplateName.Size = new Size(365, 23);

            Label lblType = new Label();
            lblType.Text = "Task Type:";
            lblType.Location = new Point(465, 92);
            lblType.Size = new Size(110, 23);

            cboTaskType = new ComboBox();
            cboTaskType.Location = new Point(580, 89);
            cboTaskType.Size = new Size(365, 23);
            cboTaskType.DropDownStyle = ComboBoxStyle.DropDownList;

            Label lblDesc = new Label();
            lblDesc.Text = "Description:";
            lblDesc.Location = new Point(465, 126);
            lblDesc.Size = new Size(110, 23);

            txtDescription = new TextBox();
            txtDescription.Location = new Point(580, 123);
            txtDescription.Size = new Size(365, 23);

            Label lblSubHeader = new Label();
            lblSubHeader.Text = "Sub-Tasks & Standard Time (Minutes):";
            lblSubHeader.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblSubHeader.Location = new Point(465, 160);
            lblSubHeader.Size = new Size(300, 23);

            txtSubTaskName = new TextBox();
            txtSubTaskName.Location = new Point(465, 188);
            txtSubTaskName.Size = new Size(260, 23);

            numSubTaskMinutes = new NumericUpDown();
            numSubTaskMinutes.Location = new Point(735, 188);
            numSubTaskMinutes.Size = new Size(70, 23);
            numSubTaskMinutes.Minimum = 1;
            numSubTaskMinutes.Maximum = 480;
            numSubTaskMinutes.Value = 15;

            btnAddSubTask = new Button();
            btnAddSubTask.Text = "Add Step";
            btnAddSubTask.Location = new Point(815, 186);
            btnAddSubTask.Size = new Size(130, 27);
            btnAddSubTask.Click += new EventHandler(BtnAddSubTask_Click);

            dgvSubTasks = new DataGridView();
            dgvSubTasks.Location = new Point(465, 222);
            dgvSubTasks.Size = new Size(480, 235);
            dgvSubTasks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvSubTasks.ReadOnly = true;
            dgvSubTasks.AllowUserToAddRows = false;
            dgvSubTasks.AllowUserToDeleteRows = false;
            dgvSubTasks.MultiSelect = false;
            dgvSubTasks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvSubTasks.RowHeadersVisible = false;
            dgvSubTasks.Columns.Add("SortOrder", "#");
            dgvSubTasks.Columns.Add("SubTaskName", "Sub-Task Name");
            dgvSubTasks.Columns.Add("StandardTimeMinutes", "Minutes");
            dgvSubTasks.Columns["SortOrder"].FillWeight = 15;
            dgvSubTasks.Columns["SubTaskName"].FillWeight = 65;
            dgvSubTasks.Columns["StandardTimeMinutes"].FillWeight = 20;

            btnMoveUp = new Button();
            btnMoveUp.Text = "Move Up";
            btnMoveUp.Location = new Point(465, 465);
            btnMoveUp.Size = new Size(95, 28);
            btnMoveUp.Click += new EventHandler(BtnMoveUp_Click);

            btnMoveDown = new Button();
            btnMoveDown.Text = "Move Down";
            btnMoveDown.Location = new Point(568, 465);
            btnMoveDown.Size = new Size(95, 28);
            btnMoveDown.Click += new EventHandler(BtnMoveDown_Click);

            btnRemoveSubTask = new Button();
            btnRemoveSubTask.Text = "Remove Step";
            btnRemoveSubTask.Location = new Point(671, 465);
            btnRemoveSubTask.Size = new Size(110, 28);
            btnRemoveSubTask.Click += new EventHandler(BtnRemoveSubTask_Click);

            btnSave = new Button();
            btnSave.Text = "Save Template";
            btnSave.Location = new Point(795, 505);
            btnSave.Size = new Size(150, 34);
            btnSave.BackColor = Color.LightGreen;
            btnSave.Click += new EventHandler(BtnSave_Click);

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(685, 505);
            btnClose.Size = new Size(100, 34);
            btnClose.DialogResult = DialogResult.Cancel;

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(20, 550);
            lblStatus.Size = new Size(925, 23);

            this.Controls.Add(lblTitle);
            this.Controls.Add(dgvTemplates);
            this.Controls.Add(btnNew);
            this.Controls.Add(btnDeleteTemplate);
            this.Controls.Add(lblName);
            this.Controls.Add(txtTemplateName);
            this.Controls.Add(lblType);
            this.Controls.Add(cboTaskType);
            this.Controls.Add(lblDesc);
            this.Controls.Add(txtDescription);
            this.Controls.Add(lblSubHeader);
            this.Controls.Add(txtSubTaskName);
            this.Controls.Add(numSubTaskMinutes);
            this.Controls.Add(btnAddSubTask);
            this.Controls.Add(dgvSubTasks);
            this.Controls.Add(btnMoveUp);
            this.Controls.Add(btnMoveDown);
            this.Controls.Add(btnRemoveSubTask);
            this.Controls.Add(btnSave);
            this.Controls.Add(btnClose);
            this.Controls.Add(lblStatus);

            LoadTaskTypes();
            LoadTemplates();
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

        private void LoadTaskTypes()
        {
            cboTaskType.Items.Clear();
            List<dynamic> types = Service.GetTaskTypes(true);
            foreach (dynamic t in types)
            {
                var item = new ComboItem();
                item.Id = Convert.ToInt32(t.Id);
                item.Name = Convert.ToString(t.Name);
                cboTaskType.Items.Add(item);
            }
            if (cboTaskType.Items.Count > 0)
                cboTaskType.SelectedIndex = 0;
        }

        private void LoadTemplates()
        {
            dgvTemplates.Rows.Clear();
            try
            {
                List<dynamic> templates = Service.GetAllTemplates();
                foreach (dynamic tpl in templates)
                {
                    dgvTemplates.Rows.Add(
                        Convert.ToString(tpl.Id),
                        Convert.ToString(tpl.TemplateName),
                        Convert.ToString(tpl.TaskTypeName),
                        Convert.ToString(tpl.SubTaskCount),
                        Convert.ToString(tpl.TotalStandardMinutes));
                }

                lblStatus.ForeColor = Color.Black;
                lblStatus.Text = string.Format("Loaded {0} standard template(s).", templates.Count);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Could not load templates: " + ex.Message;
            }
        }

        private void DgvTemplates_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvTemplates.SelectedRows.Count == 0)
                return;

            int id;
            if (!int.TryParse(Convert.ToString(dgvTemplates.SelectedRows[0].Cells["Id"].Value), out id))
                return;

            StandardTemplate template = Service.GetTemplateWithSubTasks(id);
            if (template == null)
                return;

            _editingTemplateId = template.Id;
            txtTemplateName.Text = template.TemplateName;
            txtDescription.Text = template.Description;

            if (template.TaskTypeId.HasValue)
            {
                for (int i = 0; i < cboTaskType.Items.Count; i++)
                {
                    ComboItem item = cboTaskType.Items[i] as ComboItem;
                    if (item != null && item.Id == template.TaskTypeId.Value)
                    {
                        cboTaskType.SelectedIndex = i;
                        break;
                    }
                }
            }

            dgvSubTasks.Rows.Clear();
            foreach (StandardSubTask sub in template.SubTasks)
            {
                dgvSubTasks.Rows.Add(
                    Convert.ToString(sub.SortOrder),
                    sub.SubTaskName,
                    Convert.ToString(sub.StandardTimeMinutes));
            }
        }

        private void BtnNew_Click(object sender, EventArgs e)
        {
            _editingTemplateId = 0;
            dgvTemplates.ClearSelection();
            txtTemplateName.Clear();
            txtDescription.Clear();
            txtSubTaskName.Clear();
            dgvSubTasks.Rows.Clear();
            if (cboTaskType.Items.Count > 0)
                cboTaskType.SelectedIndex = 0;
            lblStatus.ForeColor = Color.Black;
            lblStatus.Text = "Creating new standard template.";
            txtTemplateName.Focus();
        }

        private void BtnAddSubTask_Click(object sender, EventArgs e)
        {
            string name = txtSubTaskName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Enter a sub-task name.";
                return;
            }

            int order = dgvSubTasks.Rows.Count + 1;
            dgvSubTasks.Rows.Add(Convert.ToString(order), name, Convert.ToString((int)numSubTaskMinutes.Value));
            txtSubTaskName.Clear();
            txtSubTaskName.Focus();
            lblStatus.ForeColor = Color.Black;
            lblStatus.Text = string.Format("Added sub-task '{0}'.", name);
        }

        private void BtnRemoveSubTask_Click(object sender, EventArgs e)
        {
            if (dgvSubTasks.SelectedRows.Count == 0)
                return;

            dgvSubTasks.Rows.RemoveAt(dgvSubTasks.SelectedRows[0].Index);
            RenumberSubTasks();
        }

        private void BtnMoveUp_Click(object sender, EventArgs e)
        {
            MoveSubTask(-1);
        }

        private void BtnMoveDown_Click(object sender, EventArgs e)
        {
            MoveSubTask(1);
        }

        private void MoveSubTask(int delta)
        {
            if (dgvSubTasks.SelectedRows.Count == 0)
                return;

            int index = dgvSubTasks.SelectedRows[0].Index;
            int target = index + delta;
            if (target < 0 || target >= dgvSubTasks.Rows.Count)
                return;

            object name = dgvSubTasks.Rows[index].Cells["SubTaskName"].Value;
            object minutes = dgvSubTasks.Rows[index].Cells["StandardTimeMinutes"].Value;

            dgvSubTasks.Rows.RemoveAt(index);
            dgvSubTasks.Rows.Insert(target, Convert.ToString(target + 1), name, minutes);
            RenumberSubTasks();
            dgvSubTasks.Rows[target].Selected = true;
        }

        private void RenumberSubTasks()
        {
            for (int i = 0; i < dgvSubTasks.Rows.Count; i++)
                dgvSubTasks.Rows[i].Cells["SortOrder"].Value = Convert.ToString(i + 1);
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!AppSession.IsAdministrator)
            {
                MessageBox.Show("Only administrators can modify standard task templates.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var subTasks = new List<StandardSubTask>();
                for (int i = 0; i < dgvSubTasks.Rows.Count; i++)
                {
                    var sub = new StandardSubTask();
                    sub.SortOrder = i + 1;
                    sub.SubTaskName = Convert.ToString(dgvSubTasks.Rows[i].Cells["SubTaskName"].Value);
                    sub.StandardTimeMinutes = Convert.ToInt32(dgvSubTasks.Rows[i].Cells["StandardTimeMinutes"].Value);
                    subTasks.Add(sub);
                }

                ComboItem selectedType = cboTaskType.SelectedItem as ComboItem;
                int? taskTypeId = selectedType != null ? (int?)selectedType.Id : null;
                int? userId = AppSession.UserId > 0 ? (int?)AppSession.UserId : null;

                if (_editingTemplateId == 0)
                {
                    _editingTemplateId = Service.CreateTemplate(
                        txtTemplateName.Text.Trim(),
                        txtDescription.Text.Trim(),
                        taskTypeId,
                        userId,
                        subTasks);
                    lblStatus.ForeColor = Color.Green;
                    lblStatus.Text = "Standard template created.";
                }
                else
                {
                    Service.UpdateTemplate(
                        _editingTemplateId,
                        txtTemplateName.Text.Trim(),
                        txtDescription.Text.Trim(),
                        taskTypeId,
                        userId,
                        subTasks);
                    lblStatus.ForeColor = Color.Green;
                    lblStatus.Text = "Standard template updated.";
                }

                LoadTemplates();
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnDeleteTemplate_Click(object sender, EventArgs e)
        {
            if (!AppSession.IsAdministrator)
            {
                MessageBox.Show("Only administrators can delete standard task templates.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (dgvTemplates.SelectedRows.Count == 0)
                return;

            int id = Convert.ToInt32(dgvTemplates.SelectedRows[0].Cells["Id"].Value);
            string name = Convert.ToString(dgvTemplates.SelectedRows[0].Cells["TemplateName"].Value);

            DialogResult confirm = MessageBox.Show(
                string.Format("Delete standard template '{0}'? Historical tasks remain preserved.", name),
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
                return;

            try
            {
                int? userId = AppSession.UserId > 0 ? (int?)AppSession.UserId : null;
                Service.DeleteTemplate(id, userId);
                BtnNew_Click(sender, e);
                LoadTemplates();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = string.Format("Template '{0}' deleted.", name);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }
    }
}
