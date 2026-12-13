using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    /// <summary>
    /// Compact always-on-top floating task controller sidebar so users can monitor
    /// remaining task times and start/pause/complete sub-tasks while working in other apps.
    /// </summary>
    public class FloatingTaskBarForm : Form
    {
        private Label lblTimer;
        private Label lblActiveTask;
        private DataGridView dgvTasks;
        private Button btnStartPause;
        private Button btnComplete;
        private Button btnRefresh;
        private Timer _tickTimer;

        private int _elapsedSeconds;
        private bool _running;
        private int _activeSubTaskId;
        private int _timerSessionId;

        public event EventHandler TasksChanged;

        public FloatingTaskBarForm()
        {
            _elapsedSeconds = 0;
            _running = false;
            _activeSubTaskId = 0;
            _timerSessionId = 0;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Quick Task Bar";
            this.Size = new Size(340, 460);
            this.TopMost = true;
            this.FormBorderStyle = FormBorderStyle.SizableToolWindow;
            try { this.Icon = CompanyLogoHelper.GetApplicationOrCompanyIcon(); } catch { }
            this.StartPosition = FormStartPosition.Manual;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(area.Right - 355, area.Top + 60);
            this.BackColor = Color.FromArgb(30, 41, 59);

            lblTimer = new Label();
            lblTimer.Text = "00:00:00";
            lblTimer.Font = new Font("Segoe UI", 20, FontStyle.Bold);
            lblTimer.ForeColor = Color.FromArgb(110, 231, 183);
            lblTimer.Location = new Point(12, 10);
            lblTimer.Size = new Size(300, 36);
            lblTimer.TextAlign = ContentAlignment.MiddleCenter;

            lblActiveTask = new Label();
            lblActiveTask.Text = "Select a pending sub-task below";
            lblActiveTask.ForeColor = Color.White;
            lblActiveTask.Location = new Point(12, 48);
            lblActiveTask.Size = new Size(300, 22);
            lblActiveTask.TextAlign = ContentAlignment.MiddleCenter;

            dgvTasks = new DataGridView();
            dgvTasks.Location = new Point(12, 76);
            dgvTasks.Size = new Size(300, 285);
            dgvTasks.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvTasks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTasks.ReadOnly = true;
            dgvTasks.AllowUserToAddRows = false;
            dgvTasks.AllowUserToDeleteRows = false;
            dgvTasks.RowHeadersVisible = false;
            dgvTasks.MultiSelect = false;
            dgvTasks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTasks.Columns.Add("Id", "ID");
            dgvTasks.Columns.Add("FileRef", "File");
            dgvTasks.Columns.Add("SubTaskName", "Sub-Task");
            dgvTasks.Columns.Add("StdMin", "Std");
            dgvTasks.Columns["Id"].Visible = false;
            dgvTasks.Columns["FileRef"].FillWeight = 24;
            dgvTasks.Columns["SubTaskName"].FillWeight = 56;
            dgvTasks.Columns["StdMin"].FillWeight = 20;
            AppTheme.StyleGrid(dgvTasks);

            btnStartPause = new Button();
            btnStartPause.Text = "Start";
            btnStartPause.Location = new Point(12, 372);
            btnStartPause.Size = new Size(92, 34);
            btnStartPause.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            AppTheme.StyleButton(btnStartPause, AppTheme.EmeraldGreen, Color.White);
            btnStartPause.Click += new EventHandler(BtnStartPause_Click);

            btnComplete = new Button();
            btnComplete.Text = "Complete";
            btnComplete.Location = new Point(112, 372);
            btnComplete.Size = new Size(106, 34);
            btnComplete.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            AppTheme.StyleButton(btnComplete, AppTheme.PrimaryBlue, Color.White);
            btnComplete.Click += new EventHandler(BtnComplete_Click);

            btnRefresh = new Button();
            btnRefresh.Text = "Refresh";
            btnRefresh.Location = new Point(226, 372);
            btnRefresh.Size = new Size(86, 34);
            btnRefresh.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            AppTheme.StyleButton(btnRefresh, AppTheme.SidebarHover, Color.White);
            btnRefresh.Click += new EventHandler(BtnRefresh_Click);

            _tickTimer = new Timer();
            _tickTimer.Interval = 1000;
            _tickTimer.Tick += new EventHandler(TickTimer_Tick);

            this.Controls.Add(lblTimer);
            this.Controls.Add(lblActiveTask);
            this.Controls.Add(dgvTasks);
            this.Controls.Add(btnStartPause);
            this.Controls.Add(btnComplete);
            this.Controls.Add(btnRefresh);

            ReloadTasks();
        }

        public void ReloadTasks()
        {
            dgvTasks.Rows.Clear();
            if (AppSession.EmployeeId <= 0)
                return;

            try
            {
                var pomoSvc = new PomodoroService(DatabaseService.ConnectionString);
                List<dynamic> pending = pomoSvc.GetPendingSubTasksForEmployee(AppSession.EmployeeId);
                foreach (dynamic p in pending)
                {
                    dgvTasks.Rows.Add(
                        Convert.ToString(p.Id),
                        Convert.ToString(p.FileReferenceNumber),
                        Convert.ToString(p.SubTaskName),
                        Convert.ToString(p.StandardTimeMinutes) + "m");
                }
            }
            catch { }
        }

        private void BtnStartPause_Click(object sender, EventArgs e)
        {
            if (AppSession.EmployeeId <= 0)
                return;

            if (_running)
            {
                _running = false;
                _tickTimer.Stop();
                btnStartPause.Text = "Resume";
                if (_timerSessionId > 0)
                    new PomodoroService(DatabaseService.ConnectionString).PauseTimerSession(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);
                return;
            }

            if (dgvTasks.SelectedRows.Count == 0)
            {
                lblActiveTask.Text = "Select a sub-task first";
                return;
            }

            int subId = Convert.ToInt32(dgvTasks.SelectedRows[0].Cells["Id"].Value);
            string subName = Convert.ToString(dgvTasks.SelectedRows[0].Cells["SubTaskName"].Value);
            var pomoSvc = new PomodoroService(DatabaseService.ConnectionString);

            if (_activeSubTaskId != subId || _timerSessionId <= 0)
            {
                _activeSubTaskId = subId;
                _elapsedSeconds = 0;
                _timerSessionId = pomoSvc.StartTimerSession(AppSession.EmployeeId, subId, null, 0, DateTime.UtcNow);
            }
            else
            {
                pomoSvc.ResumeTimerSession(_timerSessionId, AppSession.EmployeeId);
            }

            _running = true;
            lblActiveTask.Text = "Active: " + subName;
            btnStartPause.Text = "Pause";
            _tickTimer.Start();
        }

        private void BtnComplete_Click(object sender, EventArgs e)
        {
            if (AppSession.EmployeeId <= 0 || dgvTasks.SelectedRows.Count == 0)
                return;

            int subId = Convert.ToInt32(dgvTasks.SelectedRows[0].Cells["Id"].Value);
            int actualMinutes = Math.Max(1, (int)Math.Ceiling(_elapsedSeconds / 60.0));

            _running = false;
            _tickTimer.Stop();
            btnStartPause.Text = "Start";

            try
            {
                var taskSvc = new TaskService(DatabaseService.ConnectionString);
                taskSvc.CompleteSubTask(subId, AppSession.EmployeeId, actualMinutes);

                if (_timerSessionId > 0)
                {
                    new PomodoroService(DatabaseService.ConnectionString).CompleteTimerSession(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);
                    _timerSessionId = 0;
                }

                _elapsedSeconds = 0;
                _activeSubTaskId = 0;
                lblTimer.Text = "00:00:00";
                lblActiveTask.Text = "Sub-task completed!";
                ReloadTasks();
                if (TasksChanged != null)
                    TasksChanged(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                lblActiveTask.Text = ex.Message;
            }
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            ReloadTasks();
        }

        private void TickTimer_Tick(object sender, EventArgs e)
        {
            if (!_running)
                return;
            _elapsedSeconds++;
            lblTimer.Text = TimeSpan.FromSeconds(_elapsedSeconds).ToString(@"hh\:mm\:ss");
            if (_elapsedSeconds % 5 == 0 && _timerSessionId > 0 && AppSession.EmployeeId > 0)
            {
                try
                {
                    new PomodoroService(DatabaseService.ConnectionString).UpdateTimerHeartbeat(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);
                }
                catch { }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _tickTimer.Stop();
            if (_running && _timerSessionId > 0 && AppSession.EmployeeId > 0)
            {
                try
                {
                    new PomodoroService(DatabaseService.ConnectionString).PauseTimerSession(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);
                }
                catch { }
            }
            base.OnFormClosing(e);
        }
    }
}
