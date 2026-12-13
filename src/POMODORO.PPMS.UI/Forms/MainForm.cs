using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.UI.Controls;

namespace POMODORO.PPMS.UI.Forms
{
    public partial class MainForm : Form
    {
        private MenuStrip menuStrip;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblUser;

        // Colourful left sidebar & in-page host
        private Panel pnlSidebar;
        private Panel pnlSidebarNav;
        private Panel pnlNavIndicator;
        private Timer _navAnimTimer;
        private int _targetIndicatorY = 8;
        private Label lblSidebarRole;
        private Panel pnlContentHost;
        private Panel pnlDashboardHome;
        private readonly List<Button> _navButtons = new List<Button>();
        private readonly Dictionary<string, Control> _pageCache = new Dictionary<string, Control>();
        private string _activePageKey = "Dashboard";

        private Button btnNavDashboard;
        private Button btnNavHistory;
        private Button btnNavReports;
        private Button btnNavTimer;
        private Button btnNavSync;
        private Button btnNavTemplates;
        private Button btnNavSchedule;
        private Button btnNavHolidays;
        private Button btnNavUsers;
        private Button btnNavAdminHub;
        private Button btnNavMiniBar;
        private Button btnNavLogout;

        // Shared dashboard header & colourful KPI cards
        private Panel pnlHeaderCard;
        private PictureBox picCompanyLogo;
        private Label lblLogoPlaceholder;
        private Label lblCompanyBanner;
        private Label lblWelcome;
        private Label lblRoleBadge;
        private Label lblTzLabel;
        private Label lblLiveClock;
        private ComboBox cboTimeZone;
        private Label lblClockStatus;
        private Button btnVerifyClock;
        private Button btnHeaderLogout;
        private AnimatedProgressBar progressDailyTarget;

        private Panel cardTiming;
        private Label lblKpiTimingVal;
        private Label lblKpiTimingSub;
        private Panel cardPoints;
        private Label lblKpiPointsVal;
        private Label lblKpiPointsSub;
        private Panel cardAnimal;
        private Label lblKpiAnimalVal;
        private Label lblKpiAnimalSub;
        private Panel cardWeekly;
        private Label lblKpiWeeklyVal;
        private Label lblKpiWeeklySub;

        // Tasks & in-page task creation (all roles — placed ABOVE Admin User Statistics)
        private Panel pnlTasksDashboard;
        private DataGridView dgvDashTasks;
        private Button btnDashToggleSubs;
        private Button btnViewHistory;
        private DataGridView dgvDashSubTasks;
        private NumericUpDown numDashActualMinutes;
        private CheckBox chkDashCompleteRework;
        private Button btnDashCompleteTask;
        private Button btnDashStartPomodoro;
        private Button btnDashCompleteSub;
        private GroupBox grpLoadStd;
        private TextBox txtDashFileRef;
        private ComboBox cboDashTemplate;
        private CheckBox chkDashTemplateRework;
        private Button btnDashLoadStd;
        private GroupBox grpAddCustom;
        private TextBox txtDashCustomTitle;
        private NumericUpDown numDashCustomReqMinutes;
        private TextBox txtDashCustomRef;
        private TextBox txtDashCustomSubTasks;
        private Button btnDashAddCustom;
        private Label lblDashStatus;

        // Admin dashboard section (placed BELOW My Tasks)
        private Panel pnlAdminDashboard;
        private DataGridView dgvAdminUsers;
        private Button btnAddNewUser;
        private Button btnManageUsers;
        private Label lblWeekdaySummary;
        private Label lblAdminTodayClock;
        private Button btnOpenHolidayList;
        private Button btnAddHolidayPlus;
        private Panel pnlInlineHoliday;
        private DateTimePicker dtpInlineHoliday;
        private TextBox txtInlineHolidayTitle;
        private CheckBox chkInlineHalfDay;
        private CheckBox chkInlineClosed;

        private bool _pulseFlip;
        private readonly HashSet<string> _firedShiftMarkers = new HashSet<string>();
        private FloatingTaskBarForm _floatingBar;
        private Timer clockTimer;
        private int _clockTickCounter;
        private bool _isClockTampered;
        private bool _subTasksExpanded;
        private bool isLoggedIn = false;
        private string loggedInUser = string.Empty;
        private bool _loadingTimeZones = false;

        public MainForm()
        {
            _subTasksExpanded = true;
            _isClockTampered = false;
            _clockTickCounter = 0;
            InitializeComponent();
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

        private class TimeZoneOption
        {
            public string Id { get; set; }
            public string DisplayName { get; set; }

            public override string ToString()
            {
                return DisplayName;
            }
        }

        private void InitializeComponent()
        {
            this.Text = "POMODORO PPMS - Productivity & Performance Workspace";
            this.Size = new Size(1366, 768);
            this.MinimumSize = new Size(1024, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = AppTheme.PageBg;
            try { this.Icon = CompanyLogoHelper.GetApplicationOrCompanyIcon(); } catch { }

            BuildMenus();
            BuildSidebar();

            statusStrip = new StatusStrip();
            lblUser = new ToolStripStatusLabel("User: Not logged in");
            statusStrip.Items.Add(lblUser);

            pnlContentHost = new Panel();
            pnlContentHost.Dock = DockStyle.Fill;
            pnlContentHost.BackColor = AppTheme.PageBg;

            pnlDashboardHome = new Panel();
            pnlDashboardHome.Dock = DockStyle.Fill;
            pnlDashboardHome.BackColor = AppTheme.PageBg;
            pnlDashboardHome.AutoScroll = true;
            pnlDashboardHome.Resize += new EventHandler((s, e) => LayoutDashboardSections());

            BuildHeaderSection();
            BuildTasksSection();
            BuildAdminSection();

            _pageCache["Dashboard"] = pnlDashboardHome;
            pnlContentHost.Controls.Add(pnlDashboardHome);

            clockTimer = new Timer();
            clockTimer.Interval = 1000;
            clockTimer.Tick += new EventHandler(ClockTimer_Tick);

            this.Controls.Add(pnlContentHost);
            this.Controls.Add(pnlSidebar);
            this.Controls.Add(statusStrip);
            this.MainMenuStrip = menuStrip;
            this.Controls.Add(menuStrip);

            UpdateMenuState(false);
        }

        private void BuildMenus()
        {
            menuStrip = new MenuStrip();

            ToolStripMenuItem mnuFile = new ToolStripMenuItem("File");
            ToolStripMenuItem mnuImportExport = new ToolStripMenuItem("Encrypted Import / Export");
            mnuImportExport.Click += new EventHandler((s, e) => NavigateTo("Sync"));
            ToolStripMenuItem mnuLogout = new ToolStripMenuItem("Log Out");
            mnuLogout.Click += new EventHandler(MnuLogout_Click);
            ToolStripMenuItem mnuExit = new ToolStripMenuItem("Exit");
            mnuExit.Click += new EventHandler(MnuExit_Click);
            mnuFile.DropDownItems.Add(mnuImportExport);
            mnuFile.DropDownItems.Add(new ToolStripSeparator());
            mnuFile.DropDownItems.Add(mnuLogout);
            mnuFile.DropDownItems.Add(mnuExit);

            ToolStripMenuItem mnuAdmin = new ToolStripMenuItem("Admin");
            ToolStripMenuItem mnuAdminPanel = new ToolStripMenuItem("Company, Medals, Rewards & Audit");
            ToolStripMenuItem mnuUsers = new ToolStripMenuItem("User Management");
            ToolStripMenuItem mnuTasks = new ToolStripMenuItem("Standard Task Templates");
            ToolStripMenuItem mnuHoliday = new ToolStripMenuItem("Yearly Holiday List");
            ToolStripMenuItem mnuSchedule = new ToolStripMenuItem("Weekday Schedule");
            ToolStripMenuItem mnuReports = new ToolStripMenuItem("Detailed Reports");
            mnuAdmin.DropDownItems.AddRange(new ToolStripItem[]
            {
                mnuAdminPanel, new ToolStripSeparator(), mnuUsers, mnuTasks, mnuHoliday, mnuSchedule, mnuReports
            });

            mnuAdminPanel.Click += new EventHandler((s, e) => NavigateTo("AdminHub"));
            mnuUsers.Click += new EventHandler((s, e) => NavigateTo("Users"));
            mnuTasks.Click += new EventHandler((s, e) => NavigateTo("Templates"));
            mnuHoliday.Click += new EventHandler((s, e) => NavigateTo("Holidays"));
            mnuSchedule.Click += new EventHandler((s, e) => NavigateTo("Schedule"));
            mnuReports.Click += new EventHandler((s, e) => NavigateTo("Reports"));

            ToolStripMenuItem mnuTasksWorkspace = new ToolStripMenuItem("Tasks");
            ToolStripMenuItem mnuDash = new ToolStripMenuItem("Dashboard Home");
            ToolStripMenuItem mnuHistory = new ToolStripMenuItem("My Task Completion History");
            ToolStripMenuItem mnuMiniBar = new ToolStripMenuItem("Toggle Floating Mini Task Bar");
            mnuDash.Click += new EventHandler((s, e) => NavigateTo("Dashboard"));
            mnuHistory.Click += new EventHandler((s, e) => NavigateTo("History"));
            mnuMiniBar.Click += new EventHandler(BtnNavMiniBar_Click);
            mnuTasksWorkspace.DropDownItems.AddRange(new ToolStripItem[] { mnuDash, mnuHistory, mnuMiniBar });

            ToolStripMenuItem mnuPomodoro = new ToolStripMenuItem("Pomodoro");
            ToolStripMenuItem mnuTimer = new ToolStripMenuItem("Dual Timer & Pomodoro");
            mnuTimer.Click += new EventHandler((s, e) => NavigateTo("Timer"));
            mnuPomodoro.DropDownItems.Add(mnuTimer);

            ToolStripMenuItem mnuHelp = new ToolStripMenuItem("Help");
            ToolStripMenuItem mnuAbout = new ToolStripMenuItem("About");
            mnuAbout.Click += new EventHandler(MnuAbout_Click);
            mnuHelp.DropDownItems.Add(mnuAbout);

            menuStrip.Items.AddRange(new ToolStripItem[] { mnuFile, mnuAdmin, mnuTasksWorkspace, mnuPomodoro, mnuHelp });
        }

        private void BuildSidebar()
        {
            pnlSidebar = new Panel();
            pnlSidebar.Dock = DockStyle.Left;
            pnlSidebar.Width = 216;
            pnlSidebar.BackColor = AppTheme.SidebarBg;

            Panel pnlSidebarHeader = new Panel();
            pnlSidebarHeader.Dock = DockStyle.Top;
            pnlSidebarHeader.Height = 68;
            pnlSidebarHeader.BackColor = AppTheme.HeaderDark;

            Label lblBrand = new Label();
            lblBrand.Text = "POMODORO PPMS";
            lblBrand.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblBrand.ForeColor = Color.White;
            lblBrand.Location = new Point(12, 10);
            lblBrand.Size = new Size(192, 24);

            lblSidebarRole = new Label();
            lblSidebarRole.Text = "Role: Guest";
            lblSidebarRole.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblSidebarRole.ForeColor = Color.FromArgb(147, 197, 253);
            lblSidebarRole.Location = new Point(12, 36);
            lblSidebarRole.Size = new Size(192, 22);
            lblSidebarRole.AutoEllipsis = true;

            pnlSidebarHeader.Controls.Add(lblBrand);
            pnlSidebarHeader.Controls.Add(lblSidebarRole);

            pnlSidebarNav = new Panel();
            pnlSidebarNav.Dock = DockStyle.Fill;
            pnlSidebarNav.BackColor = AppTheme.SidebarBg;
            pnlSidebarNav.AutoScroll = true;

            pnlNavIndicator = new Panel();
            pnlNavIndicator.Size = new Size(4, 34);
            pnlNavIndicator.Location = new Point(4, 8);
            pnlNavIndicator.BackColor = Color.FromArgb(56, 189, 248);
            pnlSidebarNav.Controls.Add(pnlNavIndicator);

            _navAnimTimer = new Timer();
            _navAnimTimer.Interval = 16;
            _navAnimTimer.Tick += new EventHandler(NavAnimTimer_Tick);

            int y = 8;
            btnNavDashboard = AddSidebarButton("  Dashboard Home", "Dashboard", ref y);
            btnNavHistory = AddSidebarButton("  Task History & Ledger", "History", ref y);
            btnNavReports = AddSidebarButton("  Detailed Reports", "Reports", ref y);
            btnNavTimer = AddSidebarButton("  Dual Timer & Pomodoro", "Timer", ref y);
            btnNavSync = AddSidebarButton("  Import / Export Sync", "Sync", ref y);

            y += 8;
            btnNavTemplates = AddSidebarButton("  Standard Templates", "Templates", ref y);
            btnNavSchedule = AddSidebarButton("  Weekday Schedule", "Schedule", ref y);
            btnNavHolidays = AddSidebarButton("  Holiday Calendar", "Holidays", ref y);
            btnNavUsers = AddSidebarButton("  Users & Employees", "Users", ref y);
            btnNavAdminHub = AddSidebarButton("  Admin, Medals & Emojis", "AdminHub", ref y);

            Panel pnlSidebarFooter = new Panel();
            pnlSidebarFooter.Dock = DockStyle.Bottom;
            pnlSidebarFooter.Height = 86;
            pnlSidebarFooter.BackColor = AppTheme.HeaderDark;

            btnNavMiniBar = new Button();
            btnNavMiniBar.Text = "  Mini Task Bar (On Top)";
            btnNavMiniBar.Location = new Point(10, 8);
            btnNavMiniBar.Size = new Size(196, 32);
            btnNavMiniBar.TextAlign = ContentAlignment.MiddleLeft;
            AppTheme.StyleButton(btnNavMiniBar, AppTheme.TealAccent, Color.White);
            btnNavMiniBar.Click += new EventHandler(BtnNavMiniBar_Click);

            btnNavLogout = new Button();
            btnNavLogout.Text = "  Log Out / Sign Out";
            btnNavLogout.Location = new Point(10, 46);
            btnNavLogout.Size = new Size(196, 32);
            btnNavLogout.TextAlign = ContentAlignment.MiddleLeft;
            AppTheme.StyleButton(btnNavLogout, AppTheme.CoralRed, Color.White);
            btnNavLogout.Click += new EventHandler(MnuLogout_Click);

            pnlSidebarFooter.Controls.Add(btnNavMiniBar);
            pnlSidebarFooter.Controls.Add(btnNavLogout);

            // WinForms docks in reverse Z-order: Fill first, Top & Bottom after
            pnlSidebar.Controls.Add(pnlSidebarNav);
            pnlSidebar.Controls.Add(pnlSidebarFooter);
            pnlSidebar.Controls.Add(pnlSidebarHeader);
        }

        private Button AddSidebarButton(string text, string pageKey, ref int y)
        {
            var btn = new Button();
            btn.Text = text;
            btn.Tag = pageKey;
            btn.Location = new Point(10, y);
            btn.Size = new Size(196, 34);
            btn.TextAlign = ContentAlignment.MiddleLeft;
            AppTheme.StyleButton(btn, AppTheme.SidebarBg, Color.White);
            btn.Click += new EventHandler(SidebarButton_Click);
            pnlSidebarNav.Controls.Add(btn);
            _navButtons.Add(btn);
            y += 38;
            return btn;
        }

        private void NavAnimTimer_Tick(object sender, EventArgs e)
        {
            if (pnlNavIndicator == null)
                return;

            int diff = _targetIndicatorY - pnlNavIndicator.Top;
            if (Math.Abs(diff) <= 2)
            {
                pnlNavIndicator.Top = _targetIndicatorY;
                _navAnimTimer.Stop();
            }
            else
            {
                pnlNavIndicator.Top += (int)Math.Ceiling(diff * 0.35);
                if (diff < 0 && pnlNavIndicator.Top < _targetIndicatorY)
                    pnlNavIndicator.Top = _targetIndicatorY;
            }
        }

        private void SidebarButton_Click(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            if (btn == null || btn.Tag == null)
                return;
            NavigateTo(Convert.ToString(btn.Tag));
        }

        private void BuildHeaderSection()
        {
            pnlHeaderCard = new Panel();
            pnlHeaderCard.Location = new Point(14, 12);
            pnlHeaderCard.Size = new Size(1090, 236);
            pnlHeaderCard.BackColor = Color.White;
            pnlHeaderCard.BorderStyle = BorderStyle.FixedSingle;

            // 100px x 100px smaller company logo on Dashboard
            picCompanyLogo = new PictureBox();
            picCompanyLogo.Location = new Point(12, 12);
            picCompanyLogo.Size = new Size(100, 100);
            picCompanyLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picCompanyLogo.BorderStyle = BorderStyle.FixedSingle;
            picCompanyLogo.BackColor = Color.WhiteSmoke;
            picCompanyLogo.Visible = false;

            lblLogoPlaceholder = new Label();
            lblLogoPlaceholder.Text = "Logo\n100x100";
            lblLogoPlaceholder.Location = new Point(16, 40);
            lblLogoPlaceholder.Size = new Size(92, 42);
            lblLogoPlaceholder.TextAlign = ContentAlignment.MiddleCenter;
            lblLogoPlaceholder.ForeColor = AppTheme.MutedText;
            lblLogoPlaceholder.BackColor = Color.WhiteSmoke;
            lblLogoPlaceholder.Font = new Font("Segoe UI", 8.5f);
            lblLogoPlaceholder.Visible = false;

            lblCompanyBanner = new Label();
            lblCompanyBanner.Text = string.Empty;
            lblCompanyBanner.Location = new Point(124, 10);
            lblCompanyBanner.Size = new Size(460, 28);
            lblCompanyBanner.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            lblCompanyBanner.ForeColor = AppTheme.HeaderDark;
            lblCompanyBanner.AutoEllipsis = true;

            lblWelcome = new Label();
            lblWelcome.Text = "Welcome to POMODORO PPMS — Please sign in.";
            lblWelcome.Location = new Point(124, 42);
            lblWelcome.Size = new Size(460, 22);
            lblWelcome.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lblWelcome.ForeColor = AppTheme.SlateText;
            lblWelcome.AutoEllipsis = true;

            lblRoleBadge = new Label();
            lblRoleBadge.Text = "Role: Guest";
            lblRoleBadge.Location = new Point(124, 68);
            lblRoleBadge.Size = new Size(155, 22);
            lblRoleBadge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblRoleBadge.BackColor = AppTheme.PrimaryBlue;
            lblRoleBadge.ForeColor = Color.White;
            lblRoleBadge.TextAlign = ContentAlignment.MiddleCenter;

            lblTzLabel = new Label();
            lblTzLabel.Text = "Time Zone:";
            lblTzLabel.Location = new Point(288, 70);
            lblTzLabel.Size = new Size(70, 20);
            lblTzLabel.ForeColor = AppTheme.MutedText;

            cboTimeZone = new ComboBox();
            cboTimeZone.Location = new Point(360, 67);
            cboTimeZone.Size = new Size(240, 23);
            cboTimeZone.DropDownStyle = ComboBoxStyle.DropDownList;
            cboTimeZone.SelectedIndexChanged += new EventHandler(CboTimeZone_SelectedIndexChanged);

            progressDailyTarget = new AnimatedProgressBar();
            progressDailyTarget.Location = new Point(124, 96);
            progressDailyTarget.Size = new Size(476, 16);
            progressDailyTarget.MaxValue = 110;
            progressDailyTarget.OverlayText = "Daily Standard Work Target: 0%";

            lblLiveClock = new Label();
            lblLiveClock.Text = "Local: -- | Internet UTC: --";
            lblLiveClock.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            lblLiveClock.ForeColor = AppTheme.SlateText;
            lblLiveClock.Location = new Point(615, 12);
            lblLiveClock.Size = new Size(460, 22);
            lblLiveClock.TextAlign = ContentAlignment.MiddleRight;

            lblClockStatus = new Label();
            lblClockStatus.Text = "Clock Check: Pending";
            lblClockStatus.Location = new Point(615, 38);
            lblClockStatus.Size = new Size(460, 28);
            lblClockStatus.BackColor = Color.AliceBlue;
            lblClockStatus.ForeColor = AppTheme.PrimaryBlue;
            lblClockStatus.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblClockStatus.TextAlign = ContentAlignment.MiddleCenter;

            btnVerifyClock = new Button();
            btnVerifyClock.Text = "Verify System & Online Clock";
            btnVerifyClock.Location = new Point(745, 72);
            btnVerifyClock.Size = new Size(210, 28);
            AppTheme.StyleButton(btnVerifyClock, AppTheme.SidebarBg, Color.White);
            btnVerifyClock.Click += new EventHandler(BtnVerifyClock_Click);

            btnHeaderLogout = new Button();
            btnHeaderLogout.Text = "Log Out";
            btnHeaderLogout.Location = new Point(963, 72);
            btnHeaderLogout.Size = new Size(112, 28);
            AppTheme.StyleButton(btnHeaderLogout, AppTheme.CoralRed, Color.White);
            btnHeaderLogout.Click += new EventHandler(MnuLogout_Click);

            // 4 colourful KPI cards aligned across one interactive row
            cardTiming = AppTheme.CreateKpiCard("TODAY TARGET & TIME", AppTheme.PrimaryBlue, Color.FromArgb(239, 246, 255),
                new Point(12, 126), new Size(260, 96), out lblKpiTimingVal, out lblKpiTimingSub);

            cardPoints = AppTheme.CreateKpiCard("POINTS & CAREER RANK", AppTheme.EmeraldGreen, Color.FromArgb(236, 253, 245),
                new Point(280, 126), new Size(260, 96), out lblKpiPointsVal, out lblKpiPointsSub);

            cardAnimal = AppTheme.CreateKpiCard("DAILY PERFORMANCE & ADVICE", AppTheme.AmberGold, Color.FromArgb(255, 251, 235),
                new Point(548, 126), new Size(260, 96), out lblKpiAnimalVal, out lblKpiAnimalSub);

            cardWeekly = AppTheme.CreateKpiCard("WEEKLY ACHIEVEMENTS & MEDALS", AppTheme.VioletAccent, Color.FromArgb(245, 243, 255),
                new Point(816, 126), new Size(260, 96), out lblKpiWeeklyVal, out lblKpiWeeklySub);

            AttachKpiClick(cardTiming, "History");
            AttachKpiClick(cardPoints, "History");
            AttachKpiClick(cardAnimal, "Reports");
            AttachKpiClick(cardWeekly, "Reports");

            pnlHeaderCard.Controls.Add(picCompanyLogo);
            pnlHeaderCard.Controls.Add(lblLogoPlaceholder);
            pnlHeaderCard.Controls.Add(lblCompanyBanner);
            pnlHeaderCard.Controls.Add(lblWelcome);
            pnlHeaderCard.Controls.Add(lblRoleBadge);
            pnlHeaderCard.Controls.Add(lblTzLabel);
            pnlHeaderCard.Controls.Add(cboTimeZone);
            pnlHeaderCard.Controls.Add(progressDailyTarget);
            pnlHeaderCard.Controls.Add(lblLiveClock);
            pnlHeaderCard.Controls.Add(lblClockStatus);
            pnlHeaderCard.Controls.Add(btnVerifyClock);
            pnlHeaderCard.Controls.Add(btnHeaderLogout);
            pnlHeaderCard.Controls.Add(cardTiming);
            pnlHeaderCard.Controls.Add(cardPoints);
            pnlHeaderCard.Controls.Add(cardAnimal);
            pnlHeaderCard.Controls.Add(cardWeekly);
            lblLogoPlaceholder.BringToFront();

            pnlDashboardHome.Controls.Add(pnlHeaderCard);
        }

        private void AttachKpiClick(Panel card, string targetPageKey)
        {
            EventHandler handler = new EventHandler(delegate(object s, EventArgs e) { NavigateTo(targetPageKey); });
            card.Click += handler;
            foreach (Control c in card.Controls)
                c.Click += handler;
        }

        private void BuildTasksSection()
        {
            pnlTasksDashboard = new Panel();
            pnlTasksDashboard.Location = new Point(14, 234);
            pnlTasksDashboard.Size = new Size(1090, 422);
            pnlTasksDashboard.Visible = false;

            Label lblMyTasks = new Label();
            lblMyTasks.Text = "MY TASKS (Required / Standard Time & Remaining Time) & SUB-TASKS";
            lblMyTasks.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblMyTasks.ForeColor = AppTheme.HeaderDark;
            lblMyTasks.Location = new Point(0, 4);
            lblMyTasks.Size = new Size(560, 24);

            btnDashToggleSubs = new Button { Text = "Collapse Sub-Tasks", Location = new Point(650, 0), Size = new Size(150, 26) };
            AppTheme.StyleButton(btnDashToggleSubs, AppTheme.SidebarHover, Color.White);
            btnDashToggleSubs.Click += new EventHandler(BtnDashToggleSubs_Click);

            btnViewHistory = new Button { Text = "Completion Details & History", Location = new Point(810, 0), Size = new Size(200, 26) };
            AppTheme.StyleButton(btnViewHistory, AppTheme.PrimaryBlue, Color.White);
            btnViewHistory.Click += new EventHandler((s, e) => NavigateTo("History"));

            dgvDashTasks = new DataGridView();
            dgvDashTasks.Location = new Point(0, 30);
            dgvDashTasks.Size = new Size(640, 175);
            dgvDashTasks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvDashTasks.ReadOnly = true;
            dgvDashTasks.AllowUserToAddRows = false;
            dgvDashTasks.AllowUserToDeleteRows = false;
            dgvDashTasks.MultiSelect = false;
            dgvDashTasks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDashTasks.RowHeadersVisible = false;
            dgvDashTasks.Columns.Add("Id", "ID");
            dgvDashTasks.Columns.Add("FileReferenceNumber", "File Ref");
            dgvDashTasks.Columns.Add("TaskTitle", "Task");
            dgvDashTasks.Columns.Add("StandardTimeMinutes", "Req (m)");
            dgvDashTasks.Columns.Add("ActualTimeMinutes", "Act (m)");
            dgvDashTasks.Columns.Add("RemainingTimeMinutes", "Rem (m)");
            dgvDashTasks.Columns.Add("Status", "Status");
            dgvDashTasks.Columns.Add("IsRework", "Rework");
            dgvDashTasks.Columns["Id"].Visible = false;
            dgvDashTasks.SelectionChanged += new EventHandler(DgvDashTasks_SelectionChanged);
            dgvDashTasks.CellDoubleClick += new DataGridViewCellEventHandler((s, e) => { if (e.RowIndex >= 0) NavigateTo("Timer"); });
            AppTheme.StyleGrid(dgvDashTasks);

            dgvDashSubTasks = new DataGridView();
            dgvDashSubTasks.Location = new Point(650, 30);
            dgvDashSubTasks.Size = new Size(440, 175);
            dgvDashSubTasks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvDashSubTasks.ReadOnly = true;
            dgvDashSubTasks.AllowUserToAddRows = false;
            dgvDashSubTasks.AllowUserToDeleteRows = false;
            dgvDashSubTasks.MultiSelect = false;
            dgvDashSubTasks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDashSubTasks.RowHeadersVisible = false;
            dgvDashSubTasks.Columns.Add("Id", "ID");
            dgvDashSubTasks.Columns.Add("SortOrder", "#");
            dgvDashSubTasks.Columns.Add("SubTaskName", "Sub-Task");
            dgvDashSubTasks.Columns.Add("StandardTimeMinutes", "Req (m)");
            dgvDashSubTasks.Columns.Add("ActualTimeMinutes", "Act (m)");
            dgvDashSubTasks.Columns.Add("Status", "Status");
            dgvDashSubTasks.Columns["Id"].Visible = false;
            dgvDashSubTasks.Columns["SortOrder"].FillWeight = 12;
            AppTheme.StyleGrid(dgvDashSubTasks);

            Label lblAct = new Label { Text = "Actual Min:", Location = new Point(0, 216), Size = new Size(72, 22) };
            numDashActualMinutes = new NumericUpDown { Location = new Point(76, 213), Size = new Size(68, 23), Minimum = 0, Maximum = 1440, Value = 20 };
            chkDashCompleteRework = new CheckBox { Text = "Rework (0 pts)", Location = new Point(152, 215), Size = new Size(115, 22) };

            btnDashCompleteTask = new Button { Text = "Complete Selected Task", Location = new Point(275, 210), Size = new Size(175, 28) };
            AppTheme.StyleButton(btnDashCompleteTask, AppTheme.EmeraldGreen, Color.White);
            btnDashCompleteTask.Click += new EventHandler(BtnDashCompleteTask_Click);

            btnDashStartPomodoro = new Button { Text = "Focus in Pomodoro", Location = new Point(458, 210), Size = new Size(162, 28) };
            AppTheme.StyleButton(btnDashStartPomodoro, AppTheme.VioletAccent, Color.White);
            btnDashStartPomodoro.Click += new EventHandler((s, e) => NavigateTo("Timer"));

            btnDashCompleteSub = new Button { Text = "Complete Selected Sub-Task", Location = new Point(650, 210), Size = new Size(195, 28) };
            AppTheme.StyleButton(btnDashCompleteSub, AppTheme.PrimaryBlue, Color.White);
            btnDashCompleteSub.Click += new EventHandler(BtnDashCompleteSubTask_Click);

            grpLoadStd = new GroupBox();
            grpLoadStd.Text = "In-Page Task Creation — Standard Template Task (File Reference)";
            grpLoadStd.BackColor = Color.White;
            grpLoadStd.Location = new Point(0, 246);
            grpLoadStd.Size = new Size(538, 126);

            Label lblFile = new Label { Text = "File / Ref No *:", Location = new Point(12, 26), Size = new Size(92, 22) };
            txtDashFileRef = new TextBox { Location = new Point(108, 23), Size = new Size(195, 23) };
            chkDashTemplateRework = new CheckBox { Text = "Rework (0 pts)", Location = new Point(312, 25), Size = new Size(125, 22) };
            Label lblTpl = new Label { Text = "Template:", Location = new Point(12, 60), Size = new Size(92, 22) };
            cboDashTemplate = new ComboBox { Location = new Point(108, 57), Size = new Size(255, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            btnDashLoadStd = new Button { Text = "Load Standard Task", Location = new Point(372, 55), Size = new Size(152, 28) };
            AppTheme.StyleButton(btnDashLoadStd, AppTheme.EmeraldGreen, Color.White);
            btnDashLoadStd.Click += new EventHandler(BtnDashLoadStdTask_Click);
            Label lblTplNote = new Label { Text = "Standard templates are read-only for Users and earn File & Career points.", ForeColor = AppTheme.MutedText, Location = new Point(12, 92), Size = new Size(512, 20) };

            grpLoadStd.Controls.Add(lblFile);
            grpLoadStd.Controls.Add(txtDashFileRef);
            grpLoadStd.Controls.Add(chkDashTemplateRework);
            grpLoadStd.Controls.Add(lblTpl);
            grpLoadStd.Controls.Add(cboDashTemplate);
            grpLoadStd.Controls.Add(btnDashLoadStd);
            grpLoadStd.Controls.Add(lblTplNote);

            grpAddCustom = new GroupBox();
            grpAddCustom.Text = "In-Page Task Creation — Custom Task & Sub-Tasks (Non-Countable, Tracked in Reports)";
            grpAddCustom.BackColor = Color.White;
            grpAddCustom.Location = new Point(550, 246);
            grpAddCustom.Size = new Size(540, 126);

            Label lblCTitle = new Label { Text = "Task Title *:", Location = new Point(12, 26), Size = new Size(76, 22) };
            txtDashCustomTitle = new TextBox { Location = new Point(92, 23), Size = new Size(175, 23) };
            Label lblCReq = new Label { Text = "Req (m):", Location = new Point(272, 26), Size = new Size(54, 22) };
            numDashCustomReqMinutes = new NumericUpDown { Location = new Point(328, 23), Size = new Size(60, 23), Minimum = 0, Maximum = 1440, Value = 15 };
            Label lblCRef = new Label { Text = "Ref:", Location = new Point(394, 26), Size = new Size(30, 22) };
            txtDashCustomRef = new TextBox { Location = new Point(426, 23), Size = new Size(100, 23) };
            Label lblCSubs = new Label { Text = "Sub-Tasks:", Location = new Point(12, 60), Size = new Size(76, 22) };
            txtDashCustomSubTasks = new TextBox { Location = new Point(92, 57), Size = new Size(272, 23) };
            btnDashAddCustom = new Button { Text = "Add Custom Task", Location = new Point(374, 55), Size = new Size(152, 28) };
            AppTheme.StyleButton(btnDashAddCustom, AppTheme.PrimaryBlue, Color.White);
            btnDashAddCustom.Click += new EventHandler(BtnDashAddCustomTask_Click);
            Label lblCNote = new Label { Text = "Comma-separated sub-tasks allowed. Required & completion minutes appear in reports (0 pts).", ForeColor = AppTheme.MutedText, Location = new Point(12, 92), Size = new Size(515, 20) };

            grpAddCustom.Controls.Add(lblCTitle);
            grpAddCustom.Controls.Add(txtDashCustomTitle);
            grpAddCustom.Controls.Add(lblCReq);
            grpAddCustom.Controls.Add(numDashCustomReqMinutes);
            grpAddCustom.Controls.Add(lblCRef);
            grpAddCustom.Controls.Add(txtDashCustomRef);
            grpAddCustom.Controls.Add(lblCSubs);
            grpAddCustom.Controls.Add(txtDashCustomSubTasks);
            grpAddCustom.Controls.Add(btnDashAddCustom);
            grpAddCustom.Controls.Add(lblCNote);

            lblDashStatus = new Label();
            lblDashStatus.Text = "Ready";
            lblDashStatus.Location = new Point(0, 380);
            lblDashStatus.Size = new Size(1090, 22);

            pnlTasksDashboard.Controls.Add(lblMyTasks);
            pnlTasksDashboard.Controls.Add(btnDashToggleSubs);
            pnlTasksDashboard.Controls.Add(btnViewHistory);
            pnlTasksDashboard.Controls.Add(dgvDashTasks);
            pnlTasksDashboard.Controls.Add(dgvDashSubTasks);
            pnlTasksDashboard.Controls.Add(lblAct);
            pnlTasksDashboard.Controls.Add(numDashActualMinutes);
            pnlTasksDashboard.Controls.Add(chkDashCompleteRework);
            pnlTasksDashboard.Controls.Add(btnDashCompleteTask);
            pnlTasksDashboard.Controls.Add(btnDashStartPomodoro);
            pnlTasksDashboard.Controls.Add(btnDashCompleteSub);
            pnlTasksDashboard.Controls.Add(grpLoadStd);
            pnlTasksDashboard.Controls.Add(grpAddCustom);
            pnlTasksDashboard.Controls.Add(lblDashStatus);

            pnlDashboardHome.Controls.Add(pnlTasksDashboard);
        }

        private void BuildAdminSection()
        {
            pnlAdminDashboard = new Panel();
            pnlAdminDashboard.Location = new Point(14, 666);
            pnlAdminDashboard.Size = new Size(1090, 355);
            pnlAdminDashboard.BorderStyle = BorderStyle.FixedSingle;
            pnlAdminDashboard.BackColor = Color.White;
            pnlAdminDashboard.Visible = false;

            Label lblUsersHeader = new Label();
            lblUsersHeader.Text = "USER LIST & STATISTICS (Click any user to view Detailed Report in-page)";
            lblUsersHeader.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lblUsersHeader.ForeColor = AppTheme.HeaderDark;
            lblUsersHeader.Location = new Point(12, 10);
            lblUsersHeader.Size = new Size(640, 24);

            btnAddNewUser = new Button { Text = "+ New Employee", Location = new Point(775, 8), Size = new Size(145, 28) };
            AppTheme.StyleButton(btnAddNewUser, AppTheme.EmeraldGreen, Color.White);
            btnAddNewUser.Click += new EventHandler(BtnAdminAddEmployee_Click);

            btnManageUsers = new Button { Text = "Manage Users", Location = new Point(930, 8), Size = new Size(145, 28) };
            AppTheme.StyleButton(btnManageUsers, AppTheme.PrimaryBlue, Color.White);
            btnManageUsers.Click += new EventHandler((s, e) => NavigateTo("Users"));

            dgvAdminUsers = new DataGridView();
            dgvAdminUsers.Location = new Point(12, 42);
            dgvAdminUsers.Size = new Size(1063, 140);
            dgvAdminUsers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvAdminUsers.ReadOnly = true;
            dgvAdminUsers.AllowUserToAddRows = false;
            dgvAdminUsers.AllowUserToDeleteRows = false;
            dgvAdminUsers.MultiSelect = false;
            dgvAdminUsers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvAdminUsers.RowHeadersVisible = false;
            dgvAdminUsers.Columns.Add("EmployeeId", "ID");
            dgvAdminUsers.Columns.Add("UserName", "USER NAME");
            dgvAdminUsers.Columns.Add("Designation", "DESIGNATION");
            dgvAdminUsers.Columns.Add("AveragePerformance", "AVERAGE PERFORMANCE %");
            dgvAdminUsers.Columns.Add("AchievementCount", "ACHIEVEMENT");
            dgvAdminUsers.Columns.Add("UserEmoji", "USER Emoji");
            dgvAdminUsers.Columns.Add("TotalFiles", "Total Files");
            dgvAdminUsers.Columns["EmployeeId"].Visible = false;
            dgvAdminUsers.CellClick += new DataGridViewCellEventHandler(DgvAdminUsers_CellClick);
            AppTheme.StyleGrid(dgvAdminUsers);

            Button btnTplMaker = new Button { Text = "Standard Templates", Location = new Point(12, 192), Size = new Size(185, 30) };
            AppTheme.StyleButton(btnTplMaker, AppTheme.PrimaryBlue, Color.White);
            btnTplMaker.Click += new EventHandler((s, e) => NavigateTo("Templates"));

            Button btnWeekdaySched = new Button { Text = "Weekday Schedule", Location = new Point(206, 192), Size = new Size(185, 30) };
            AppTheme.StyleButton(btnWeekdaySched, AppTheme.TealAccent, Color.White);
            btnWeekdaySched.Click += new EventHandler((s, e) => NavigateTo("Schedule"));

            lblWeekdaySummary = new Label();
            lblWeekdaySummary.Text = "Weekly Working Days: --";
            lblWeekdaySummary.Location = new Point(402, 198);
            lblWeekdaySummary.Size = new Size(670, 22);
            lblWeekdaySummary.ForeColor = AppTheme.SlateText;

            lblAdminTodayClock = new Label();
            lblAdminTodayClock.Text = string.Format("Today: {0:yyyy-MM-dd HH:mm:ss}", DateTime.Now);
            lblAdminTodayClock.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblAdminTodayClock.Location = new Point(12, 234);
            lblAdminTodayClock.Size = new Size(460, 24);

            btnOpenHolidayList = new Button { Text = "Holiday Calendar", Location = new Point(770, 230), Size = new Size(160, 28) };
            AppTheme.StyleButton(btnOpenHolidayList, AppTheme.SidebarHover, Color.White);
            btnOpenHolidayList.Click += new EventHandler((s, e) => NavigateTo("Holidays"));

            btnAddHolidayPlus = new Button { Text = "Add Holiday+", Location = new Point(940, 230), Size = new Size(135, 28) };
            AppTheme.StyleButton(btnAddHolidayPlus, AppTheme.AmberGold, Color.White);
            btnAddHolidayPlus.Click += new EventHandler(BtnToggleInlineHoliday_Click);

            pnlInlineHoliday = new Panel();
            pnlInlineHoliday.Location = new Point(12, 264);
            pnlInlineHoliday.Size = new Size(1063, 42);
            pnlInlineHoliday.BorderStyle = BorderStyle.FixedSingle;
            pnlInlineHoliday.BackColor = Color.FromArgb(255, 251, 235);
            pnlInlineHoliday.Visible = false;

            Label lblHDate = new Label { Text = "Date:", Location = new Point(8, 11), Size = new Size(42, 20) };
            dtpInlineHoliday = new DateTimePicker { Location = new Point(54, 8), Size = new Size(150, 23), Format = DateTimePickerFormat.Short };
            Label lblHTitle = new Label { Text = "Title / Comments:", Location = new Point(215, 11), Size = new Size(115, 20) };
            txtInlineHolidayTitle = new TextBox { Location = new Point(335, 8), Size = new Size(320, 23) };
            chkInlineHalfDay = new CheckBox { Text = "Half Day", Location = new Point(670, 10), Size = new Size(85, 22) };
            chkInlineClosed = new CheckBox { Text = "Close", Location = new Point(760, 10), Size = new Size(70, 22) };
            Button btnSaveInlineHoliday = new Button { Text = "Save Holiday", Location = new Point(845, 6), Size = new Size(130, 28) };
            AppTheme.StyleButton(btnSaveInlineHoliday, AppTheme.EmeraldGreen, Color.White);
            btnSaveInlineHoliday.Click += new EventHandler(BtnSaveInlineHoliday_Click);

            pnlInlineHoliday.Controls.Add(lblHDate);
            pnlInlineHoliday.Controls.Add(dtpInlineHoliday);
            pnlInlineHoliday.Controls.Add(lblHTitle);
            pnlInlineHoliday.Controls.Add(txtInlineHolidayTitle);
            pnlInlineHoliday.Controls.Add(chkInlineHalfDay);
            pnlInlineHoliday.Controls.Add(chkInlineClosed);
            pnlInlineHoliday.Controls.Add(btnSaveInlineHoliday);

            Button btnAdminCompanyBottom = new Button { Text = "Company Info, Logo, Master Password, Medals & Emojis, Rewards & Audit Logs", Location = new Point(12, 312), Size = new Size(560, 32) };
            AppTheme.StyleButton(btnAdminCompanyBottom, AppTheme.VioletAccent, Color.White);
            btnAdminCompanyBottom.Click += new EventHandler((s, e) => NavigateTo("AdminHub"));

            pnlAdminDashboard.Controls.Add(lblUsersHeader);
            pnlAdminDashboard.Controls.Add(btnAddNewUser);
            pnlAdminDashboard.Controls.Add(btnManageUsers);
            pnlAdminDashboard.Controls.Add(dgvAdminUsers);
            pnlAdminDashboard.Controls.Add(btnTplMaker);
            pnlAdminDashboard.Controls.Add(btnWeekdaySched);
            pnlAdminDashboard.Controls.Add(lblWeekdaySummary);
            pnlAdminDashboard.Controls.Add(lblAdminTodayClock);
            pnlAdminDashboard.Controls.Add(btnOpenHolidayList);
            pnlAdminDashboard.Controls.Add(btnAddHolidayPlus);
            pnlAdminDashboard.Controls.Add(pnlInlineHoliday);
            pnlAdminDashboard.Controls.Add(btnAdminCompanyBottom);

            pnlDashboardHome.Controls.Add(pnlAdminDashboard);
        }

        public void SetLogin(string username)
        {
            loggedInUser = username;
            _firedShiftMarkers.Clear();
            LoadTimeZones();
            UpdateMenuState(true);
            RunClockCheck(false);
            CheckShiftReadinessToast();
            clockTimer.Start();
            NavigateTo("Dashboard");
        }

        private void LoadTimeZones()
        {
            _loadingTimeZones = true;
            try
            {
                cboTimeZone.Items.Clear();
                var clockSvc = new ClockIntegrityService(DatabaseService.ConnectionString);
                TimeZoneInfo selected = clockSvc.GetSelectedTimeZone();

                int selectedIdx = 0;
                foreach (TimeZoneInfo tz in TimeZoneInfo.GetSystemTimeZones())
                {
                    int idx = cboTimeZone.Items.Add(new TimeZoneOption { Id = tz.Id, DisplayName = tz.DisplayName });
                    if (string.Equals(tz.Id, selected.Id, StringComparison.OrdinalIgnoreCase))
                        selectedIdx = idx;
                }

                if (cboTimeZone.Items.Count > 0)
                    cboTimeZone.SelectedIndex = selectedIdx;
            }
            catch { }
            finally
            {
                _loadingTimeZones = false;
            }
        }

        private void CboTimeZone_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loadingTimeZones)
                return;

            TimeZoneOption opt = cboTimeZone.SelectedItem as TimeZoneOption;
            if (opt == null)
                return;

            try
            {
                var clockSvc = new ClockIntegrityService(DatabaseService.ConnectionString);
                clockSvc.SetSelectedTimeZone(opt.Id);
                UpdateLiveClockText();
                RunClockCheck(false);
            }
            catch { }
        }

        private void NavigateTo(string pageKey)
        {
            NavigateTo(pageKey, null);
        }

        private void NavigateTo(string pageKey, int? focusEmployeeId)
        {
            if (!isLoggedIn && pageKey != "Dashboard")
                return;

            if (!AppSession.IsAdministrator &&
                (pageKey == "Templates" || pageKey == "Schedule" || pageKey == "Holidays" || pageKey == "Users" || pageKey == "AdminHub"))
            {
                MessageBox.Show("Administrator access is required for this module.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (pageKey == "Timer" && !GuardClockNotTampered())
                return;

            _activePageKey = pageKey;
            UpdateSidebarHighlight();

            Control target = GetOrCreatePage(pageKey);
            foreach (Control ctrl in pnlContentHost.Controls)
                ctrl.Visible = false;

            if (!pnlContentHost.Controls.Contains(target))
                pnlContentHost.Controls.Add(target);

            target.Visible = true;
            target.BringToFront();

            if (pageKey == "Dashboard")
                RefreshRoleDashboard();
            else if (pageKey == "History")
                ((TaskHistoryControl)target).Reload();
            else if (pageKey == "Reports")
                ((DetailedReportsControl)target).Reload(focusEmployeeId);
            else if (pageKey == "Sync")
                ((ImportExportForm)target).RefreshView();
            else if (pageKey == "AdminHub")
                ((AdminSettingsHubControl)target).Reload();
        }

        private Control GetOrCreatePage(string pageKey)
        {
            Control existing;
            if (_pageCache.TryGetValue(pageKey, out existing))
                return existing;

            Control created = null;
            switch (pageKey)
            {
                case "History":
                    var hist = new TaskHistoryControl();
                    hist.OpenSyncRequested += new EventHandler((s, e) => NavigateTo("Sync"));
                    created = hist;
                    break;
                case "Reports":
                    created = new DetailedReportsControl();
                    break;
                case "Timer":
                    var timerForm = new PomodoroTimerForm();
                    AppTheme.PrepareEmbeddedForm(timerForm);
                    timerForm.Show();
                    created = timerForm;
                    break;
                case "Sync":
                    var ieForm = new ImportExportForm();
                    AppTheme.PrepareEmbeddedForm(ieForm);
                    ieForm.Show();
                    created = ieForm;
                    break;
                case "Templates":
                    var tplForm = new StandardTemplateForm();
                    AppTheme.PrepareEmbeddedForm(tplForm);
                    tplForm.Show();
                    created = tplForm;
                    break;
                case "Schedule":
                    var schedForm = new WeekdayScheduleForm();
                    AppTheme.PrepareEmbeddedForm(schedForm);
                    schedForm.Show();
                    created = schedForm;
                    break;
                case "Holidays":
                    var holForm = new HolidayForm();
                    AppTheme.PrepareEmbeddedForm(holForm);
                    holForm.Show();
                    created = holForm;
                    break;
                case "Users":
                    var usrForm = new UserListForm();
                    AppTheme.PrepareEmbeddedForm(usrForm);
                    usrForm.Show();
                    created = usrForm;
                    break;
                case "AdminHub":
                    created = new AdminSettingsHubControl();
                    break;
                default:
                    created = pnlDashboardHome;
                    break;
            }

            _pageCache[pageKey] = created;
            return created;
        }

        private void UpdateSidebarHighlight()
        {
            foreach (Button btn in _navButtons)
            {
                string key = Convert.ToString(btn.Tag);
                bool active = key == _activePageKey;
                AppTheme.UpdateStyledButtonBaseColor(btn, active ? AppTheme.SidebarActive : AppTheme.SidebarBg);
                if (active && pnlNavIndicator != null && btn.Visible)
                {
                    _targetIndicatorY = btn.Top;
                    pnlNavIndicator.Visible = true;
                    if (_navAnimTimer != null)
                        _navAnimTimer.Start();
                }
            }
        }

        private void UpdateMenuState(bool loggedIn)
        {
            isLoggedIn = loggedIn;
            bool isAdmin = loggedIn && AppSession.IsAdministrator;

            foreach (ToolStripItem item in menuStrip.Items)
            {
                if (item.Text == "Admin")
                {
                    // Strict role isolation: hide Admin menu from non-administrators
                    item.Visible = isAdmin;
                    item.Enabled = isAdmin;
                    ToolStripMenuItem menuItem = item as ToolStripMenuItem;
                    if (menuItem != null)
                    {
                        foreach (ToolStripItem subItem in menuItem.DropDownItems)
                            subItem.Enabled = isAdmin;
                    }
                }
                else if (item.Text == "File")
                {
                    ToolStripMenuItem fileMenu = item as ToolStripMenuItem;
                    if (fileMenu != null)
                    {
                        foreach (ToolStripItem subItem in fileMenu.DropDownItems)
                        {
                            if (subItem.Text == "Encrypted Import / Export" || subItem.Text == "Log Out")
                                subItem.Enabled = loggedIn;
                        }
                    }
                }
                else if (item.Text == "Pomodoro" || item.Text == "Tasks")
                {
                    item.Visible = loggedIn;
                    item.Enabled = loggedIn;
                    ToolStripMenuItem menuItem = item as ToolStripMenuItem;
                    if (menuItem != null)
                    {
                        foreach (ToolStripItem subItem in menuItem.DropDownItems)
                            subItem.Enabled = loggedIn;
                    }
                }
            }

            lblUser.Text = loggedIn
                ? string.Format("User: {0} ({1})", loggedInUser, AppSession.RoleName)
                : "User: Not logged in";
            lblSidebarRole.Text = loggedIn
                ? string.Format("Role: {0}", AppSession.RoleName)
                : "Role: Guest";

            string roleText = loggedIn ? string.Format("Role: {0}", AppSession.RoleName) : "Role: Guest";
            lblRoleBadge.Text = roleText;
            Size measured = TextRenderer.MeasureText(roleText, lblRoleBadge.Font);
            lblRoleBadge.Width = Math.Max(110, measured.Width + 20);
            lblRoleBadge.BackColor = isAdmin ? AppTheme.PrimaryBlue : AppTheme.TealAccent;
            lblRoleBadge.Visible = loggedIn;
            lblTzLabel.Visible = loggedIn;
            progressDailyTarget.Visible = loggedIn;
            btnHeaderLogout.Visible = loggedIn;

            btnNavDashboard.Enabled = loggedIn;
            btnNavHistory.Enabled = loggedIn;
            btnNavReports.Enabled = loggedIn;
            btnNavTimer.Enabled = loggedIn;
            btnNavSync.Enabled = loggedIn;
            btnNavMiniBar.Enabled = loggedIn;
            btnNavLogout.Enabled = loggedIn;

            btnNavTemplates.Visible = isAdmin;
            btnNavSchedule.Visible = isAdmin;
            btnNavHolidays.Visible = isAdmin;
            btnNavUsers.Visible = isAdmin;
            btnNavAdminHub.Visible = isAdmin;

            picCompanyLogo.Visible = loggedIn;
            cardTiming.Visible = loggedIn;
            cardPoints.Visible = loggedIn;
            cardAnimal.Visible = loggedIn;
            cardWeekly.Visible = loggedIn;
            lblLiveClock.Visible = loggedIn;
            cboTimeZone.Visible = loggedIn;
            lblClockStatus.Visible = loggedIn;
            btnVerifyClock.Visible = loggedIn;
            pnlTasksDashboard.Visible = loggedIn;
            pnlAdminDashboard.Visible = isAdmin;

            if (!loggedIn)
            {
                lblLogoPlaceholder.Visible = false;
                lblCompanyBanner.Text = string.Empty;
                lblWelcome.Text = "Welcome to POMODORO PPMS — Please sign in.";
            }
            else
            {
                LayoutDashboardSections();
            }
        }

        private void LayoutDashboardSections()
        {
            if (pnlDashboardHome == null || pnlHeaderCard == null || pnlTasksDashboard == null)
                return;

            int contentW = Math.Max(780, pnlDashboardHome.ClientSize.Width - 32);

            pnlHeaderCard.Width = contentW;
            int rightZoneW = Math.Min(460, Math.Max(340, (int)(contentW * 0.42)));
            int rightX = contentW - rightZoneW - 14;
            int leftW = Math.Max(220, rightX - 134);

            lblCompanyBanner.Width = leftW;
            lblWelcome.Width = leftW;

            int badgeW = lblRoleBadge.Width;
            lblTzLabel.Left = Math.Min(124 + badgeW + 10, Math.Max(124, rightX - 240));
            cboTimeZone.Left = lblTzLabel.Right + 4;
            cboTimeZone.Width = Math.Max(140, rightX - cboTimeZone.Left - 10);
            progressDailyTarget.Width = Math.Max(220, rightX - 134);

            lblLiveClock.Left = rightX;
            lblLiveClock.Width = rightZoneW;
            lblClockStatus.Left = rightX;
            lblClockStatus.Width = rightZoneW;

            btnHeaderLogout.Left = contentW - 14 - btnHeaderLogout.Width;
            btnVerifyClock.Left = btnHeaderLogout.Left - 8 - btnVerifyClock.Width;

            int cardGap = 10;
            int cardW = (contentW - 24 - (cardGap * 3)) / 4;
            cardTiming.SetBounds(12, 126, cardW, 96);
            cardPoints.SetBounds(12 + (cardW + cardGap), 126, cardW, 96);
            cardAnimal.SetBounds(12 + (cardW + cardGap) * 2, 126, cardW, 96);
            cardWeekly.SetBounds(12 + (cardW + cardGap) * 3, 126, cardW, 96);

            // My Tasks ALWAYS immediately below Company & User Details, ABOVE Admin User List
            pnlTasksDashboard.Location = new Point(14, pnlHeaderCard.Bottom + 10);
            pnlTasksDashboard.Width = contentW;

            int leftTaskW = (int)(contentW * 0.58);
            int rightTaskW = contentW - leftTaskW - 12;
            dgvDashTasks.Width = leftTaskW;
            dgvDashSubTasks.Left = leftTaskW + 12;
            dgvDashSubTasks.Width = rightTaskW;
            btnDashToggleSubs.Left = leftTaskW + 12;
            btnViewHistory.Left = contentW - 200;
            btnDashCompleteSub.Left = leftTaskW + 12;

            int createW = (contentW - 12) / 2;
            grpLoadStd.Width = createW;
            grpAddCustom.Left = createW + 12;
            grpAddCustom.Width = contentW - (createW + 12);
            lblDashStatus.Width = contentW;

            if (AppSession.IsAdministrator)
            {
                pnlAdminDashboard.Visible = true;
                pnlAdminDashboard.Location = new Point(14, pnlTasksDashboard.Bottom + 12);
                pnlAdminDashboard.Width = contentW;
                dgvAdminUsers.Width = contentW - 24;
                pnlInlineHoliday.Width = contentW - 24;
                btnManageUsers.Left = contentW - 157;
                btnAddNewUser.Left = contentW - 312;
                btnAddHolidayPlus.Left = contentW - 147;
                btnOpenHolidayList.Left = contentW - 317;
            }
            else
            {
                pnlAdminDashboard.Visible = false;
            }
        }

        private void RefreshRoleDashboard()
        {
            if (!isLoggedIn)
                return;

            RefreshUserDashboardBranding();
            RefreshUserMetrics();
            RefreshTasksAndTemplates();

            if (AppSession.IsAdministrator)
                RefreshAdminSection();

            LayoutDashboardSections();

            if (_floatingBar != null && !_floatingBar.IsDisposed)
                _floatingBar.ReloadTasks();
        }

        private void RefreshUserDashboardBranding()
        {
            try
            {
                var adminSvc = new AdminService(DatabaseService.ConnectionString);
                dynamic info = adminSvc.GetCompanyInfo();
                lblCompanyBanner.Text = string.IsNullOrEmpty(Convert.ToString(info.CompanyName))
                    ? "POMODORO PPMS"
                    : Convert.ToString(info.CompanyName);
            }
            catch { }

            CompanyLogoHelper.ApplyLogo(picCompanyLogo, lblLogoPlaceholder);
            try { this.Icon = CompanyLogoHelper.GetApplicationOrCompanyIcon(); } catch { }
        }

        private void RefreshUserMetrics()
        {
            if (AppSession.EmployeeId <= 0)
                return;

            try
            {
                var reportSvc = new ReportService(DatabaseService.ConnectionString);
                dynamic hdr = reportSvc.GetEmployeeDetailHeader(AppSession.EmployeeId);
                string empName = hdr != null ? Convert.ToString(hdr.FullName) : loggedInUser;
                string designation = hdr != null ? Convert.ToString(hdr.Designation) : "-";

                lblWelcome.Text = string.Format("User: {0}  |  Designation: {1}", empName, designation);
                string roleText = string.Format("Role: {0}", AppSession.RoleName);
                lblRoleBadge.Text = roleText;
                Size roleSize = TextRenderer.MeasureText(roleText, lblRoleBadge.Font);
                lblRoleBadge.Width = Math.Max(110, roleSize.Width + 20);
                lblRoleBadge.BackColor = AppSession.IsAdministrator ? AppTheme.PrimaryBlue : AppTheme.TealAccent;

                var perfSvc = new PerformanceService(DatabaseService.ConnectionString);
                dynamic todayEval = perfSvc.EvaluateAndRecordDailyPerformance(AppSession.EmployeeId, DateTime.Today, 0);
                dynamic rankSummary = perfSvc.GetEmployeeRankSummary(AppSession.EmployeeId);
                dynamic weeklySummary = perfSvc.GetWeeklyAchievementSummary(AppSession.EmployeeId);

                var taskSvc = new TaskService(DatabaseService.ConnectionString);
                dynamic taskStats = taskSvc.GetEmployeeTaskStatsSummary(AppSession.EmployeeId);

                int targetMinutes = (int)Math.Round(Convert.ToDouble(todayEval.TargetHours) * 60.0);
                lblKpiTimingVal.Text = string.Format("{0:0.##}h / {1:0.#}h ({2}m)",
                    todayEval.WorkHours, todayEval.TargetHours, targetMinutes);
                lblKpiTimingSub.Text = string.Format("Req:{0}m Act:{1}m Rem:{2}m Files:{3}",
                    taskStats.TotalStandardMinutes, taskStats.TotalActualMinutes,
                    taskStats.TotalRemainingMinutes, taskStats.TotalFiles);

                lblKpiPointsVal.Text = string.Format("File:{0} | Career:{1}",
                    rankSummary.FilePoints, rankSummary.CareerPoints);
                lblKpiPointsSub.Text = string.Format("Reward:{0} | {1}/{2}",
                    rankSummary.RewardPoints, rankSummary.CareerRank, rankSummary.MilitaryRank);

                string emoji;
                string animalTitle;
                string tagline;
                double score = Convert.ToDouble(todayEval.PerformanceScore);
                perfSvc.GetAnimalDisplayInfo(score, out emoji, out animalTitle, out tagline);
                lblKpiAnimalVal.Text = string.Format("{0} {1} ({2:0.##}%)", emoji, animalTitle, score);
                lblKpiAnimalSub.Text = string.Format("\"{0}\"", tagline);

                progressDailyTarget.BarColor = score >= 80 ? AppTheme.EmeraldGreen : (score >= 40 ? AppTheme.AmberGold : AppTheme.CoralRed);
                progressDailyTarget.OverlayText = string.Format("Daily Work Target: {0:0.#}% ({1} {2})", score, emoji, animalTitle);
                progressDailyTarget.SetProgress(score);

                if (score >= 80)
                {
                    cardAnimal.BackColor = Color.FromArgb(236, 253, 245);
                    lblKpiAnimalVal.ForeColor = AppTheme.EmeraldGreen;
                }
                else if (score >= 40)
                {
                    cardAnimal.BackColor = Color.FromArgb(255, 251, 235);
                    lblKpiAnimalVal.ForeColor = AppTheme.AmberGold;
                }
                else
                {
                    cardAnimal.BackColor = Color.FromArgb(255, 241, 242);
                    lblKpiAnimalVal.ForeColor = AppTheme.CoralRed;
                }

                lblKpiWeeklyVal.Text = string.Format("{0} Total Medals", rankSummary.MedalCount);
                lblKpiWeeklySub.Text = string.Format("7d:{0} tasks | {1} medals | {2:0.#}%",
                    weeklySummary.WeeklyCompletedTasks, weeklySummary.WeeklyMedals, weeklySummary.WeeklyAvgPerformance);
            }
            catch (Exception ex)
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = "Could not load metrics: " + ex.Message;
            }
        }

        private void RefreshAdminSection()
        {
            try
            {
                dgvAdminUsers.Rows.Clear();
                var empSvc = new EmployeeService(DatabaseService.ConnectionString);
                var perfSvc = new PerformanceService(DatabaseService.ConnectionString);
                List<dynamic> users = empSvc.GetAdminUserListOverview();

                foreach (dynamic u in users)
                {
                    double avgPerf = Convert.ToDouble(u.AveragePerformance);
                    string animalEmoji;
                    string animalTitle;
                    string tagline;
                    perfSvc.GetAnimalDisplayInfo(avgPerf, out animalEmoji, out animalTitle, out tagline);
                    string displayEmoji = !string.IsNullOrEmpty(Convert.ToString(u.UserEmoji))
                        ? Convert.ToString(u.UserEmoji)
                        : animalEmoji;

                    dgvAdminUsers.Rows.Add(
                        Convert.ToString(u.EmployeeId),
                        Convert.ToString(u.UserName),
                        Convert.ToString(u.Designation),
                        string.Format("{0:0.#}% ({1})", avgPerf, animalTitle),
                        Convert.ToString(u.AchievementCount) + " medal(s)",
                        displayEmoji,
                        Convert.ToString(u.TotalFiles));
                }

                var schedSvc = new WeekdayScheduleService(DatabaseService.ConnectionString);
                List<dynamic> days = schedSvc.GetAllDaySchedules();
                int workingDays = 0;
                foreach (dynamic d in days)
                {
                    if (Convert.ToInt32(d.IsWorkingDay) == 1)
                        workingDays++;
                }
                lblWeekdaySummary.Text = string.Format("Working Days: {0}/7 (Min 60% standard task rule active)", workingDays);
            }
            catch (Exception ex)
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = "Could not load admin dashboard: " + ex.Message;
            }
        }

        private void RefreshTasksAndTemplates()
        {
            cboDashTemplate.Items.Clear();
            var tplSvc = new StandardTemplateService(DatabaseService.ConnectionString);
            foreach (dynamic tpl in tplSvc.GetAllTemplates())
            {
                cboDashTemplate.Items.Add(new ComboItem
                {
                    Id = Convert.ToInt32(tpl.Id),
                    Name = string.Format("{0} ({1}m)", tpl.TemplateName, tpl.TotalStandardMinutes)
                });
            }
            if (cboDashTemplate.Items.Count > 0)
                cboDashTemplate.SelectedIndex = 0;

            dgvDashTasks.Rows.Clear();
            dgvDashSubTasks.Rows.Clear();

            if (AppSession.EmployeeId <= 0)
                return;

            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            foreach (dynamic t in taskSvc.GetTasksByEmployee(AppSession.EmployeeId))
            {
                dgvDashTasks.Rows.Add(
                    Convert.ToString(t.Id),
                    Convert.ToString(t.FileReferenceNumber),
                    Convert.ToString(t.TaskTitle),
                    Convert.ToString(t.StandardTimeMinutes),
                    Convert.ToString(t.ActualTimeMinutes),
                    Convert.ToString(t.RemainingTimeMinutes),
                    Convert.ToString(t.Status),
                    Convert.ToInt32(t.IsRework) == 1 ? "Yes" : "No");
            }
        }

        private void RunClockCheck(bool userTriggered)
        {
            try
            {
                var clockSvc = new ClockIntegrityService(DatabaseService.ConnectionString);
                int? uid = AppSession.UserId > 0 ? (int?)AppSession.UserId : null;
                ClockCheckResult res = clockSvc.VerifyClock(uid);
                _isClockTampered = res.IsTampered;

                lblClockStatus.Text = res.Message;
                if (res.IsTampered)
                {
                    lblClockStatus.BackColor = Color.MistyRose;
                    lblClockStatus.ForeColor = AppTheme.CoralRed;
                    if (userTriggered)
                    {
                        MessageBox.Show(res.Message, "Clock Integrity Warning",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                else if (res.Status == "Verified")
                {
                    lblClockStatus.BackColor = Color.FromArgb(220, 252, 231);
                    lblClockStatus.ForeColor = Color.FromArgb(22, 101, 52);
                }
                else
                {
                    lblClockStatus.BackColor = Color.FromArgb(254, 249, 195);
                    lblClockStatus.ForeColor = Color.FromArgb(133, 77, 14);
                }
            }
            catch { }
        }

        private void UpdateLiveClockText()
        {
            TimeZoneInfo tz = TimeZoneInfo.Local;
            try
            {
                TimeZoneOption opt = cboTimeZone.SelectedItem as TimeZoneOption;
                if (opt != null)
                    tz = TimeZoneInfo.FindSystemTimeZoneById(opt.Id);
            }
            catch { }

            DateTime utcNow = DateTime.UtcNow;
            DateTime tzNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz);
            lblLiveClock.Text = string.Format("{0:yyyy-MM-dd HH:mm:ss} ({1}) | UTC: {2:HH:mm:ss}",
                tzNow, tz.StandardName, utcNow);
            if (lblAdminTodayClock != null)
                lblAdminTodayClock.Text = string.Format("Today: {0:dddd, yyyy-MM-dd HH:mm:ss}", tzNow);
        }

        private void ClockTimer_Tick(object sender, EventArgs e)
        {
            UpdateLiveClockText();

            _pulseFlip = !_pulseFlip;
            if (!_isClockTampered && lblClockStatus != null && lblClockStatus.Text.Contains("Verified"))
                lblClockStatus.ForeColor = _pulseFlip ? Color.FromArgb(22, 101, 52) : AppTheme.EmeraldGreen;
            else if (_isClockTampered && lblClockStatus != null)
                lblClockStatus.BackColor = _pulseFlip ? Color.MistyRose : Color.FromArgb(254, 226, 226);

            _clockTickCounter++;
            if (_clockTickCounter >= 60)
            {
                _clockTickCounter = 0;
                RunClockCheck(false);
                CheckShiftReadinessToast();
            }
        }

        private void CheckShiftReadinessToast()
        {
            if (!isLoggedIn || AppSession.EmployeeId <= 0)
                return;

            try
            {
                TimeZoneInfo tz = TimeZoneInfo.Local;
                TimeZoneOption opt = cboTimeZone.SelectedItem as TimeZoneOption;
                if (opt != null)
                    tz = TimeZoneInfo.FindSystemTimeZoneById(opt.Id);

                DateTime tzNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
                var notifSvc = new SmartNotificationService(DatabaseService.ConnectionString);
                Core.Entities.SmartNotificationAlert alert = notifSvc.EvaluateShiftBoundaryNotification(
                    AppSession.EmployeeId, tzNow, _firedShiftMarkers);
                if (alert == null)
                    return;

                notifSvc.SaveNotification(AppSession.EmployeeId, null, alert.NotificationType, alert.Title, alert.Message);
                WellnessNotificationHelper.ShowWindowsNotification(alert.Title, alert.Message);
                lblDashStatus.ForeColor = AppTheme.PrimaryBlue;
                lblDashStatus.Text = string.Format("{0}: {1}", alert.Title, alert.Message);
            }
            catch { }
        }

        private void BtnVerifyClock_Click(object sender, EventArgs e)
        {
            RunClockCheck(true);
        }

        private void DgvAdminUsers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            int empId;
            if (int.TryParse(Convert.ToString(dgvAdminUsers.Rows[e.RowIndex].Cells["EmployeeId"].Value), out empId) && empId > 0)
                NavigateTo("Reports", empId);
        }

        private void BtnAdminAddEmployee_Click(object sender, EventArgs e)
        {
            if (!isLoggedIn || !AppSession.IsAdministrator)
                return;

            using (var form = new EmployeeForm())
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                    RefreshRoleDashboard();
            }
        }

        private void BtnNavMiniBar_Click(object sender, EventArgs e)
        {
            if (!isLoggedIn)
                return;

            if (_floatingBar == null || _floatingBar.IsDisposed)
            {
                _floatingBar = new FloatingTaskBarForm();
                _floatingBar.TasksChanged += new EventHandler((s, ev) => RefreshRoleDashboard());
                _floatingBar.Show();
            }
            else if (_floatingBar.Visible)
            {
                _floatingBar.Hide();
            }
            else
            {
                _floatingBar.ReloadTasks();
                _floatingBar.Show();
                _floatingBar.BringToFront();
            }
        }

        private void MnuLogout_Click(object sender, EventArgs e)
        {
            if (!isLoggedIn)
                return;

            clockTimer.Stop();
            if (_floatingBar != null && !_floatingBar.IsDisposed)
            {
                _floatingBar.Close();
                _floatingBar = null;
            }

            foreach (KeyValuePair<string, Control> kvp in _pageCache)
            {
                if (kvp.Key != "Dashboard" && kvp.Value != null)
                {
                    pnlContentHost.Controls.Remove(kvp.Value);
                    kvp.Value.Dispose();
                }
            }
            _pageCache.Clear();
            _pageCache["Dashboard"] = pnlDashboardHome;

            AppSession.SignOut();
            loggedInUser = string.Empty;
            UpdateMenuState(false);

            this.Hide();
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() == DialogResult.OK && AppSession.IsSignedIn)
                {
                    this.Show();
                    SetLogin(login.LoggedInUsername);
                }
                else
                {
                    Application.Exit();
                }
            }
        }

        private void BtnToggleInlineHoliday_Click(object sender, EventArgs e)
        {
            pnlInlineHoliday.Visible = !pnlInlineHoliday.Visible;
        }

        private void BtnSaveInlineHoliday_Click(object sender, EventArgs e)
        {
            if (!AppSession.IsAdministrator)
                return;

            string title = txtInlineHolidayTitle.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = "Enter a holiday title or comment.";
                return;
            }

            try
            {
                var holidaySvc = new HolidayService(DatabaseService.ConnectionString);
                holidaySvc.AddHoliday(dtpInlineHoliday.Value.Date, title, chkInlineHalfDay.Checked, chkInlineClosed.Checked);
                txtInlineHolidayTitle.Clear();
                chkInlineHalfDay.Checked = false;
                chkInlineClosed.Checked = false;
                pnlInlineHoliday.Visible = false;
                lblDashStatus.ForeColor = Color.Green;
                lblDashStatus.Text = string.Format("Saved holiday '{0}' for {1:yyyy-MM-dd}.", title, dtpInlineHoliday.Value.Date);
                RefreshUserMetrics();
            }
            catch (Exception ex)
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = ex.Message;
            }
        }

        private void DgvDashTasks_SelectionChanged(object sender, EventArgs e)
        {
            dgvDashSubTasks.Rows.Clear();
            if (dgvDashTasks.SelectedRows.Count == 0)
                return;

            int taskId;
            if (!int.TryParse(Convert.ToString(dgvDashTasks.SelectedRows[0].Cells["Id"].Value), out taskId))
                return;

            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            foreach (dynamic s in taskSvc.GetSubTasks(taskId))
            {
                dgvDashSubTasks.Rows.Add(
                    Convert.ToString(s.Id),
                    Convert.ToString(s.SortOrder),
                    Convert.ToString(s.SubTaskName),
                    Convert.ToString(s.StandardTimeMinutes),
                    Convert.ToString(s.ActualTimeMinutes),
                    Convert.ToString(s.Status));
            }
        }

        private void BtnDashToggleSubs_Click(object sender, EventArgs e)
        {
            _subTasksExpanded = !_subTasksExpanded;
            dgvDashSubTasks.Visible = _subTasksExpanded;
            btnDashToggleSubs.Text = _subTasksExpanded ? "Collapse Sub-Tasks" : "Expand Sub-Tasks";
        }

        private bool GuardClockNotTampered()
        {
            if (!_isClockTampered)
                return true;

            MessageBox.Show(
                "System clock tampering or online time mismatch was detected. Please correct the system clock and click 'Verify System & Online Clock' before modifying task timings.",
                "Clock Verification Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void BtnDashLoadStdTask_Click(object sender, EventArgs e)
        {
            if (!GuardClockNotTampered())
                return;

            ComboItem tpl = cboDashTemplate.SelectedItem as ComboItem;
            if (tpl == null)
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = "No standard templates loaded. Import from Admin or create one first.";
                return;
            }

            try
            {
                var taskSvc = new TaskService(DatabaseService.ConnectionString);
                int id = taskSvc.CreateTaskFromTemplate(tpl.Id, AppSession.EmployeeId, txtDashFileRef.Text.Trim(), chkDashTemplateRework.Checked);
                txtDashFileRef.Clear();
                chkDashTemplateRework.Checked = false;
                RefreshRoleDashboard();
                lblDashStatus.ForeColor = Color.Green;
                lblDashStatus.Text = string.Format("Loaded standard task #{0} from template.", id);
            }
            catch (Exception ex)
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = ex.Message;
            }
        }

        private void BtnDashAddCustomTask_Click(object sender, EventArgs e)
        {
            try
            {
                var subNames = new List<string>();
                string rawSubs = txtDashCustomSubTasks.Text.Trim();
                if (!string.IsNullOrEmpty(rawSubs))
                {
                    foreach (string part in rawSubs.Split(','))
                    {
                        if (!string.IsNullOrEmpty(part.Trim()))
                            subNames.Add(part.Trim());
                    }
                }

                var taskSvc = new TaskService(DatabaseService.ConnectionString);
                int id = taskSvc.CreateCustomTaskWithSubTasks(
                    AppSession.EmployeeId,
                    txtDashCustomTitle.Text.Trim(),
                    txtDashCustomRef.Text.Trim(),
                    (int)numDashCustomReqMinutes.Value,
                    subNames);

                txtDashCustomTitle.Clear();
                txtDashCustomRef.Clear();
                txtDashCustomSubTasks.Clear();
                numDashCustomReqMinutes.Value = 15;
                RefreshRoleDashboard();
                lblDashStatus.ForeColor = Color.Green;
                lblDashStatus.Text = string.Format("Added custom task #{0} (tracked in reports, 0 career points).", id);
            }
            catch (Exception ex)
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = ex.Message;
            }
        }

        private void BtnDashCompleteSubTask_Click(object sender, EventArgs e)
        {
            if (!GuardClockNotTampered() || dgvDashSubTasks.SelectedRows.Count == 0)
                return;

            try
            {
                int subId = Convert.ToInt32(dgvDashSubTasks.SelectedRows[0].Cells["Id"].Value);
                int stdMin = Convert.ToInt32(dgvDashSubTasks.SelectedRows[0].Cells["StandardTimeMinutes"].Value);
                int actMin = (int)numDashActualMinutes.Value;

                var taskSvc = new TaskService(DatabaseService.ConnectionString);
                taskSvc.CompleteSubTask(subId, AppSession.EmployeeId, actMin);

                if (stdMin > 0 && actMin > 0)
                {
                    var achSvc = new AchievementService(DatabaseService.ConnectionString);
                    achSvc.EvaluateAndAwardEarlyCompletion(AppSession.EmployeeId, stdMin, actMin);
                }

                RefreshRoleDashboard();
                lblDashStatus.ForeColor = Color.Green;
                lblDashStatus.Text = "Sub-task completed.";
            }
            catch (Exception ex)
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = ex.Message;
            }
        }

        private void BtnDashCompleteTask_Click(object sender, EventArgs e)
        {
            if (!GuardClockNotTampered() || dgvDashTasks.SelectedRows.Count == 0)
                return;

            try
            {
                int taskId = Convert.ToInt32(dgvDashTasks.SelectedRows[0].Cells["Id"].Value);
                int actualMin = (int)numDashActualMinutes.Value;
                int existingActual;
                if (int.TryParse(Convert.ToString(dgvDashTasks.SelectedRows[0].Cells["ActualTimeMinutes"].Value), out existingActual) && existingActual > 0)
                    actualMin = existingActual;

                var taskSvc = new TaskService(DatabaseService.ConnectionString);
                taskSvc.CompleteTask(taskId, AppSession.EmployeeId, actualMin, chkDashCompleteRework.Checked);
                chkDashCompleteRework.Checked = false;
                RefreshRoleDashboard();
                lblDashStatus.ForeColor = Color.Green;
                lblDashStatus.Text = "Task completed and performance/points updated.";
            }
            catch (Exception ex)
            {
                lblDashStatus.ForeColor = Color.Red;
                lblDashStatus.Text = ex.Message;
            }
        }

        private void MnuExit_Click(object sender, EventArgs e)
        {
            WellnessNotificationHelper.Cleanup();
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (clockTimer != null)
                clockTimer.Stop();
            WellnessNotificationHelper.Cleanup();
            base.OnFormClosing(e);
        }

        private void MnuAbout_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "POMODORO PPMS v1.0\n" +
                "Portable Productivity & Performance Management System\n" +
                ".NET Framework 4.8 | SQLite Local Database\n\n" +
                "Creator Details:\n" +
                "Md. Shahabuddin Hossain\n" +
                "Phone: +8801521494379\n" +
                "Email: voc_1992@yahoo.com\n" +
                "Dhaka, Bangladesh\n\n" +
                "Copyright \u00A9 2026 Md. Shahabuddin Hossain. All rights reserved.",
                "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
