using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI
{
    internal static class CompanyLogoHelper
    {
        public const int LogoSize = 300;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        /// <summary>
        /// Loads an image file and normalizes it into an exact 300x300 PNG encoded as Base64.
        /// Preserves aspect ratio centered inside the 300x300 canvas.
        /// </summary>
        public static string NormalizeImageFileTo300x300PngBase64(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("Selected image file was not found.", filePath);

            using (Image source = Image.FromFile(filePath))
            using (var canvas = new Bitmap(LogoSize, LogoSize, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(canvas))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;

                    double ratioX = (double)LogoSize / source.Width;
                    double ratioY = (double)LogoSize / source.Height;
                    double ratio = Math.Min(ratioX, ratioY);

                    int targetW = Math.Max(1, (int)Math.Round(source.Width * ratio));
                    int targetH = Math.Max(1, (int)Math.Round(source.Height * ratio));
                    int posX = (LogoSize - targetW) / 2;
                    int posY = (LogoSize - targetH) / 2;

                    g.DrawImage(source, new Rectangle(posX, posY, targetW, targetH));
                }

                using (var ms = new MemoryStream())
                {
                    canvas.Save(ms, ImageFormat.Png);
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public static Image DecodePngBase64(string base64)
        {
            if (string.IsNullOrEmpty(base64))
                return null;

            byte[] bytes = Convert.FromBase64String(base64);
            using (var ms = new MemoryStream(bytes))
            using (var temp = Image.FromStream(ms))
            {
                return new Bitmap(temp);
            }
        }

        public static void ApplyLogo(PictureBox pictureBox, Label placeholderLabel)
        {
            if (pictureBox == null)
                return;

            Image previous = pictureBox.Image;
            pictureBox.Image = null;
            if (previous != null)
                previous.Dispose();

            try
            {
                var adminSvc = new AdminService(DatabaseService.ConnectionString);
                string base64 = adminSvc.GetCompanyLogoBase64();
                Image decoded = DecodePngBase64(base64);
                pictureBox.Image = decoded;
                if (placeholderLabel != null)
                    placeholderLabel.Visible = (decoded == null);
            }
            catch
            {
                if (placeholderLabel != null)
                    placeholderLabel.Visible = true;
            }
        }

        /// <summary>
        /// Returns an Icon derived from the Company Logo (if configured) or a built-in
        /// Pomodoro application emblem icon. Safe across Win7 SP1 / Win10 / Win11.
        /// </summary>
        public static Icon GetApplicationOrCompanyIcon()
        {
            Bitmap iconBitmap = null;
            try
            {
                var adminSvc = new AdminService(DatabaseService.ConnectionString);
                string base64 = adminSvc.GetCompanyLogoBase64();
                if (!string.IsNullOrEmpty(base64))
                {
                    using (Image decoded = DecodePngBase64(base64))
                    {
                        if (decoded != null)
                        {
                            iconBitmap = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
                            using (Graphics g = Graphics.FromImage(iconBitmap))
                            {
                                g.Clear(Color.Transparent);
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g.DrawImage(decoded, new Rectangle(0, 0, 64, 64));
                            }
                        }
                    }
                }
            }
            catch { }

            if (iconBitmap == null)
                iconBitmap = CreateDefaultPomodoroBitmap();

            IntPtr hIcon = IntPtr.Zero;
            try
            {
                hIcon = iconBitmap.GetHicon();
                using (Icon temp = Icon.FromHandle(hIcon))
                {
                    return (Icon)temp.Clone();
                }
            }
            catch
            {
                return SystemIcons.Application;
            }
            finally
            {
                if (hIcon != IntPtr.Zero)
                    DestroyIcon(hIcon);
                iconBitmap.Dispose();
            }
        }

        private static Bitmap CreateDefaultPomodoroBitmap()
        {
            var bmp = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (var bodyBrush = new SolidBrush(Color.FromArgb(225, 29, 72)))
                    g.FillEllipse(bodyBrush, 6, 14, 52, 44);

                using (var leafBrush = new SolidBrush(Color.FromArgb(16, 185, 129)))
                {
                    g.FillEllipse(leafBrush, 20, 6, 16, 12);
                    g.FillEllipse(leafBrush, 30, 6, 16, 12);
                }

                using (var stemPen = new Pen(Color.FromArgb(6, 95, 70), 4))
                    g.DrawLine(stemPen, 32, 4, 32, 16);

                using (var font = new Font("Segoe UI", 16, FontStyle.Bold))
                using (var textBrush = new SolidBrush(Color.White))
                {
                    g.DrawString("P", font, textBrush, 22, 23);
                }
            }
            return bmp;
        }
    }
}
