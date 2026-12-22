// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors: Gearhead Mech Pro fork

using GearheadMechPro.Properties;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GearheadMechPro.Forms
{
    // Help - About: the product, its sponsors and contributors, and the copyright notice of the code base (the GPLv3
    // Appropriate Legal Notices). It has the look of the sign in window: a charcoal brand panel and a light content panel.
    public sealed class FrmAbout : Form
    {
        // Variables
        private const int BrandWidth = 340;
        private const int FormWidth = 820;
        private const int FormHeight = 540;
        private const int ContentLeft = 40;
        private const int ContentWidth = FormWidth - BrandWidth - 2 * ContentLeft;
        //
        private AboutBrandPanel _brand;
        private Panel _content;
        private readonly ToolTip _toolTip = new ToolTip();


        // Constructors
        public FrmAbout()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(FormWidth, FormHeight);
            BackColor = AuthStyle.Surface;
            Font = new Font(AuthStyle.FontName, 9.75f);
            Text = "About " + Globals.ProductName;
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
            //
            BuildBrand();
            BuildContent();
            ResumeLayout(false);
        }


        // Building
        private void BuildBrand()
        {
            Image artwork = null;
            Image logo = null;
            try { artwork = new Random().Next(2) == 0 ? Resources.Splash_01 : Resources.Splash_02; } catch (Exception) { }
            try
            {
                using (Icon appIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath))
                using (Icon icon = new Icon(appIcon, 32, 32))
                    logo = icon.ToBitmap();
            }
            catch (Exception) { }
            _brand = new AboutBrandPanel(artwork, logo)
            {
                Bounds = new Rectangle(0, 0, BrandWidth, FormHeight),
                Product = Globals.ProductName,
                Version = Globals.VersionText.Trim(),
            };
            _brand.MouseDown += DragWindow_MouseDown;
            Controls.Add(_brand);
        }
        private void BuildContent()
        {
            _content = new Panel
            {
                Bounds = new Rectangle(BrandWidth, 0, FormWidth - BrandWidth, FormHeight),
                BackColor = AuthStyle.Surface,
            };
            _content.MouseDown += DragWindow_MouseDown;
            Controls.Add(_content);
            //
            AuthCloseButton close = new AuthCloseButton { Location = new Point(_content.Width - 44, 12), TabStop = false };
            close.Click += (s, e) => Close();
            _toolTip.SetToolTip(close, "Close");
            _content.Controls.Add(close);
            // Title
            int y = 40;
            _content.Controls.Add(NewLabel(new Rectangle(ContentLeft, y, ContentWidth, 40), AuthStyle.FontNameSemibold, 20f,
                                           AuthStyle.Text, "About"));
            _content.Controls.Add(NewLabel(new Rectangle(ContentLeft, y + 42, ContentWidth, 22), AuthStyle.FontName, 10f,
                                           AuthStyle.TextDim, "The organizations that support " + Globals.ProductName + "."));
            // Sponsors
            y = 124;
            _content.Controls.Add(NewSectionLabel("SPONSORS", y));
            y += 24;
            _content.Controls.Add(NewCard(y, "KI", "KIMM", "Korean Institute of Machinery & Materials",
                                          "https://www.kimm.re.kr/eng", 0));
            y += 62;
            _content.Controls.Add(NewCard(y, "SD", "SmartDO", "Smart Design Optimization", "https://www.smartdo.co/", 1));
            // Technology contributors
            y += 78;
            _content.Controls.Add(NewSectionLabel("TECHNOLOGY CONTRIBUTORS", y));
            y += 24;
            _content.Controls.Add(NewCard(y, "CG", "Capgemini NL", "Bidirectional mesh converter",
                                          "https://www.capgemini.com/", 2));
            // Legal notice
            y += 78;
            Panel divider = new Panel { Bounds = new Rectangle(ContentLeft, y, ContentWidth, 1), BackColor = AuthStyle.Border };
            _content.Controls.Add(divider);
            y += 14;
            _content.Controls.Add(NewLabel(new Rectangle(ContentLeft, y, ContentWidth, 20), AuthStyle.FontNameSemibold, 9.25f,
                                           AuthStyle.Text, "Copyright © 2016-2026 Matej Borovinšek"));
            _content.Controls.Add(NewLabel(new Rectangle(ContentLeft, y + 20, ContentWidth, 38), AuthStyle.FontName, 8.75f,
                                           AuthStyle.TextDim,
                                           "Free software under the GNU General Public License v3. " +
                                           "It comes with absolutely no warranty."));
            // Footer
            AuthLink homePage = new AuthLink { Text = "Project home page", TabIndex = 3 };
            homePage.Location = new Point(ContentLeft, FormHeight - 40 - 22);
            homePage.Click += (s, e) => OpenUrl(Globals.HomePage);
            _toolTip.SetToolTip(homePage, Globals.HomePage);
            _content.Controls.Add(homePage);
            //
            AuthButton closeButton = new AuthButton
            {
                Bounds = new Rectangle(ContentLeft + ContentWidth - 120, FormHeight - 40 - 42, 120, 42),
                Text = "Close",
                TabIndex = 4,
            };
            closeButton.Click += (s, e) => Close();
            _content.Controls.Add(closeButton);
            AcceptButton = closeButton;
            CancelButton = closeButton;
        }
        private static Label NewLabel(Rectangle bounds, string fontName, float size, Color color, string text)
        {
            return new Label
            {
                Bounds = bounds,
                Font = new Font(fontName, size),
                ForeColor = color,
                BackColor = Color.Transparent,
                UseMnemonic = false,
                AutoEllipsis = true,
                Text = text,
            };
        }
        private static Label NewSectionLabel(string text, int y)
        {
            return NewLabel(new Rectangle(ContentLeft, y, ContentWidth, 18), AuthStyle.FontNameSemibold, 8.25f,
                            AuthStyle.TextDim, text);
        }
        private AboutLinkCard NewCard(int y, string initials, string title, string description, string url, int tabIndex)
        {
            AboutLinkCard card = new AboutLinkCard
            {
                Bounds = new Rectangle(ContentLeft, y, ContentWidth, 56),
                Initials = initials,
                Title = title,
                Description = description,
                TabIndex = tabIndex,
            };
            card.Click += (s, e) => OpenUrl(url);
            _toolTip.SetToolTip(card, url);
            return card;
        }
        private static void OpenUrl(string url)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception) { }
        }


        // Window
        protected override CreateParams CreateParams
        {
            get
            {
                const int CS_DROPSHADOW = 0x00020000;
                CreateParams createParams = base.CreateParams;
                createParams.ClassStyle |= CS_DROPSHADOW;
                return createParams;
            }
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Rounded corners on Windows 11; ignored by earlier versions
            try
            {
                int preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            }
            catch (Exception) { }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(AuthStyle.Border))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
        private void DragWindow_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) _toolTip.Dispose();
            base.Dispose(disposing);
        }


        // Native
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HTCAPTION = 2;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    }

    // A sponsor or contributor: a card with a badge, a name and a description that opens its web site
    internal sealed class AboutLinkCard : AuthPaintedControl
    {
        private bool _hover;
        private bool _pressed;
        private string _initials = "";
        private string _title = "";
        private string _description = "";
        private readonly Font _fontTitle = new Font(AuthStyle.FontNameSemibold, 10.5f);
        private readonly Font _fontDescription = new Font(AuthStyle.FontName, 9f);
        private readonly Font _fontBadge = new Font(AuthStyle.FontNameSemibold, 9.75f);

        public AboutLinkCard()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public string Initials { get { return _initials; } set { _initials = value ?? ""; Invalidate(); } }
        public string Title { get { return _title; } set { _title = value ?? ""; Invalidate(); } }
        public string Description { get { return _description; } set { _description = value ?? ""; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _pressed = true; Focus(); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            using (SolidBrush brush = new SolidBrush(Parent != null ? Parent.BackColor : AuthStyle.Surface))
                g.FillRectangle(brush, ClientRectangle);
            // Card
            bool active = _hover || (Focused && ShowFocusCues);
            Color fill = _pressed ? AuthStyle.AccentSoft : _hover ? Color.FromArgb(240, 248, 249) : AuthStyle.Surface;
            Color border = active ? AuthStyle.Accent : AuthStyle.Border;
            using (GraphicsPath path = AuthStyle.RoundedRectangle(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10))
            {
                using (SolidBrush brush = new SolidBrush(fill)) g.FillPath(brush, path);
                using (Pen pen = new Pen(border)) g.DrawPath(pen, path);
            }
            // Badge
            int badgeSize = 36;
            Rectangle badge = new Rectangle(10, (Height - badgeSize) / 2, badgeSize, badgeSize);
            using (GraphicsPath path = AuthStyle.RoundedRectangle(badge, 8))
            using (LinearGradientBrush brush = new LinearGradientBrush(badge, AuthStyle.AccentBright, AuthStyle.AccentPressed, 45f))
                g.FillPath(brush, path);
            TextRenderer.DrawText(g, _initials, _fontBadge, badge, Color.White,
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            // Text
            int textLeft = badge.Right + 12;
            int textWidth = Width - textLeft - 40;
            TextRenderer.DrawText(g, _title, _fontTitle, new Rectangle(textLeft, 8, textWidth, 22), AuthStyle.Text,
                                  TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _description, _fontDescription, new Rectangle(textLeft, 29, textWidth, 20), AuthStyle.TextDim,
                                  TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            // An arrow that leaves a box: the link opens in the browser
            float cx = Width - 22, cy = Height / 2f;
            using (Pen pen = new Pen(active ? AuthStyle.Accent : AuthStyle.TextDim, 1.6f)
                   { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawLines(pen, new[] { new PointF(cx - 1, cy - 6), new PointF(cx - 6, cy - 6), new PointF(cx - 6, cy + 6),
                                         new PointF(cx + 6, cy + 6), new PointF(cx + 6, cy + 1) });
                g.DrawLine(pen, cx - 1, cy + 1, cx + 6, cy - 6);
                g.DrawLines(pen, new[] { new PointF(cx + 1, cy - 6), new PointF(cx + 6, cy - 6), new PointF(cx + 6, cy - 1) });
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fontTitle.Dispose();
                _fontDescription.Dispose();
                _fontBadge.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // The brand panel of the About window, as the one of the sign in window but with the version in place of the progress
    internal sealed class AboutBrandPanel : Panel
    {
        private readonly Image _artwork;
        private readonly Image _logo;
        private readonly Font _fontTitle = new Font(AuthStyle.FontNameSemibold, 16f);
        private readonly Font _fontTagline = new Font(AuthStyle.FontName, 10f);
        private readonly Font _fontFeature = new Font(AuthStyle.FontName, 9.75f);
        private readonly Font _fontPill = new Font(AuthStyle.FontNameSemibold, 8.25f);
        private readonly Font _fontStatus = new Font(AuthStyle.FontName, 8.75f);
        private readonly string[] _features =
        {
            "Import, repair and mesh CAD geometry",
            "Set up and run CalculiX analyses",
            "Explore results and automate with Python",
        };

        public AboutBrandPanel(Image artwork, Image logo)
        {
            _artwork = artwork;
            _logo = logo;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        public string Product { get; set; } = "Gearhead Mech Pro";
        public string Version { get; set; } = "";

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            Rectangle all = ClientRectangle;
            using (LinearGradientBrush brush = new LinearGradientBrush(all, AuthStyle.BrandTop, AuthStyle.BrandBottom, 70f))
                g.FillRectangle(brush, all);
            // A teal glow in the lower corner
            using (GraphicsPath glow = new GraphicsPath())
            {
                glow.AddEllipse(-Width * 0.6f, Height * 0.45f, Width * 1.6f, Height * 0.9f);
                using (PathGradientBrush brush = new PathGradientBrush(glow))
                {
                    brush.CenterColor = Color.FromArgb(46, AuthStyle.AccentBright);
                    brush.SurroundColors = new[] { Color.FromArgb(0, AuthStyle.AccentBright) };
                    g.FillPath(brush, glow);
                }
            }
            // A faint grid, as on a drawing board
            using (Pen pen = new Pen(Color.FromArgb(10, 255, 255, 255)))
            {
                for (int x = 0; x < Width; x += 28) g.DrawLine(pen, x, 0, x, Height);
                for (int gy = 0; gy < Height; gy += 28) g.DrawLine(pen, 0, gy, Width, gy);
            }
            // Product
            int left = 36;
            int top = 40;
            if (_logo != null) g.DrawImage(_logo, new Rectangle(left, top, 32, 32));
            TextRenderer.DrawText(g, Product, _fontTitle, new Point(left + 42, top + 2), AuthStyle.BrandText, TextFormatFlags.NoPrefix);
            // Version pill under the accent rule
            using (SolidBrush brush = new SolidBrush(AuthStyle.AccentBright))
                g.FillRectangle(brush, left, top + 50, 36, 3);
            if (Version.Length > 0)
            {
                Size text = TextRenderer.MeasureText(g, Version, _fontPill);
                Rectangle pill = new Rectangle(left + 48, top + 42, text.Width + 16, 20);
                using (GraphicsPath path = AuthStyle.RoundedRectangle(pill, 10))
                {
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(40, AuthStyle.AccentBright))) g.FillPath(brush, path);
                    using (Pen pen = new Pen(Color.FromArgb(90, AuthStyle.AccentBright))) g.DrawPath(pen, path);
                }
                TextRenderer.DrawText(g, Version, _fontPill, pill, Color.FromArgb(150, 222, 230),
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            Rectangle tagline = new Rectangle(left, top + 74, Width - left * 2, 44);
            TextRenderer.DrawText(g, "The graphical pre- and post-processor for the free CalculiX finite element solver.",
                                  _fontTagline, tagline, AuthStyle.BrandTextDim, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            // The artwork on a card
            Rectangle card = new Rectangle(left, top + 132, Width - left * 2, 150);
            using (GraphicsPath shadow = AuthStyle.RoundedRectangle(new RectangleF(card.X, card.Y + 6, card.Width, card.Height), 12))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                g.FillPath(brush, shadow);
            using (GraphicsPath path = AuthStyle.RoundedRectangle(card, 12))
            {
                using (SolidBrush brush = new SolidBrush(Color.White)) g.FillPath(brush, path);
                if (_artwork != null)
                {
                    Region clip = g.Clip;
                    g.SetClip(path);
                    // The model of the splash artwork, under its title bar
                    Rectangle source = new Rectangle(0, 56, _artwork.Width, Math.Max(1, _artwork.Height - 56));
                    float scale = Math.Min((float)card.Width / source.Width, (float)card.Height / source.Height) * 1.02f;
                    int w = (int)(source.Width * scale), h = (int)(source.Height * scale);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(_artwork, new Rectangle(card.X + (card.Width - w) / 2, card.Y + (card.Height - h) / 2, w, h),
                                source, GraphicsUnit.Pixel);
                    g.Clip = clip;
                }
            }
            // Features
            int y = card.Bottom + 30;
            foreach (string feature in _features)
            {
                RectangleF dot = new RectangleF(left, y + 2, 18, 18);
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(48, AuthStyle.AccentBright))) g.FillEllipse(brush, dot);
                using (Pen pen = new Pen(AuthStyle.AccentBright, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { new PointF(dot.X + 5, dot.Y + 9.3f), new PointF(dot.X + 7.8f, dot.Y + 12f),
                                             new PointF(dot.X + 13f, dot.Y + 6.3f) });
                TextRenderer.DrawText(g, feature, _fontFeature, new Point(left + 30, y + 1), AuthStyle.BrandText, TextFormatFlags.NoPrefix);
                y += 30;
            }
            // Platform
            int bottom = Height - 40;
            using (Pen pen = new Pen(Color.FromArgb(34, 255, 255, 255)))
                g.DrawLine(pen, left, bottom - 12, Width - left, bottom - 12);
            TextRenderer.DrawText(g, "Windows · .NET " + Environment.Version.ToString(2), _fontStatus, new Point(left, bottom),
                                  AuthStyle.BrandTextDim, TextFormatFlags.NoPrefix);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fontTitle.Dispose();
                _fontTagline.Dispose();
                _fontFeature.Dispose();
                _fontPill.Dispose();
                _fontStatus.Dispose();
                _artwork?.Dispose();
                _logo?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
