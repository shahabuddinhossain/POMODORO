using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class WeekdayScheduleForm : Form
    {
        private DataGridView dgvWeek;
        private Label lblSelectedDay;
        private CheckBox chkWorkingDay;
        private NumericUpDown numDailyTarget;
        private CheckBox[] _shiftChecks;
        private DateTimePicker[] _shiftStarts;
        private DateTimePicker[] _shiftEnds;
        private CheckBox[] _breakChecks;
        private DateTimePicker[] _breakStarts;
        private DateTimePicker[] _breakEnds;
        private Button btnSaveDay;
        private Button btnCopyWorkingDays;
        private Label lblStatus;

        private int _selectedDayOfWeek;

        public WeekdayScheduleForm()
        {
            _selectedDayOfWeek = 0;
            _shiftChecks = new CheckBox[4];
            _shiftStarts = new DateTimePicker[4];
            _shiftEnds = new DateTimePicker[4];
            _breakChecks = new CheckBox[4];
            _breakStarts = new DateTimePicker[4];
            _breakEnds = new DateTimePicker[4];
            InitializeComponent();
        }

        private WeekdayScheduleService Service
        {
            get { return new WeekdayScheduleService(DatabaseService.ConnectionString); }
        }

        private void InitializeComponent()
        {
            this.Text = "Weekday Schedule, Shifts & Breaks";
            this.Size = new Size(1020, 620);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblTitle = new Label();
            lblTitle.Text = "Weekday Working Hours, 4 Shifts & 4 Breaks (Admin)";
            lblTitle.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.Size = new Size(560, 28);

            dgvWeek = new DataGridView();
            dgvWeek.Location = new Point(20, 52);
            dgvWeek.Size = new Size(460, 440);
            dgvWeek.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvWeek.ReadOnly = true;
            dgvWeek.AllowUserToAddRows = false;
            dgvWeek.AllowUserToDeleteRows = false;
            dgvWeek.MultiSelect = false;
            dgvWeek.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvWeek.RowHeadersVisible = false;
            dgvWeek.Columns.Add("DayOfWeek", "DOW");
            dgvWeek.Columns.Add("DayName", "Day");
            dgvWeek.Columns.Add("IsWorkingDay", "Working");
            dgvWeek.Columns.Add("DailyTaskTargetMinutes", "Target (m)");
            dgvWeek.Columns.Add("ActiveShifts", "Shifts");
            dgvWeek.Columns.Add("TotalShiftMinutes", "Shift (m)");
            dgvWeek.Columns.Add("TotalBreakMinutes", "Break (m)");
            dgvWeek.Columns["DayOfWeek"].Visible = false;
            dgvWeek.SelectionChanged += new EventHandler(DgvWeek_SelectionChanged);

            lblSelectedDay = new Label();
            lblSelectedDay.Text = "Editing: Sunday";
            lblSelectedDay.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblSelectedDay.Location = new Point(500, 52);
            lblSelectedDay.Size = new Size(220, 25);

            chkWorkingDay = new CheckBox();
            chkWorkingDay.Text = "Working Day";
            chkWorkingDay.Location = new Point(500, 84);
            chkWorkingDay.Size = new Size(120, 23);

            Label lblTarget = new Label();
            lblTarget.Text = "Daily Task Target (min):";
            lblTarget.Location = new Point(635, 86);
            lblTarget.Size = new Size(145, 23);

            numDailyTarget = new NumericUpDown();
            numDailyTarget.Location = new Point(785, 83);
            numDailyTarget.Size = new Size(80, 23);
            numDailyTarget.Minimum = 0;
            numDailyTarget.Maximum = 1440;
            numDailyTarget.Value = 300;

            GroupBox grpShifts = new GroupBox();
            grpShifts.Text = "4 Shifts (Start - End)";
            grpShifts.Location = new Point(500, 118);
            grpShifts.Size = new Size(485, 175);

            for (int i = 0; i < 4; i++)
            {
                int y = 26 + (i * 35);
                var chk = new CheckBox();
                chk.Text = string.Format("Shift {0}", i + 1);
                chk.Location = new Point(15, y + 2);
                chk.Size = new Size(85, 23);

                DateTimePicker dtStart = CreateTimePicker(new Point(110, y));
                Label lblTo = new Label();
                lblTo.Text = "to";
                lblTo.Location = new Point(210, y + 4);
                lblTo.Size = new Size(22, 20);
                DateTimePicker dtEnd = CreateTimePicker(new Point(235, y));

                _shiftChecks[i] = chk;
                _shiftStarts[i] = dtStart;
                _shiftEnds[i] = dtEnd;

                grpShifts.Controls.Add(chk);
                grpShifts.Controls.Add(dtStart);
                grpShifts.Controls.Add(lblTo);
                grpShifts.Controls.Add(dtEnd);
            }

            GroupBox grpBreaks = new GroupBox();
            grpBreaks.Text = "4 Breaks (Start - End)";
            grpBreaks.Location = new Point(500, 305);
            grpBreaks.Size = new Size(485, 175);

            for (int i = 0; i < 4; i++)
            {
                int y = 26 + (i * 35);
                var chk = new CheckBox();
                chk.Text = string.Format("Break {0}", i + 1);
                chk.Location = new Point(15, y + 2);
                chk.Size = new Size(85, 23);

                DateTimePicker dtStart = CreateTimePicker(new Point(110, y));
                Label lblTo = new Label();
                lblTo.Text = "to";
                lblTo.Location = new Point(210, y + 4);
                lblTo.Size = new Size(22, 20);
                DateTimePicker dtEnd = CreateTimePicker(new Point(235, y));

                _breakChecks[i] = chk;
                _breakStarts[i] = dtStart;
                _breakEnds[i] = dtEnd;

                grpBreaks.Controls.Add(chk);
                grpBreaks.Controls.Add(dtStart);
                grpBreaks.Controls.Add(lblTo);
                grpBreaks.Controls.Add(dtEnd);
            }

            btnSaveDay = new Button();
            btnSaveDay.Text = "Save Day Schedule";
            btnSaveDay.Location = new Point(500, 496);
            btnSaveDay.Size = new Size(165, 34);
            btnSaveDay.BackColor = Color.LightGreen;
            btnSaveDay.Click += new EventHandler(BtnSaveDay_Click);

            btnCopyWorkingDays = new Button();
            btnCopyWorkingDays.Text = "Copy Shifts/Breaks to All Working Days";
            btnCopyWorkingDays.Location = new Point(675, 496);
            btnCopyWorkingDays.Size = new Size(215, 34);
            btnCopyWorkingDays.Click += new EventHandler(BtnCopyWorkingDays_Click);

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(900, 496);
            btnClose.Size = new Size(85, 34);
            btnClose.DialogResult = DialogResult.Cancel;

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(20, 542);
            lblStatus.Size = new Size(965, 23);

            this.Controls.Add(lblTitle);
            this.Controls.Add(dgvWeek);
            this.Controls.Add(lblSelectedDay);
            this.Controls.Add(chkWorkingDay);
            this.Controls.Add(lblTarget);
            this.Controls.Add(numDailyTarget);
            this.Controls.Add(grpShifts);
            this.Controls.Add(grpBreaks);
            this.Controls.Add(btnSaveDay);
            this.Controls.Add(btnCopyWorkingDays);
            this.Controls.Add(btnClose);
            this.Controls.Add(lblStatus);

            LoadWeekOverview();
        }

        private static DateTimePicker CreateTimePicker(Point location)
        {
            var picker = new DateTimePicker();
            picker.Location = location;
            picker.Size = new Size(90, 23);
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "HH:mm";
            picker.ShowUpDown = true;
            return picker;
        }

        private void LoadWeekOverview()
        {
            int previousSelection = _selectedDayOfWeek;
            dgvWeek.Rows.Clear();

            try
            {
                List<dynamic> week = Service.GetWeeklyOverview();
                foreach (dynamic d in week)
                {
                    dgvWeek.Rows.Add(
                        Convert.ToString(d.DayOfWeek),
                        Convert.ToString(d.DayName),
                        Convert.ToBoolean(d.IsWorkingDay) ? "Yes" : "No",
                        Convert.ToString(d.DailyTaskTargetMinutes),
                        Convert.ToString(d.ActiveShifts),
                        Convert.ToString(d.TotalShiftMinutes),
                        Convert.ToString(d.TotalBreakMinutes));
                }

                if (previousSelection >= 0 && previousSelection < dgvWeek.Rows.Count)
                {
                    dgvWeek.Rows[previousSelection].Selected = true;
                    LoadDayIntoEditor(previousSelection);
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Could not load weekly schedule: " + ex.Message;
            }
        }

        private void DgvWeek_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvWeek.SelectedRows.Count == 0)
                return;

            int dow;
            if (int.TryParse(Convert.ToString(dgvWeek.SelectedRows[0].Cells["DayOfWeek"].Value), out dow))
                LoadDayIntoEditor(dow);
        }

        private void LoadDayIntoEditor(int dayOfWeek)
        {
            _selectedDayOfWeek = dayOfWeek;
            DayScheduleConfig day = Service.GetFullDaySchedule(dayOfWeek);

            lblSelectedDay.Text = "Editing: " + WeekdayScheduleService.GetDayName(dayOfWeek);
            chkWorkingDay.Checked = day.IsWorkingDay;
            numDailyTarget.Value = Math.Min(numDailyTarget.Maximum, Math.Max(numDailyTarget.Minimum, day.DailyTaskTargetMinutes));

            for (int i = 0; i < 4; i++)
            {
                ShiftBreakSlot shift = day.Shifts[i];
                _shiftChecks[i].Checked = shift.Enabled;
                _shiftStarts[i].Value = ParseTimeOrDefault(shift.StartTime, 9 + (i * 2), 0);
                _shiftEnds[i].Value = ParseTimeOrDefault(shift.EndTime, 11 + (i * 2), 0);

                ShiftBreakSlot brk = day.Breaks[i];
                _breakChecks[i].Checked = brk.Enabled;
                _breakStarts[i].Value = ParseTimeOrDefault(brk.StartTime, 11 + (i * 2), 0);
                _breakEnds[i].Value = ParseTimeOrDefault(brk.EndTime, 11 + (i * 2), 15);
            }
        }

        private static DateTime ParseTimeOrDefault(string timeText, int defaultHour, int defaultMinute)
        {
            DateTime parsed;
            if (!string.IsNullOrEmpty(timeText) &&
                DateTime.TryParseExact(timeText.Trim(), new string[] { "HH:mm", "H:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return DateTime.Today.AddHours(parsed.Hour).AddMinutes(parsed.Minute);
            }

            int clampedHour = Math.Min(23, Math.Max(0, defaultHour));
            int clampedMinute = Math.Min(59, Math.Max(0, defaultMinute));
            return DateTime.Today.AddHours(clampedHour).AddMinutes(clampedMinute);
        }

        private DayScheduleConfig ReadEditorConfig(int dayOfWeek)
        {
            var config = new DayScheduleConfig();
            config.DayOfWeek = dayOfWeek;
            config.IsWorkingDay = chkWorkingDay.Checked;
            config.DailyTaskTargetMinutes = (int)numDailyTarget.Value;

            for (int i = 0; i < 4; i++)
            {
                var shift = new ShiftBreakSlot();
                shift.ShiftNumber = i + 1;
                shift.Enabled = _shiftChecks[i].Checked;
                shift.StartTime = _shiftStarts[i].Value.ToString("HH:mm", CultureInfo.InvariantCulture);
                shift.EndTime = _shiftEnds[i].Value.ToString("HH:mm", CultureInfo.InvariantCulture);
                config.Shifts.Add(shift);

                var brk = new ShiftBreakSlot();
                brk.ShiftNumber = i + 1;
                brk.Enabled = _breakChecks[i].Checked;
                brk.StartTime = _breakStarts[i].Value.ToString("HH:mm", CultureInfo.InvariantCulture);
                brk.EndTime = _breakEnds[i].Value.ToString("HH:mm", CultureInfo.InvariantCulture);
                config.Breaks.Add(brk);
            }

            return config;
        }

        private void BtnSaveDay_Click(object sender, EventArgs e)
        {
            if (!AppSession.IsAdministrator)
            {
                MessageBox.Show("Only administrators can modify weekday schedules.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DayScheduleConfig config = ReadEditorConfig(_selectedDayOfWeek);
                int? userId = AppSession.UserId > 0 ? (int?)AppSession.UserId : null;
                Service.SaveFullDaySchedule(config, userId);

                LoadWeekOverview();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = string.Format("Saved schedule for {0}.", WeekdayScheduleService.GetDayName(_selectedDayOfWeek));
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }

        private void BtnCopyWorkingDays_Click(object sender, EventArgs e)
        {
            if (!AppSession.IsAdministrator)
            {
                MessageBox.Show("Only administrators can modify weekday schedules.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DayScheduleConfig source = ReadEditorConfig(_selectedDayOfWeek);
                int? userId = AppSession.UserId > 0 ? (int?)AppSession.UserId : null;
                Service.SaveFullDaySchedule(source, userId);

                int updatedCount = 1;
                List<dynamic> allDays = Service.GetAllDaySchedules();
                foreach (dynamic d in allDays)
                {
                    int dow = Convert.ToInt32(d.DayOfWeek);
                    bool isWorking = Convert.ToInt32(d.IsWorkingDay) == 1;
                    if (!isWorking || dow == _selectedDayOfWeek)
                        continue;

                    DayScheduleConfig target = ReadEditorConfig(dow);
                    target.IsWorkingDay = true;
                    target.DailyTaskTargetMinutes = Convert.ToInt32(d.DailyTaskTargetMinutes);
                    Service.SaveFullDaySchedule(target, userId);
                    updatedCount++;
                }

                LoadWeekOverview();
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = string.Format("Copied shifts & breaks across {0} working day(s).", updatedCount);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = ex.Message;
            }
        }
    }
}
