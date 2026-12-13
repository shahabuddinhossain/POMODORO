using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class HolidayForm : Form
    {
        private DateTimePicker dtpDate;
        private TextBox txtTitle;
        private CheckBox chkHalfDay;
        private CheckBox chkClosed;
        private Button btnAdd;
        private Button btnDelete;
        private DataGridView dgvHolidays;
        private Label lblStatus;

        public HolidayForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Yearly Holiday List";
            this.Size = new Size(760, 540);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblTitle = new Label();
            lblTitle.Text = "Admin Holiday Management";
            lblTitle.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.Size = new Size(360, 30);

            Label lblDate = new Label();
            lblDate.Text = "Date:";
            lblDate.Location = new Point(20, 60);
            lblDate.Size = new Size(60, 23);

            dtpDate = new DateTimePicker();
            dtpDate.Location = new Point(90, 57);
            dtpDate.Size = new Size(150, 23);
            dtpDate.Format = DateTimePickerFormat.Long;

            Label lblTitle2 = new Label();
            lblTitle2.Text = "Title / Reason:";
            lblTitle2.Location = new Point(255, 60);
            lblTitle2.Size = new Size(100, 23);

            txtTitle = new TextBox();
            txtTitle.Location = new Point(365, 57);
            txtTitle.Size = new Size(200, 23);

            chkHalfDay = new CheckBox();
            chkHalfDay.Text = "Half Day";
            chkHalfDay.Location = new Point(580, 60);
            chkHalfDay.Size = new Size(80, 23);

            chkClosed = new CheckBox();
            chkClosed.Text = "Closed";
            chkClosed.Location = new Point(665, 60);
            chkClosed.Size = new Size(70, 23);

            btnAdd = new Button();
            btnAdd.Text = "Add / Update Holiday";
            btnAdd.Location = new Point(20, 95);
            btnAdd.Size = new Size(160, 35);
            btnAdd.BackColor = Color.LightGreen;
            btnAdd.Click += new EventHandler(BtnAdd_Click);

            btnDelete = new Button();
            btnDelete.Text = "Delete Selected";
            btnDelete.Location = new Point(190, 95);
            btnDelete.Size = new Size(130, 35);
            btnDelete.Click += new EventHandler(BtnDelete_Click);

            dgvHolidays = new DataGridView();
            dgvHolidays.Location = new Point(20, 145);
            dgvHolidays.Size = new Size(710, 320);
            dgvHolidays.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvHolidays.ReadOnly = true;
            dgvHolidays.AllowUserToAddRows = false;
            dgvHolidays.AllowUserToDeleteRows = false;
            dgvHolidays.MultiSelect = false;
            dgvHolidays.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvHolidays.RowHeadersVisible = false;
            dgvHolidays.Columns.Add("Id", "ID");
            dgvHolidays.Columns.Add("Date", "Date");
            dgvHolidays.Columns.Add("Title", "Title");
            dgvHolidays.Columns.Add("HalfDay", "Half Day");
            dgvHolidays.Columns.Add("Closed", "Closed");
            dgvHolidays.Columns["Id"].Visible = false;

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(20, 475);
            lblStatus.Size = new Size(710, 23);

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Location = new Point(630, 475);
            btnClose.Size = new Size(100, 30);
            btnClose.DialogResult = DialogResult.Cancel;

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblDate);
            this.Controls.Add(dtpDate);
            this.Controls.Add(lblTitle2);
            this.Controls.Add(txtTitle);
            this.Controls.Add(chkHalfDay);
            this.Controls.Add(chkClosed);
            this.Controls.Add(btnAdd);
            this.Controls.Add(btnDelete);
            this.Controls.Add(dgvHolidays);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnClose);

            LoadHolidays();
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtTitle.Text.Trim()))
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Please enter a title for the holiday.";
                return;
            }

            try
            {
                var holidayService = new HolidayService(DatabaseService.ConnectionString);

                holidayService.AddHoliday(
                    dtpDate.Value.Date,
                    txtTitle.Text.Trim(),
                    chkHalfDay.Checked,
                    chkClosed.Checked);

                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = string.Format("Holiday saved for {0:yyyy-MM-dd}.", dtpDate.Value.Date);
                txtTitle.Clear();
                chkHalfDay.Checked = false;
                chkClosed.Checked = false;
                LoadHolidays();
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Could not save the holiday: " + ex.Message;
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvHolidays.SelectedRows.Count == 0)
            {
                lblStatus.ForeColor = Color.DarkOrange;
                lblStatus.Text = "Select a holiday row to delete.";
                return;
            }

            string dateText = Convert.ToString(dgvHolidays.SelectedRows[0].Cells["Date"].Value);
            DateTime date;

            if (!DateTime.TryParse(dateText, out date))
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "The selected row has an invalid date.";
                return;
            }

            DialogResult confirm = MessageBox.Show(
                string.Format("Delete the holiday on {0:yyyy-MM-dd}?", date),
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
                return;

            try
            {
                var holidayService = new HolidayService(DatabaseService.ConnectionString);
                bool deleted = holidayService.DeleteHoliday(date);

                lblStatus.ForeColor = deleted ? Color.Green : Color.DarkOrange;
                lblStatus.Text = deleted ? "Holiday deleted." : "No holiday was found for that date.";
                LoadHolidays();
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Could not delete the holiday: " + ex.Message;
            }
        }

        private void LoadHolidays()
        {
            dgvHolidays.Rows.Clear();

            try
            {
                var holidayService = new HolidayService(DatabaseService.ConnectionString);
                List<dynamic> holidays = holidayService.GetAllHolidays();

                foreach (dynamic holiday in holidays)
                {
                    dgvHolidays.Rows.Add(
                        Convert.ToString(holiday.Id),
                        Convert.ToString(holiday.HolidayDate),
                        Convert.ToString(holiday.Title),
                        Convert.ToInt64(holiday.IsHalfDay) == 1 ? "Yes" : "No",
                        Convert.ToInt64(holiday.IsClosed) == 1 ? "Yes" : "No");
                }

                lblStatus.ForeColor = Color.Black;
                lblStatus.Text = string.Format("Holidays on record: {0}", holidays.Count);
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Red;
                lblStatus.Text = "Could not load holidays: " + ex.Message;
            }
        }
    }
}
