using System;
using System.Collections.Generic;
using System.Drawing;
using System.Media;
using System.Windows.Forms;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Infrastructure;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class PomodoroTimerForm : Form
    {
        private Label lblTimer;
        private Label lblTaskCountdown;
        private Label lblElapsed;
        private Label lblTargetInfo;
        private Label lblStatus;
        private Label lblNotification;
        private Label lblCycles;
        private ComboBox cboWorkMinutes;
        private ComboBox cboSubTask;
        private Button btnSuggestBlock;
        private Button btnStart;
        private Button btnPause;
        private Button btnCompleteSubTask;
        private Button btnComplete;
        private Button btnBreak;
        private AnimatedProgressBar cycleProgressBar;
        private DataGridView dgvHistory;
        private int _totalSegmentSeconds;
        private int _idleTimeoutMinutes = 5;
        private Timer timer;

        private int _secondsRemaining;
        private int _elapsedSeconds;
        private int _taskTargetSeconds;
        private int _taskElapsedSeconds;
        private int _heartbeatCounter;
        private bool _isRunning;
        private bool _isBreak;
        private bool _paused;
        private bool _workTimerCompleted;
        private int _sessionId;
        private int _timerSessionId;
        private HashSet<string> _firedMarkers;

        public PomodoroTimerForm()
        {
            _secondsRemaining = 0;
            _elapsedSeconds = 0;
            _taskTargetSeconds = 0;
            _taskElapsedSeconds = 0;
            _heartbeatCounter = 0;
            _isRunning = false;
            _isBreak = false;
            _paused = false;
            _workTimerCompleted = false;
            _sessionId = 0;
            _timerSessionId = 0;
            _firedMarkers = new HashSet<string>();
            InitializeComponent();
        }

        private PomodoroService Service
        {
            get { return new PomodoroService(DatabaseService.ConnectionString); }
        }

        private SmartNotificationService NotificationSvc
        {
            get { return new SmartNotificationService(DatabaseService.ConnectionString); }
        }

        private class SubTaskComboItem
        {
            public int Id { get; set; }
            public int TaskId { get; set; }
            public int? StandardSubTaskId { get; set; }
            public int StandardTimeMinutes { get; set; }
            public int DualTargetMinutes { get; set; }
            public string DisplayText { get; set; }

            public override string ToString()
            {
                return DisplayText;
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Pomodoro & Dual Timer (60-Minute Cycle)";
            this.Size = new Size(760, 740);
            this.MinimumSize = new Size(700, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.AutoScroll = true;
            this.BackColor = AppTheme.PageBg;
            try { this.Icon = CompanyLogoHelper.GetApplicationOrCompanyIcon(); } catch { }

            Label lblTitle = new Label();
            lblTitle.Text = "POMODORO CYCLE (Work + Break = 60 Minutes)";
            lblTitle.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            lblTitle.ForeColor = AppTheme.HeaderDark;
            lblTitle.Location = new Point(20, 12);
            lblTitle.Size = new Size(705, 28);
            lblTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;

            lblTimer = new Label();
            lblTimer.Text = "00:00:00";
            lblTimer.Font = new Font("Segoe UI", 36, FontStyle.Bold);
            lblTimer.Location = new Point(30, 46);
            lblTimer.Size = new Size(320, 68);
            lblTimer.TextAlign = ContentAlignment.MiddleCenter;
            lblTimer.ForeColor = Color.DarkBlue;

            Label lblCycleSub = new Label();
            lblCycleSub.Text = "Cycle Countdown (hh:mm:ss)";
            lblCycleSub.Location = new Point(30, 114);
            lblCycleSub.Size = new Size(320, 18);
            lblCycleSub.TextAlign = ContentAlignment.MiddleCenter;
            lblCycleSub.ForeColor = Color.DimGray;

            lblTaskCountdown = new Label();
            lblTaskCountdown.Text = "Task Countdown: 00:00:00";
            lblTaskCountdown.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            lblTaskCountdown.Location = new Point(370, 52);
            lblTaskCountdown.Size = new Size(335, 26);
            lblTaskCountdown.ForeColor = Color.DarkSlateBlue;

            lblElapsed = new Label();
            lblElapsed.Text = "Elapsed: 00:00:00";
            lblElapsed.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            lblElapsed.Location = new Point(370, 82);
            lblElapsed.Size = new Size(335, 26);
            lblElapsed.ForeColor = Color.DarkGreen;

            lblTargetInfo = new Label();
            lblTargetInfo.Text = "Target = min(Standard Time, 7-day average excl. rework)";
            lblTargetInfo.Location = new Point(370, 112);
            lblTargetInfo.Size = new Size(340, 20);
            lblTargetInfo.ForeColor = Color.DimGray;

            lblStatus = new Label();
            lblStatus.Text = "Select work duration and optional sub-task, then click Start Work.";
            lblStatus.Location = new Point(20, 140);
            lblStatus.Size = new Size(690, 22);
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;

            lblNotification = new Label();
            lblNotification.Text = "Smart Notifications: Ready";
            lblNotification.Location = new Point(25, 166);
            lblNotification.Size = new Size(695, 24);
            lblNotification.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblNotification.BackColor = Color.AliceBlue;
            lblNotification.ForeColor = AppTheme.PrimaryBlue;
            lblNotification.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            lblNotification.TextAlign = ContentAlignment.MiddleCenter;

            cycleProgressBar = new AnimatedProgressBar();
            cycleProgressBar.Location = new Point(25, 195);
            cycleProgressBar.Size = new Size(695, 18);
            cycleProgressBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cycleProgressBar.BarColor = AppTheme.PrimaryBlue;
            cycleProgressBar.OverlayText = "Session Progress: Ready";

            lblCycles = new Label();
            lblCycles.Text = "Completed cycles: 0";
            lblCycles.Location = new Point(20, 217);
            lblCycles.Size = new Size(700, 20);
            lblCycles.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblCycles.TextAlign = ContentAlignment.MiddleCenter;
            lblCycles.ForeColor = AppTheme.EmeraldGreen;
            lblCycles.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

            Label lblWork = new Label();
            lblWork.Text = "Work Minutes:";
            lblWork.Location = new Point(30, 246);
            lblWork.Size = new Size(95, 23);

            cboWorkMinutes = new ComboBox();
            cboWorkMinutes.Location = new Point(130, 243);
            cboWorkMinutes.Size = new Size(80, 23);
            cboWorkMinutes.DropDownStyle = ComboBoxStyle.DropDownList;
            cboWorkMinutes.Items.AddRange(new object[] { "50", "49", "48", "47", "46", "45" });
            cboWorkMinutes.SelectedIndex = 0;
            cboWorkMinutes.SelectedIndexChanged += new EventHandler(CboWorkMinutes_SelectedIndexChanged);

            Label lblBreakInfo = new Label();
            lblBreakInfo.Text = "Break auto = 60 - Work (valid: 50+10 .. 45+15)";
            lblBreakInfo.Location = new Point(220, 246);
            lblBreakInfo.Size = new Size(320, 23);
            lblBreakInfo.ForeColor = Color.Gray;

            btnSuggestBlock = new Button();
            btnSuggestBlock.Text = "Suggest Work Block";
            btnSuggestBlock.Location = new Point(560, 241);
            btnSuggestBlock.Size = new Size(155, 28);
            btnSuggestBlock.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            AppTheme.StyleButton(btnSuggestBlock, AppTheme.AmberGold, Color.White);
            btnSuggestBlock.Click += new EventHandler(BtnSuggestBlock_Click);

            Label lblTask = new Label();
            lblTask.Text = "Active Sub-Task:";
            lblTask.Location = new Point(30, 280);
            lblTask.Size = new Size(95, 23);

            cboSubTask = new ComboBox();
            cboSubTask.Location = new Point(130, 277);
            cboSubTask.Size = new Size(585, 23);
            cboSubTask.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cboSubTask.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSubTask.SelectedIndexChanged += new EventHandler(CboSubTask_SelectedIndexChanged);

            btnStart = new Button();
            btnStart.Text = "Start Work";
            btnStart.Location = new Point(30, 314);
            btnStart.Size = new Size(120, 35);
            AppTheme.StyleButton(btnStart, AppTheme.EmeraldGreen, Color.White);
            btnStart.Click += new EventHandler(BtnStart_Click);

            btnPause = new Button();
            btnPause.Text = "Pause";
            btnPause.Location = new Point(160, 314);
            btnPause.Size = new Size(100, 35);
            btnPause.Enabled = false;
            AppTheme.StyleButton(btnPause, AppTheme.AmberGold, Color.White);
            btnPause.Click += new EventHandler(BtnPause_Click);

            btnCompleteSubTask = new Button();
            btnCompleteSubTask.Text = "Complete Sub-Task";
            btnCompleteSubTask.Location = new Point(270, 314);
            btnCompleteSubTask.Size = new Size(148, 35);
            btnCompleteSubTask.Enabled = false;
            AppTheme.StyleButton(btnCompleteSubTask, AppTheme.PrimaryBlue, Color.White);
            btnCompleteSubTask.Click += new EventHandler(BtnCompleteSubTask_Click);

            btnComplete = new Button();
            btnComplete.Text = "Stop Work Early";
            btnComplete.Location = new Point(428, 314);
            btnComplete.Size = new Size(138, 35);
            btnComplete.Enabled = false;
            AppTheme.StyleButton(btnComplete, AppTheme.CoralRed, Color.White);
            btnComplete.Click += new EventHandler(BtnComplete_Click);

            btnBreak = new Button();
            btnBreak.Text = "Start Break";
            btnBreak.Location = new Point(576, 314);
            btnBreak.Size = new Size(138, 35);
            btnBreak.Enabled = false;
            AppTheme.StyleButton(btnBreak, AppTheme.TealAccent, Color.White);
            btnBreak.Click += new EventHandler(BtnBreak_Click);

            Label lblHistory = new Label();
            lblHistory.Text = "Recent Pomodoro sessions:";
            lblHistory.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblHistory.ForeColor = AppTheme.SlateText;
            lblHistory.Location = new Point(30, 362);
            lblHistory.Size = new Size(240, 22);

            dgvHistory = new DataGridView();
            dgvHistory.Location = new Point(30, 386);
            dgvHistory.Size = new Size(685, 250);
            dgvHistory.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            AppTheme.StyleGrid(dgvHistory);
            dgvHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvHistory.ReadOnly = true;
            dgvHistory.AllowUserToAddRows = false;
            dgvHistory.AllowUserToDeleteRows = false;
            dgvHistory.RowHeadersVisible = false;
            dgvHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvHistory.Columns.Add("Work", "Work (m)");
            dgvHistory.Columns.Add("Break", "Break (m)");
            dgvHistory.Columns.Add("Status", "Status");
            dgvHistory.Columns.Add("Started", "Started");

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(615, 650);
            btnClose.Size = new Size(100, 32);
            btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClose.DialogResult = DialogResult.Cancel;
            btnClose.Click += new EventHandler(BtnClose_Click);

            timer = new Timer();
            timer.Interval = 1000;
            timer.Tick += new EventHandler(Timer_Tick);

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblTimer);
            this.Controls.Add(lblCycleSub);
            this.Controls.Add(lblTaskCountdown);
            this.Controls.Add(lblElapsed);
            this.Controls.Add(lblTargetInfo);
            this.Controls.Add(lblStatus);
            this.Controls.Add(lblNotification);
            this.Controls.Add(cycleProgressBar);
            this.Controls.Add(lblCycles);
            this.Controls.Add(lblWork);
            this.Controls.Add(cboWorkMinutes);
            this.Controls.Add(lblBreakInfo);
            this.Controls.Add(btnSuggestBlock);
            this.Controls.Add(lblTask);
            this.Controls.Add(cboSubTask);
            this.Controls.Add(btnStart);
            this.Controls.Add(btnPause);
            this.Controls.Add(btnCompleteSubTask);
            this.Controls.Add(btnComplete);
            this.Controls.Add(btnBreak);
            this.Controls.Add(lblHistory);
            this.Controls.Add(dgvHistory);
            this.Controls.Add(btnClose);

            CboWorkMinutes_SelectedIndexChanged(null, EventArgs.Empty);
            LoadPendingSubTasks();
            RefreshHistory();
            CheckForCrashRecovery();
        }

        private int SelectedWorkMinutes()
        {
            string selected = cboWorkMinutes.SelectedItem != null ? cboWorkMinutes.SelectedItem.ToString() : "50";
            int work;
            if (int.TryParse(selected, out work))
                return work;
            return 50;
        }

        private SubTaskComboItem SelectedSubTask
        {
            get { return cboSubTask.SelectedItem as SubTaskComboItem; }
        }

        private void LoadPendingSubTasks()
        {
            cboSubTask.Items.Clear();

            var freeItem = new SubTaskComboItem();
            freeItem.Id = 0;
            freeItem.StandardTimeMinutes = 0;
            freeItem.DualTargetMinutes = 0;
            freeItem.DisplayText = "(Free Pomodoro Work - No Specific Sub-Task)";
            cboSubTask.Items.Add(freeItem);

            if (AppSession.EmployeeId > 0)
            {
                List<dynamic> pending = Service.GetPendingSubTasksForEmployee(AppSession.EmployeeId);
                foreach (dynamic row in pending)
                {
                    int stdMin = Convert.ToInt32(row.StandardTimeMinutes);
                    int? stdSubId = row.StandardSubTaskId != null ? (int?)Convert.ToInt32(row.StandardSubTaskId) : null;
                    int dualTarget = Service.GetDualTimerTargetMinutes(stdMin, stdSubId, AppSession.EmployeeId);

                    var item = new SubTaskComboItem();
                    item.Id = Convert.ToInt32(row.Id);
                    item.TaskId = Convert.ToInt32(row.TaskId);
                    item.StandardSubTaskId = stdSubId;
                    item.StandardTimeMinutes = stdMin;
                    item.DualTargetMinutes = dualTarget;
                    item.DisplayText = string.Format("[{0}] {1} - {2} (Std: {3}m | Target: {4}m)",
                        row.FileReferenceNumber, row.TaskTitle, row.SubTaskName, stdMin, dualTarget);
                    cboSubTask.Items.Add(item);
                }
            }

            if (cboSubTask.Items.Count > 0)
                cboSubTask.SelectedIndex = 0;
        }

        private void CboSubTask_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isRunning)
                return;

            SubTaskComboItem item = SelectedSubTask;
            if (item != null && item.Id > 0)
            {
                _taskTargetSeconds = item.DualTargetMinutes * 60;
                lblTaskCountdown.Text = "Task Countdown: " + FormatTime(_taskTargetSeconds);
                lblTargetInfo.Text = string.Format("Standard: {0}m | Dual Target (min w/ 7-day avg): {1}m",
                    item.StandardTimeMinutes, item.DualTargetMinutes);
            }
            else
            {
                int work = SelectedWorkMinutes();
                _taskTargetSeconds = work * 60;
                lblTaskCountdown.Text = "Task Countdown: " + FormatTime(_taskTargetSeconds);
                lblTargetInfo.Text = "Target = Pomodoro Work Block (no sub-task selected)";
            }
        }

        private void CboWorkMinutes_SelectedIndexChanged(object sender, EventArgs e)
        {
            int work = SelectedWorkMinutes();
            lblStatus.Text = string.Format("Work: {0} min, Break: {1} min (Total: 60 min)", work, 60 - work);
            if (!_isRunning && (SelectedSubTask == null || SelectedSubTask.Id == 0))
            {
                _taskTargetSeconds = work * 60;
                lblTaskCountdown.Text = "Task Countdown: " + FormatTime(_taskTargetSeconds);
            }
        }

        private void CheckForCrashRecovery()
        {
            if (AppSession.EmployeeId <= 0)
                return;

            TimerSessionInfo active = Service.GetActiveTimerSession(AppSession.EmployeeId);
            if (active == null)
                return;

            DialogResult choice = MessageBox.Show(
                string.Format("An unfinished timer session was found (Elapsed: {0}, Status: {1}).\n\nResume from saved checkpoint? (No closes it as Interrupted/Partial without fabricating idle time.)",
                    FormatTime(active.ElapsedSeconds), active.Status),
                "Crash Recovery", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (choice == DialogResult.Yes)
            {
                _timerSessionId = active.Id;
                _sessionId = active.PomodoroSessionId.HasValue ? active.PomodoroSessionId.Value : 0;
                _elapsedSeconds = active.ElapsedSeconds;
                _taskElapsedSeconds = active.ElapsedSeconds;
                _taskTargetSeconds = active.TargetSeconds > 0 ? active.TargetSeconds : SelectedWorkMinutes() * 60;
                int workSecs = SelectedWorkMinutes() * 60;
                _secondsRemaining = Math.Max(0, workSecs - _elapsedSeconds);
                _isBreak = false;
                _isRunning = false;
                _paused = true;
                _workTimerCompleted = false;

                if (active.SubTaskInstanceId.HasValue)
                    SelectSubTaskById(active.SubTaskInstanceId.Value);

                lblTimer.Text = FormatTime(_secondsRemaining);
                lblElapsed.Text = "Elapsed: " + FormatTime(_elapsedSeconds);
                int taskRemaining = Math.Max(0, _taskTargetSeconds - _taskElapsedSeconds);
                lblTaskCountdown.Text = "Task Countdown: " + FormatTime(taskRemaining);

                btnStart.Text = "Resume";
                btnStart.Enabled = true;
                btnPause.Enabled = false;
                btnComplete.Enabled = true;
                btnCompleteSubTask.Enabled = SelectedSubTask != null && SelectedSubTask.Id > 0;
                cboWorkMinutes.Enabled = false;
                lblStatus.Text = "Recovered unfinished session. Click Resume to continue.";
            }
            else
            {
                Service.InterruptTimerSession(active.Id, AppSession.EmployeeId, active.ElapsedSeconds);
                if (active.PomodoroSessionId.HasValue)
                    Service.MarkPartialCycle(active.PomodoroSessionId.Value, AppSession.EmployeeId);
                RefreshHistory();
            }
        }

        private void SelectSubTaskById(int subTaskId)
        {
            for (int i = 0; i < cboSubTask.Items.Count; i++)
            {
                SubTaskComboItem item = cboSubTask.Items[i] as SubTaskComboItem;
                if (item != null && item.Id == subTaskId)
                {
                    cboSubTask.SelectedIndex = i;
                    return;
                }
            }
        }

        private bool EnsureEmployee()
        {
            if (AppSession.EmployeeId > 0)
                return true;

            MessageBox.Show("No employee record is linked to this account, so Pomodoro sessions cannot be saved.",
                "Pomodoro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void BtnSuggestBlock_Click(object sender, EventArgs e)
        {
            if (!EnsureEmployee())
                return;

            int work = SelectedWorkMinutes();
            WorkBlockSuggestion suggestion = Service.SuggestWorkBlock(AppSession.EmployeeId, work);
            if (suggestion.SubTasks.Count == 0)
            {
                lblStatus.Text = "No pending standard sub-tasks available to package.";
                return;
            }

            SelectSubTaskById(suggestion.SubTasks[0].Id);
            lblNotification.BackColor = Color.Honeydew;
            lblNotification.ForeColor = Color.DarkGreen;
            lblNotification.Text = string.Format("Packaged {0} sub-task(s) ({1}m) for {2}m work + {3}m break.",
                suggestion.SubTasks.Count, suggestion.TotalSubTaskMinutes, suggestion.WorkMinutes, suggestion.BreakMinutes);
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            if (_paused)
            {
                _paused = false;
                _isRunning = true;
                _idleTimeoutMinutes = Service.GetIdleTimeoutMinutes();
                if (_timerSessionId > 0 && AppSession.EmployeeId > 0)
                    Service.ResumeTimerSession(_timerSessionId, AppSession.EmployeeId);

                btnStart.Text = "Start Work";
                btnStart.Enabled = false;
                btnPause.Enabled = true;
                lblStatus.Text = "Resumed.";
                timer.Start();
                return;
            }

            if (!EnsureEmployee())
                return;

            int work = SelectedWorkMinutes();
            int breakMinutes = 60 - work;
            SubTaskComboItem selectedSub = SelectedSubTask;
            int? subTaskId = (selectedSub != null && selectedSub.Id > 0) ? (int?)selectedSub.Id : null;
            int targetMinutes = (selectedSub != null && selectedSub.Id > 0 && selectedSub.DualTargetMinutes > 0)
                ? selectedSub.DualTargetMinutes
                : work;

            try
            {
                _sessionId = Service.StartPomodoroCycle(AppSession.EmployeeId, work, breakMinutes, DateTime.UtcNow);
                _timerSessionId = Service.StartTimerSession(AppSession.EmployeeId, subTaskId, _sessionId, targetMinutes * 60, DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Could not start the session: " + ex.Message;
                return;
            }

            _isBreak = false;
            _isRunning = true;
            _paused = false;
            _workTimerCompleted = false;
            _secondsRemaining = work * 60;
            _elapsedSeconds = 0;
            _taskElapsedSeconds = 0;
            _taskTargetSeconds = targetMinutes * 60;
            _totalSegmentSeconds = Math.Max(1, SelectedWorkMinutes() * 60);
            _idleTimeoutMinutes = Service.GetIdleTimeoutMinutes();
            _heartbeatCounter = 0;
            _firedMarkers.Clear();

            cycleProgressBar.BarColor = AppTheme.PrimaryBlue;
            cycleProgressBar.OverlayText = string.Format("WORK FOCUS: {0}m session started", SelectedWorkMinutes());
            cycleProgressBar.SetProgress(0);

            btnStart.Enabled = false;
            btnPause.Enabled = true;
            btnComplete.Enabled = true;
            btnCompleteSubTask.Enabled = subTaskId.HasValue;
            btnBreak.Enabled = false;
            cboWorkMinutes.Enabled = false;
            cboSubTask.Enabled = false;

            lblNotification.BackColor = Color.AliceBlue;
            lblNotification.ForeColor = Color.Navy;
            lblNotification.Text = "Smart Notifications: Active";
            lblStatus.Text = "Work in progress...";
            timer.Start();
            RefreshHistory();
        }

        private void BtnPause_Click(object sender, EventArgs e)
        {
            PauseActiveSession(false, 0);
        }

        private void PauseActiveSession(bool dueToIdle, int idleMinutes)
        {
            _isRunning = false;
            _paused = true;
            timer.Stop();

            if (_timerSessionId > 0 && AppSession.EmployeeId > 0)
                Service.PauseTimerSession(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);

            btnStart.Text = "Resume";
            btnStart.Enabled = true;
            btnPause.Enabled = false;

            if (dueToIdle)
            {
                string msg = string.Format("Work auto-paused after {0}m of inactivity. Click Resume when back.", idleMinutes);
                lblStatus.Text = msg;
                lblNotification.BackColor = Color.LemonChiffon;
                lblNotification.ForeColor = AppTheme.AmberGold;
                lblNotification.Text = "Idle Guard: " + msg;
                SystemSounds.Exclamation.Play();
                WellnessNotificationHelper.ShowWindowsNotification("POMODORO Auto-Paused (Idle)", msg);

                try
                {
                    if (AppSession.EmployeeId > 0)
                    {
                        int? timerId = _timerSessionId > 0 ? (int?)_timerSessionId : null;
                        NotificationSvc.SaveNotification(AppSession.EmployeeId, timerId, "IdleAutoPause",
                            "Timer Auto-Paused (Inactivity)", msg);
                    }
                }
                catch { }
            }
            else
            {
                lblStatus.Text = "Paused (progress saved).";
            }
        }

        private void BtnCompleteSubTask_Click(object sender, EventArgs e)
        {
            SubTaskComboItem sub = SelectedSubTask;
            if (sub == null || sub.Id <= 0 || !EnsureEmployee())
                return;

            int actualMinutes = Math.Max(1, (int)Math.Ceiling(_taskElapsedSeconds / 60.0));
            try
            {
                var taskSvc = new TaskService(DatabaseService.ConnectionString);
                taskSvc.CompleteSubTask(sub.Id, AppSession.EmployeeId, actualMinutes);

                var achSvc = new AchievementService(DatabaseService.ConnectionString);
                string badge = achSvc.EvaluateAndAwardEarlyCompletion(AppSession.EmployeeId, sub.StandardTimeMinutes, actualMinutes);

                if (_timerSessionId > 0)
                    Service.CompleteTimerSession(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);

                var perfSvc = new PerformanceService(DatabaseService.ConnectionString);
                perfSvc.EvaluateAndRecordDailyPerformance(AppSession.EmployeeId, DateTime.Today, 0);

                _taskElapsedSeconds = 0;
                _firedMarkers.Clear();
                LoadPendingSubTasks();

                if (!string.IsNullOrEmpty(badge))
                {
                    lblNotification.BackColor = Color.Gold;
                    lblNotification.ForeColor = Color.Black;
                    lblNotification.Text = string.Format("Achievement Unlocked: {0}!", badge);
                }

                lblStatus.Text = string.Format("Completed sub-task ({0}m). Select next sub-task or continue Pomodoro work.", actualMinutes);
                cboSubTask.Enabled = true;
                if (_isRunning && SelectedSubTask != null && SelectedSubTask.Id > 0)
                {
                    _timerSessionId = Service.StartTimerSession(
                        AppSession.EmployeeId, SelectedSubTask.Id, _sessionId,
                        SelectedSubTask.DualTargetMinutes * 60, DateTime.UtcNow);
                    btnCompleteSubTask.Enabled = true;
                }
                else
                {
                    btnCompleteSubTask.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Could not complete sub-task: " + ex.Message;
            }
        }

        private void BtnComplete_Click(object sender, EventArgs e)
        {
            if (_isBreak)
                return;

            FinishWorkEarly();
        }

        private void FinishWorkEarly()
        {
            timer.Stop();
            _isRunning = false;
            _paused = false;
            _secondsRemaining = 0;
            _workTimerCompleted = false;
            lblTimer.Text = "00:00:00";

            if (_timerSessionId > 0 && AppSession.EmployeeId > 0)
                Service.InterruptTimerSession(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);

            if (_sessionId > 0 && AppSession.EmployeeId > 0)
            {
                try
                {
                    Service.MarkPartialCycle(_sessionId, AppSession.EmployeeId);
                }
                catch { }
            }

            _timerSessionId = 0;
            btnStart.Enabled = false;
            btnStart.Text = "Start Work";
            btnPause.Enabled = false;
            btnComplete.Enabled = false;
            btnCompleteSubTask.Enabled = false;
            btnBreak.Enabled = true;
            cboSubTask.Enabled = true;
            lblStatus.Text = "Work stopped early. Cycle recorded as partial (0 points).";
            RefreshHistory();
        }

        private void BtnBreak_Click(object sender, EventArgs e)
        {
            if (_sessionId <= 0)
            {
                lblStatus.Text = "Start a work session before taking a break.";
                return;
            }

            int breakMinutes = 60 - SelectedWorkMinutes();
            _isBreak = true;
            _paused = false;
            _isRunning = true;
            _secondsRemaining = breakMinutes * 60;
            _totalSegmentSeconds = Math.Max(1, _secondsRemaining);
            _elapsedSeconds = 0;

            cycleProgressBar.BarColor = AppTheme.EmeraldGreen;
            cycleProgressBar.OverlayText = string.Format("WELLNESS BREAK ({0}m): Drink water & stretch!", breakMinutes);
            cycleProgressBar.SetProgress(0);

            btnBreak.Enabled = false;
            btnPause.Enabled = true;
            btnComplete.Enabled = false;
            btnCompleteSubTask.Enabled = false;

            lblStatus.Text = string.Format("Break in progress ({0} min)...", breakMinutes);
            lblNotification.BackColor = Color.FromArgb(220, 252, 231);
            lblNotification.ForeColor = Color.FromArgb(22, 101, 52);
            lblNotification.Text = "Break Wellness: Please drink water \uD83D\uDCA7 and do light stretching!";

            WellnessNotificationHelper.ShowBreakWellnessAlert(breakMinutes);
            try
            {
                if (AppSession.EmployeeId > 0)
                {
                    NotificationSvc.SaveNotification(AppSession.EmployeeId, null, "BreakWellness",
                        "Break Time: Drink Water & Stretch",
                        string.Format("Enjoy your {0}-minute break! Drink water and do light stretching.", breakMinutes));
                }
            }
            catch { }

            timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (!_isRunning)
                return;

            if (!_isBreak && _idleTimeoutMinutes > 0 &&
                Service.ShouldAutoPauseOnIdle(UserActivityMonitor.GetIdleSeconds(), _idleTimeoutMinutes))
            {
                PauseActiveSession(true, _idleTimeoutMinutes);
                return;
            }

            if (_secondsRemaining > 0)
            {
                _secondsRemaining--;
                _elapsedSeconds++;
                lblTimer.Text = FormatTime(_secondsRemaining);
                lblElapsed.Text = "Elapsed: " + FormatTime(_elapsedSeconds);

                if (cycleProgressBar != null && _totalSegmentSeconds > 0)
                {
                    double pct = Math.Min(100.0, (_elapsedSeconds * 100.0) / _totalSegmentSeconds);
                    cycleProgressBar.OverlayText = string.Format("{0}: {1:0.#}% ({2} left)",
                        _isBreak ? "WELLNESS BREAK" : "WORK FOCUS", pct, FormatTime(_secondsRemaining));
                    cycleProgressBar.SetProgress(pct);
                }

                if (!_isBreak)
                {
                    _taskElapsedSeconds++;
                    int taskRemaining = Math.Max(0, _taskTargetSeconds - _taskElapsedSeconds);
                    lblTaskCountdown.Text = "Task Countdown: " + FormatTime(taskRemaining);

                    _heartbeatCounter++;
                    if (_heartbeatCounter >= 5 && _timerSessionId > 0 && AppSession.EmployeeId > 0)
                    {
                        _heartbeatCounter = 0;
                        Service.UpdateTimerHeartbeat(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);
                    }

                    EvaluateSmartNotification();
                }

                return;
            }

            timer.Stop();
            _isRunning = false;

            if (_isBreak)
            {
                _isBreak = false;
                lblTimer.Text = "00:00:00";
                btnBreak.Enabled = false;
                btnPause.Enabled = false;
                btnComplete.Enabled = false;
                btnCompleteSubTask.Enabled = false;
                btnStart.Enabled = true;
                btnStart.Text = "Start New Cycle";
                cboWorkMinutes.Enabled = true;
                cboSubTask.Enabled = true;

                try
                {
                    if (_sessionId > 0)
                    {
                        if (_workTimerCompleted)
                        {
                            Service.CompletePomodoroCycle(_sessionId, AppSession.EmployeeId);
                            lblStatus.Text = "Pomodoro cycle complete (60 minutes).";
                        }
                        else
                        {
                            Service.MarkPartialCycle(_sessionId, AppSession.EmployeeId);
                            lblStatus.Text = "Break finished. Cycle recorded as partial.";
                        }
                    }
                }
                catch (Exception ex)
                {
                    lblStatus.Text = "Cycle could not be saved: " + ex.Message;
                }

                _sessionId = 0;
                _timerSessionId = 0;
                _workTimerCompleted = false;
                RefreshHistory();
            }
            else
            {
                _workTimerCompleted = true;
                if (_timerSessionId > 0 && AppSession.EmployeeId > 0)
                    Service.CompleteTimerSession(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);

                lblTimer.Text = "00:00:00";
                lblStatus.Text = "Work time complete. Start the break — drink water and stretch!";
                lblNotification.BackColor = Color.FromArgb(220, 252, 231);
                lblNotification.ForeColor = Color.FromArgb(22, 101, 52);
                lblNotification.Text = "Work complete! Start your break: Drink water \uD83D\uDCA7 and stretch!";
                WellnessNotificationHelper.ShowWindowsNotification("Work Complete - Take a Break", "Click Start Break: Drink water and do stretching!");
                btnComplete.Enabled = false;
                btnCompleteSubTask.Enabled = false;
                btnBreak.Enabled = true;
                btnPause.Enabled = false;
                btnStart.Enabled = false;
                SystemSounds.Asterisk.Play();
            }
        }

        private void EvaluateSmartNotification()
        {
            if (AppSession.EmployeeId <= 0 || _taskTargetSeconds <= 0)
                return;

            int targetMinutes = Math.Max(1, _taskTargetSeconds / 60);
            SmartNotificationAlert alert = NotificationSvc.EvaluateNotification(targetMinutes, _taskElapsedSeconds, _firedMarkers);
            if (alert == null)
                return;

            lblNotification.BackColor = alert.NotificationType == "Overtime" ? Color.MistyRose : Color.LemonChiffon;
            lblNotification.ForeColor = Color.DarkRed;
            lblNotification.Text = string.Format("{0}: {1}", alert.Title, alert.Message);
            SystemSounds.Asterisk.Play();

            try
            {
                int? timerId = _timerSessionId > 0 ? (int?)_timerSessionId : null;
                NotificationSvc.SaveNotification(AppSession.EmployeeId, timerId, alert.NotificationType, alert.Title, alert.Message);
            }
            catch { }
        }

        private void RefreshHistory()
        {
            dgvHistory.Rows.Clear();

            if (AppSession.EmployeeId <= 0)
                return;

            try
            {
                List<dynamic> sessions = Service.GetPomodoroHistory(AppSession.EmployeeId, 10);

                foreach (dynamic session in sessions)
                {
                    dgvHistory.Rows.Add(
                        Convert.ToString(session.WorkMinutes),
                        Convert.ToString(session.BreakMinutes),
                        Convert.ToString(session.CycleStatus),
                        FormatDate(Convert.ToString(session.StartedAt)));
                }

                lblCycles.Text = string.Format("Completed cycles: {0}",
                    Service.GetFullCycleCount(AppSession.EmployeeId));
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Could not load history: " + ex.Message;
            }
        }

        private static string FormatDate(string isoDate)
        {
            if (string.IsNullOrEmpty(isoDate))
                return string.Empty;

            DateTime parsed;
            if (DateTime.TryParse(isoDate, out parsed))
                return parsed.ToString("yyyy-MM-dd HH:mm");

            return isoDate;
        }

        private static string FormatTime(int totalSeconds)
        {
            if (totalSeconds < 0)
                totalSeconds = 0;
            TimeSpan ts = TimeSpan.FromSeconds(totalSeconds);
            return ts.ToString(@"hh\:mm\:ss");
        }

        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            timer.Stop();
            _isRunning = false;

            if (_timerSessionId > 0 && AppSession.EmployeeId > 0 && !_workTimerCompleted)
            {
                try
                {
                    Service.PauseTimerSession(_timerSessionId, AppSession.EmployeeId, _elapsedSeconds);
                }
                catch { }
            }

            // Leaving mid-session must not leave a cycle marked as full.
            if (_sessionId > 0 && !_isBreak && !_workTimerCompleted && AppSession.EmployeeId > 0)
            {
                try
                {
                    Service.MarkPartialCycle(_sessionId, AppSession.EmployeeId);
                }
                catch { }
            }

            base.OnFormClosing(e);
        }
    }
}
