using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI
{
    /// <summary>
    /// Double-buffered animated progress bar with smooth easing and subtle highlight shimmer.
    /// </summary>
    internal class AnimatedProgressBar : Control
    {
        private readonly Timer _animTimer;
        private double _currentValue;
        private double _targetValue;
        private double _maxValue = 100.0;
        private int _shimmerOffset;
        private Color _barColor = AppTheme.PrimaryBlue;
        private Color _trackColor = Color.FromArgb(226, 232, 240);
        private string _overlayText = string.Empty;

        public AnimatedProgressBar()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            this.Height = 20;
            this.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);

            _animTimer = new Timer();
            _animTimer.Interval = 30;
            _animTimer.Tick += new EventHandler(AnimTimer_Tick);
            _animTimer.Start();
        }

        public double MaxValue
        {
            get { return _maxValue; }
            set
            {
                _maxValue = value > 0 ? value : 100.0;
                Invalidate();
            }
        }

        public Color BarColor
        {
            get { return _barColor; }
            set
            {
                _barColor = value;
                Invalidate();
            }
        }

        public Color TrackColor
        {
            get { return _trackColor; }
            set
            {
                _trackColor = value;
                Invalidate();
            }
        }

        public string OverlayText
        {
            get { return _overlayText; }
            set
            {
                _overlayText = value ?? string.Empty;
                Invalidate();
            }
        }

        public void SetProgress(double value)
        {
            _targetValue = value < 0 ? 0 : value;
            if (!_animTimer.Enabled)
                _animTimer.Start();
            Invalidate();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            double diff = _targetValue - _currentValue;
            if (Math.Abs(diff) < 0.25)
                _currentValue = _targetValue;
            else
                _currentValue += diff * 0.22;

            _shimmerOffset = (_shimmerOffset + 4) % 240;

            if (_currentValue > 0.1 || Math.Abs(diff) >= 0.25)
                Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, Math.Max(1, this.Width - 1), Math.Max(1, this.Height - 1));
            using (SolidBrush trackBrush = new SolidBrush(_trackColor))
                g.FillRectangle(trackBrush, rect);

            double ratio = _maxValue > 0 ? (_currentValue / _maxValue) : 0;
            if (ratio < 0) ratio = 0;
            if (ratio > 1) ratio = 1;

            int fillWidth = (int)Math.Round(rect.Width * ratio);
            if (fillWidth > 2)
            {
                Rectangle fillRect = new Rectangle(0, 0, fillWidth, this.Height);
                Color lightAccent = ControlPaint.Light(_barColor, 0.22f);
                using (LinearGradientBrush grad = new LinearGradientBrush(fillRect, _barColor, lightAccent, LinearGradientMode.Horizontal))
                    g.FillRectangle(grad, fillRect);

                // Subtle moving shimmer highlight
                int pulseX = (_shimmerOffset % Math.Max(40, fillWidth + 40)) - 30;
                if (pulseX < fillWidth)
                {
                    Rectangle shimmerRect = new Rectangle(Math.Max(0, pulseX), 0, Math.Min(28, fillWidth - Math.Max(0, pulseX)), this.Height);
                    if (shimmerRect.Width > 2)
                    {
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(45, Color.White)))
                            g.FillRectangle(sb, shimmerRect);
                    }
                }
            }

            using (Pen borderPen = new Pen(Color.FromArgb(203, 213, 225)))
                g.DrawRectangle(borderPen, rect);

            if (!string.IsNullOrEmpty(_overlayText))
            {
                Color textColor = ratio > 0.45 ? Color.White : AppTheme.HeaderDark;
                TextRenderer.DrawText(g, _overlayText, this.Font, new Rectangle(0, 0, this.Width, this.Height),
                    textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class AppTheme
    {
        public static readonly Color SidebarBg = Color.FromArgb(30, 41, 59);
        public static readonly Color SidebarHover = Color.FromArgb(51, 65, 85);
        public static readonly Color SidebarActive = Color.FromArgb(37, 99, 235);
        public static readonly Color PageBg = Color.FromArgb(241, 245, 249);
        public static readonly Color CardBg = Color.White;
        public static readonly Color HeaderDark = Color.FromArgb(15, 23, 42);
        public static readonly Color PrimaryBlue = Color.FromArgb(37, 99, 235);
        public static readonly Color EmeraldGreen = Color.FromArgb(16, 185, 129);
        public static readonly Color VioletAccent = Color.FromArgb(124, 58, 237);
        public static readonly Color AmberGold = Color.FromArgb(217, 119, 6);
        public static readonly Color TealAccent = Color.FromArgb(13, 148, 136);
        public static readonly Color CoralRed = Color.FromArgb(225, 29, 72);
        public static readonly Color SlateText = Color.FromArgb(30, 41, 59);
        public static readonly Color MutedText = Color.FromArgb(100, 116, 139);

        private static readonly Dictionary<Button, Color> _buttonBaseColors = new Dictionary<Button, Color>();
        private static readonly HashSet<DataGridView> _interactiveGrids = new HashSet<DataGridView>();

        public static void StyleButton(Button btn, Color backColor, Color foreColor)
        {
            if (btn == null)
                return;

            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = backColor;
            btn.ForeColor = foreColor;
            btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;

            bool firstAttach = !_buttonBaseColors.ContainsKey(btn);
            _buttonBaseColors[btn] = backColor;

            if (firstAttach)
            {
                btn.Disposed += new EventHandler(StyledButton_Disposed);
                btn.MouseEnter += new EventHandler(StyledButton_MouseEnter);
                btn.MouseLeave += new EventHandler(StyledButton_MouseLeave);
                btn.MouseDown += new MouseEventHandler(StyledButton_MouseDown);
                btn.MouseUp += new MouseEventHandler(StyledButton_MouseUp);
            }
        }

        public static void UpdateStyledButtonBaseColor(Button btn, Color newBaseColor)
        {
            if (btn == null)
                return;
            _buttonBaseColors[btn] = newBaseColor;
            btn.BackColor = newBaseColor;
        }

        private static void StyledButton_Disposed(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            if (btn != null)
                _buttonBaseColors.Remove(btn);
        }

        private static void StyledButton_MouseEnter(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            Color baseCol;
            if (btn != null && btn.Enabled && _buttonBaseColors.TryGetValue(btn, out baseCol))
            {
                btn.BackColor = baseCol == SidebarBg ? SidebarHover : ControlPaint.Light(baseCol, 0.16f);
            }
        }

        private static void StyledButton_MouseLeave(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            Color baseCol;
            if (btn != null && _buttonBaseColors.TryGetValue(btn, out baseCol))
                btn.BackColor = baseCol;
        }

        private static void StyledButton_MouseDown(object sender, MouseEventArgs e)
        {
            Button btn = sender as Button;
            Color baseCol;
            if (btn != null && btn.Enabled && _buttonBaseColors.TryGetValue(btn, out baseCol))
                btn.BackColor = ControlPaint.Dark(baseCol, 0.08f);
        }

        private static void StyledButton_MouseUp(object sender, MouseEventArgs e)
        {
            Button btn = sender as Button;
            Color baseCol;
            if (btn != null && btn.Enabled && _buttonBaseColors.TryGetValue(btn, out baseCol))
            {
                btn.BackColor = baseCol == SidebarBg ? SidebarHover : ControlPaint.Light(baseCol, 0.12f);
            }
        }

        public static void StyleGrid(DataGridView grid)
        {
            if (grid == null)
                return;

            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(226, 232, 240);
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = SidebarBg;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            grid.ColumnHeadersHeight = 32;
            grid.RowTemplate.Height = 28;
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.ForeColor = SlateText;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9f);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            grid.DefaultCellStyle.SelectionForeColor = HeaderDark;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            if (!_interactiveGrids.Contains(grid))
            {
                _interactiveGrids.Add(grid);
                grid.Disposed += new EventHandler(delegate(object s, EventArgs ev) { _interactiveGrids.Remove(grid); });
                grid.CellMouseEnter += new DataGridViewCellEventHandler(Grid_CellMouseEnter);
                grid.CellMouseLeave += new DataGridViewCellEventHandler(Grid_CellMouseLeave);
            }
        }

        private static void Grid_CellMouseEnter(object sender, DataGridViewCellEventArgs e)
        {
            DataGridView grid = sender as DataGridView;
            if (grid != null && e.RowIndex >= 0 && e.RowIndex < grid.Rows.Count)
            {
                grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
            }
        }

        private static void Grid_CellMouseLeave(object sender, DataGridViewCellEventArgs e)
        {
            DataGridView grid = sender as DataGridView;
            if (grid != null && e.RowIndex >= 0 && e.RowIndex < grid.Rows.Count)
            {
                grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = (e.RowIndex % 2 == 1)
                    ? Color.FromArgb(248, 250, 252)
                    : Color.White;
            }
        }

        public static Panel CreateKpiCard(
            string title,
            Color accentColor,
            Color tintBg,
            Point location,
            Size size,
            out Label lblValue,
            out Label lblSub)
        {
            var card = new Panel();
            card.Location = location;
            card.Size = size;
            card.BackColor = tintBg;
            card.BorderStyle = BorderStyle.FixedSingle;
            card.Cursor = Cursors.Hand;

            var accentBar = new Panel();
            accentBar.Location = new Point(0, 0);
            accentBar.Size = new Size(6, size.Height);
            accentBar.BackColor = accentColor;
            accentBar.Dock = DockStyle.Left;

            var lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Location = new Point(14, 8);
            lblTitle.Size = new Size(size.Width - 22, 18);
            lblTitle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblTitle.ForeColor = MutedText;

            lblValue = new Label();
            lblValue.Text = "--";
            lblValue.Location = new Point(14, 28);
            lblValue.Size = new Size(size.Width - 22, 28);
            lblValue.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblValue.ForeColor = accentColor;

            lblSub = new Label();
            lblSub.Text = string.Empty;
            lblSub.Location = new Point(14, 58);
            lblSub.Size = new Size(size.Width - 22, 22);
            lblSub.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            lblSub.ForeColor = SlateText;

            card.Controls.Add(accentBar);
            card.Controls.Add(lblTitle);
            card.Controls.Add(lblValue);
            card.Controls.Add(lblSub);

            AttachCardHover(card, accentBar, tintBg, accentColor);
            return card;
        }

        private static void AttachCardHover(Panel card, Panel accentBar, Color baseTint, Color accent)
        {
            EventHandler enter = new EventHandler(delegate(object s, EventArgs e)
            {
                card.BackColor = ControlPaint.Light(baseTint, 0.35f);
                accentBar.Width = 9;
            });
            EventHandler leave = new EventHandler(delegate(object s, EventArgs e)
            {
                card.BackColor = baseTint;
                accentBar.Width = 6;
            });

            card.MouseEnter += enter;
            card.MouseLeave += leave;
            foreach (Control child in card.Controls)
            {
                child.MouseEnter += enter;
                child.MouseLeave += leave;
            }
        }

        public static void PrepareEmbeddedForm(Form form)
        {
            if (form == null)
                return;

            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Dock = DockStyle.Fill;
            form.AutoScroll = true;
            form.BackColor = PageBg;

            StyleControlsRecursive(form.Controls, true);
        }

        public static void StyleControlsRecursive(Control.ControlCollection controls, bool hideCloseButtons)
        {
            foreach (Control c in controls)
            {
                DataGridView grid = c as DataGridView;
                if (grid != null)
                    StyleGrid(grid);

                GroupBox grp = c as GroupBox;
                if (grp != null)
                {
                    grp.BackColor = Color.White;
                    grp.ForeColor = PrimaryBlue;
                    grp.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                }

                TabControl tabs = c as TabControl;
                if (tabs != null)
                {
                    tabs.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                    foreach (TabPage tp in tabs.TabPages)
                        tp.BackColor = PageBg;
                }

                Button btn = c as Button;
                if (btn != null)
                {
                    if (hideCloseButtons &&
                        (btn.DialogResult == DialogResult.Cancel || string.Equals(btn.Text, "Close", StringComparison.OrdinalIgnoreCase)))
                    {
                        btn.Visible = false;
                    }
                    else if (!_buttonBaseColors.ContainsKey(btn))
                    {
                        ApplySmartButtonPalette(btn);
                    }
                }

                if (c.HasChildren)
                    StyleControlsRecursive(c.Controls, hideCloseButtons);
            }
        }

        private static void ApplySmartButtonPalette(Button btn)
        {
            string txt = (btn.Text ?? string.Empty).ToLowerInvariant();
            if (txt.Contains("delete") || txt.Contains("remove") || txt.Contains("cancel") || txt.Contains("interrupt") || txt.Contains("log out"))
            {
                StyleButton(btn, CoralRed, Color.White);
            }
            else if (txt.Contains("export") || txt.Contains("import") || txt.Contains("backup") || txt.Contains("restore") || txt.Contains("inspect") || txt.Contains("audit"))
            {
                StyleButton(btn, VioletAccent, Color.White);
            }
            else if (txt.Contains("break") || txt.Contains("holiday") || txt.Contains("suggest") || txt.Contains("pause") || txt.Contains("warn"))
            {
                StyleButton(btn, AmberGold, Color.White);
            }
            else if (txt.Contains("save") || txt.Contains("add") || txt.Contains("create") || txt.Contains("start") || txt.Contains("complete") || txt.Contains("grant") || txt.Contains("upload") || txt.Contains("apply"))
            {
                StyleButton(btn, EmeraldGreen, Color.White);
            }
            else
            {
                StyleButton(btn, PrimaryBlue, Color.White);
            }
        }

        public static void ExportGridDialog(
            IWin32Window owner,
            string defaultFileBaseName,
            string reportTitle,
            string summaryLine,
            DataGridView grid)
        {
            if (grid == null)
                return;

            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Export Report (HTML Printable or CSV Spreadsheet)";
                sfd.Filter = "HTML Printable Report (*.html)|*.html|CSV Spreadsheet (*.csv)|*.csv";
                sfd.FileName = defaultFileBaseName + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm");
                if (sfd.ShowDialog(owner) != DialogResult.OK)
                    return;

                var headers = new List<string>();
                var visibleIndices = new List<int>();
                foreach (DataGridViewColumn col in grid.Columns)
                {
                    if (col.Visible)
                    {
                        headers.Add(col.HeaderText);
                        visibleIndices.Add(col.Index);
                    }
                }

                var rows = new List<IList<string>>();
                foreach (DataGridViewRow r in grid.Rows)
                {
                    if (r.IsNewRow) continue;
                    var cells = new List<string>();
                    foreach (int idx in visibleIndices)
                        cells.Add(Convert.ToString(r.Cells[idx].Value ?? string.Empty));
                    rows.Add(cells);
                }

                string ext = Path.GetExtension(sfd.FileName) ?? string.Empty;
                string content;
                if (string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase))
                {
                    content = ReportService.BuildCsvReport(reportTitle, headers, rows, summaryLine);
                }
                else
                {
                    string company = "POMODORO PPMS";
                    try
                    {
                        var adminSvc = new AdminService(DatabaseService.ConnectionString);
                        dynamic info = adminSvc.GetCompanyInfo();
                        if (info != null && !string.IsNullOrEmpty(Convert.ToString(info.CompanyName)))
                            company = Convert.ToString(info.CompanyName);
                    }
                    catch { }
                    content = ReportService.BuildHtmlReport(reportTitle, company, headers, rows, summaryLine);
                }

                File.WriteAllText(sfd.FileName, content, new UTF8Encoding(true));
                MessageBox.Show("Report exported successfully to:\n" + sfd.FileName,
                    "Report Exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
