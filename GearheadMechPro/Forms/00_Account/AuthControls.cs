// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace GearheadMechPro.Forms
{
    // The colors and fonts of the sign in window. The brand panel uses the charcoal and teal of the ribbon's dark mode,
    // the form panel the light surfaces and teal accent of the dialogs, so the window fits both modes.
    internal static class AuthStyle
    {
        public static readonly Color Surface = Color.White;
        public static readonly Color Text = Color.FromArgb(28, 34, 41);            // #1C2229 GearheadTheme.Text
        public static readonly Color TextDim = Color.FromArgb(104, 112, 122);
        public static readonly Color Border = Color.FromArgb(214, 219, 225);
        public static readonly Color BorderHover = Color.FromArgb(170, 180, 190);
        public static readonly Color Accent = Color.FromArgb(44, 143, 152);         // #2C8F98 light mode accent
        public static readonly Color AccentHover = Color.FromArgb(36, 124, 132);
        public static readonly Color AccentPressed = Color.FromArgb(29, 104, 111);
        public static readonly Color AccentSoft = Color.FromArgb(214, 238, 242);    // #D6EEF2 GearheadTheme.AccentLight
        public static readonly Color AccentBright = Color.FromArgb(7, 154, 176);    // #079AB0 dark mode accent
        public static readonly Color Error = Color.FromArgb(196, 52, 52);
        public static readonly Color ErrorSoft = Color.FromArgb(253, 236, 236);
        public static readonly Color Track = Color.FromArgb(241, 243, 245);
        public static readonly Color Disabled = Color.FromArgb(160, 196, 200);
        // Brand panel
        public static readonly Color BrandTop = Color.FromArgb(33, 30, 28);         // #211E1C GearheadTheme.Header (dark)
        public static readonly Color BrandBottom = Color.FromArgb(24, 38, 42);
        public static readonly Color BrandText = Color.FromArgb(237, 233, 230);     // #EDE9E6
        public static readonly Color BrandTextDim = Color.FromArgb(159, 154, 149);  // #9F9A95
        //
        public const string FontName = "Segoe UI";
        public const string FontNameSemibold = "Segoe UI Semibold";

        public static GraphicsPath RoundedRectangle(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }
    }

    // A control painted by itself on a parent it never covers with a background of its own
    internal abstract class AuthPaintedControl : Control
    {
        protected AuthPaintedControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = AuthStyle.Surface;
            // Only the controls that take input are tab stops; a text field's own text box is the stop, not the field
            TabStop = false;
        }
    }

    // A text box with a rounded border, a focus ring, an error state and, for a password, a show/hide toggle
    internal sealed class AuthTextField : AuthPaintedControl
    {
        private readonly TextBox _textBox;
        private bool _hasError;
        private bool _isPassword;
        private bool _revealed;
        private bool _hover;
        private bool _eyeHover;
        private Rectangle _eyeBounds;

        public event EventHandler EnterPressed;

        public AuthTextField()
        {
            Cursor = Cursors.IBeam;
            _textBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font(AuthStyle.FontName, 10.5f),
                BackColor = AuthStyle.Surface,
                ForeColor = AuthStyle.Text,
            };
            _textBox.GotFocus += (s, e) => Invalidate();
            _textBox.LostFocus += (s, e) => Invalidate();
            _textBox.TextChanged += (s, e) => OnTextChanged(EventArgs.Empty);
            _textBox.MouseEnter += (s, e) => { _hover = true; Invalidate(); };
            _textBox.MouseLeave += (s, e) => { _hover = ClientRectangle.Contains(PointToClient(MousePosition)); Invalidate(); };
            _textBox.KeyDown += TextBox_KeyDown;
            Controls.Add(_textBox);
            Height = 40;
        }

        public override string Text
        {
            get { return _textBox.Text; }
            set { _textBox.Text = value; }
        }
        public string Placeholder
        {
            get { return _textBox.PlaceholderText; }
            set { _textBox.PlaceholderText = value; }
        }
        public bool IsPassword
        {
            get { return _isPassword; }
            set
            {
                _isPassword = value;
                _textBox.UseSystemPasswordChar = value && !_revealed;
                PerformLayout();
                Invalidate();
            }
        }
        public bool HasError
        {
            get { return _hasError; }
            set
            {
                if (_hasError == value) return;
                _hasError = value;
                Invalidate();
            }
        }
        public int MaxLength
        {
            get { return _textBox.MaxLength; }
            set { _textBox.MaxLength = value; }
        }
        public bool ReadOnlyField
        {
            get { return _textBox.ReadOnly; }
            set { _textBox.ReadOnly = value; _textBox.BackColor = AuthStyle.Surface; }
        }
        public void SelectAllText()
        {
            _textBox.Focus();
            _textBox.SelectAll();
        }
        public new bool Focus()
        {
            return _textBox.Focus();
        }
        public override bool Focused { get { return _textBox.Focused; } }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _textBox.Focus();
        }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_textBox == null) return;
            int eyeWidth = _isPassword ? 34 : 0;
            int left = 13;
            _textBox.Location = new Point(left, (Height - _textBox.Height) / 2);
            _textBox.Width = Math.Max(10, Width - left * 2 - eyeWidth + (eyeWidth > 0 ? 6 : 0));
            _eyeBounds = _isPassword ? new Rectangle(Width - eyeWidth - 4, (Height - 28) / 2, 30, 28) : Rectangle.Empty;
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_eyeBounds.Contains(e.Location))
            {
                _revealed = !_revealed;
                _textBox.UseSystemPasswordChar = !_revealed;
                Invalidate();
            }
            _textBox.Focus();
            _textBox.SelectionStart = _textBox.TextLength;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool eyeHover = _eyeBounds.Contains(e.Location);
            Cursor = eyeHover ? Cursors.Hand : Cursors.IBeam;
            if (eyeHover != _eyeHover || !_hover)
            {
                _eyeHover = eyeHover;
                _hover = true;
                Invalidate();
            }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = ClientRectangle.Contains(PointToClient(MousePosition));
            _eyeHover = false;
            Invalidate();
        }
        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                EnterPressed?.Invoke(this, EventArgs.Empty);
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            using (SolidBrush brush = new SolidBrush(Parent != null ? Parent.BackColor : AuthStyle.Surface))
                g.FillRectangle(brush, ClientRectangle);
            //
            bool focused = _textBox.Focused;
            RectangleF box = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
            // A soft ring around a focused field
            if (focused || _hasError)
            {
                Color ring = _hasError ? Color.FromArgb(60, AuthStyle.Error) : Color.FromArgb(70, AuthStyle.Accent);
                using (GraphicsPath glow = AuthStyle.RoundedRectangle(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 8))
                using (Pen pen = new Pen(ring, 3f))
                    g.DrawPath(pen, glow);
            }
            using (GraphicsPath path = AuthStyle.RoundedRectangle(box, 7))
            {
                using (SolidBrush brush = new SolidBrush(AuthStyle.Surface)) g.FillPath(brush, path);
                Color border = _hasError ? AuthStyle.Error
                             : focused ? AuthStyle.Accent
                             : _hover ? AuthStyle.BorderHover : AuthStyle.Border;
                using (Pen pen = new Pen(border, focused || _hasError ? 1.5f : 1f)) g.DrawPath(pen, path);
            }
            if (_isPassword) PaintEye(g);
        }
        private void PaintEye(Graphics g)
        {
            Color color = _eyeHover ? AuthStyle.Accent : AuthStyle.TextDim;
            float cx = _eyeBounds.X + _eyeBounds.Width / 2f;
            float cy = _eyeBounds.Y + _eyeBounds.Height / 2f;
            using (Pen pen = new Pen(color, 1.5f))
            {
                using (GraphicsPath eye = new GraphicsPath())
                {
                    eye.AddBezier(cx - 9, cy, cx - 5, cy - 6, cx + 5, cy - 6, cx + 9, cy);
                    eye.AddBezier(cx + 9, cy, cx + 5, cy + 6, cx - 5, cy + 6, cx - 9, cy);
                    g.DrawPath(pen, eye);
                }
                g.DrawEllipse(pen, cx - 2.6f, cy - 2.6f, 5.2f, 5.2f);
                if (!_revealed) g.DrawLine(pen, cx - 8, cy + 7, cx + 8, cy - 7);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) _textBox.Font.Dispose();
            base.Dispose(disposing);
        }
    }

    // A rounded push button: filled with the accent (primary) or outlined (secondary); shows a spinner while busy
    internal sealed class AuthButton : AuthPaintedControl, IButtonControl
    {
        private bool _hover;
        private bool _pressed;
        private bool _busy;
        private float _spin;
        private readonly Timer _timer = new Timer { Interval = 30 };

        public AuthButton()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            Height = 44;
            Cursor = Cursors.Hand;
            Font = new Font(AuthStyle.FontNameSemibold, 10.5f);
            TabStop = true;
            _timer.Tick += (s, e) => { _spin = (_spin + 12) % 360; Invalidate(); };
        }

        public bool Primary { get; set; } = true;
        public DialogResult DialogResult { get; set; }
        public bool Busy
        {
            get { return _busy; }
            set
            {
                _busy = value;
                _timer.Enabled = value;
                Cursor = value ? Cursors.WaitCursor : Cursors.Hand;
                Invalidate();
            }
        }
        public void NotifyDefault(bool value) { }
        public void PerformClick()
        {
            if (Enabled && !_busy) OnClick(EventArgs.Empty);
        }
        protected override void OnClick(EventArgs e)
        {
            if (_busy) return;
            base.OnClick(e);
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _pressed = true; Focus(); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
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
                PerformClick();
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            using (SolidBrush brush = new SolidBrush(Parent != null ? Parent.BackColor : AuthStyle.Surface))
                g.FillRectangle(brush, ClientRectangle);
            //
            RectangleF box = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            Color fill, text, border;
            if (Primary)
            {
                fill = !Enabled ? AuthStyle.Disabled : _pressed ? AuthStyle.AccentPressed
                     : _hover || _busy ? AuthStyle.AccentHover : AuthStyle.Accent;
                text = Color.White;
                border = fill;
            }
            else
            {
                fill = _pressed ? AuthStyle.AccentSoft : _hover ? AuthStyle.Track : AuthStyle.Surface;
                text = Enabled ? AuthStyle.Text : AuthStyle.TextDim;
                border = _hover ? AuthStyle.BorderHover : AuthStyle.Border;
            }
            using (GraphicsPath path = AuthStyle.RoundedRectangle(box, 8))
            {
                using (SolidBrush brush = new SolidBrush(fill)) g.FillPath(brush, path);
                using (Pen pen = new Pen(border)) g.DrawPath(pen, path);
            }
            if (Focused && ShowFocusCues && !_busy)
            {
                using (GraphicsPath ring = AuthStyle.RoundedRectangle(new RectangleF(3.5f, 3.5f, Width - 7f, Height - 7f), 6))
                using (Pen pen = new Pen(Color.FromArgb(150, Primary ? Color.White : AuthStyle.Accent), 1.2f))
                    g.DrawPath(pen, ring);
            }
            //
            Size size = TextRenderer.MeasureText(g, Text, Font);
            int spinner = _busy ? 24 : 0;
            int x = (Width - size.Width - spinner) / 2;
            if (_busy)
            {
                RectangleF arc = new RectangleF(x, Height / 2f - 8, 16, 16);
                using (Pen track = new Pen(Color.FromArgb(70, text), 2f)) g.DrawEllipse(track, arc);
                using (Pen pen = new Pen(text, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(pen, arc, _spin, 100);
            }
            TextRenderer.DrawText(g, Text, Font, new Point(x + spinner, (Height - size.Height) / 2), text,
                                  TextFormatFlags.NoPrefix);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // Two tabs on a track, the selected one a raised pill that slides to its place
    internal sealed class AuthSegmented : AuthPaintedControl
    {
        private string[] _items = new string[0];
        private int _selectedIndex;
        private int _hoverIndex = -1;
        private float _pillX = -1;
        private readonly Timer _timer = new Timer { Interval = 15 };
        private readonly Font _font = new Font(AuthStyle.FontName, 10f);
        private readonly Font _fontSelected = new Font(AuthStyle.FontNameSemibold, 10f);

        public event EventHandler SelectedIndexChanged;

        public AuthSegmented()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            Height = 40;
            Cursor = Cursors.Hand;
            _timer.Tick += Timer_Tick;
        }

        public string[] Items
        {
            get { return _items; }
            set { _items = value ?? new string[0]; Invalidate(); }
        }
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value < 0 || value >= _items.Length || value == _selectedIndex) return;
                _selectedIndex = value;
                if (IsHandleCreated && Visible) _timer.Start();
                else _pillX = -1;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        private float SegmentWidth { get { return _items.Length == 0 ? Width : (Width - 8f) / _items.Length; } }
        private float TargetX { get { return 4f + _selectedIndex * SegmentWidth; } }

        private void Timer_Tick(object sender, EventArgs e)
        {
            float target = TargetX;
            if (_pillX < 0) _pillX = target;
            _pillX += (target - _pillX) * 0.35f;
            if (Math.Abs(target - _pillX) < 0.5f)
            {
                _pillX = target;
                _timer.Stop();
            }
            Invalidate();
        }
        private int IndexAt(Point point)
        {
            if (_items.Length == 0) return -1;
            int index = (int)((point.X - 4) / SegmentWidth);
            return Math.Max(0, Math.Min(_items.Length - 1, index));
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            SelectedIndex = IndexAt(e.Location);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = IndexAt(e.Location);
            if (index != _hoverIndex) { _hoverIndex = index; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left) SelectedIndex = Math.Max(0, _selectedIndex - 1);
            else if (e.KeyCode == Keys.Right) SelectedIndex = Math.Min(_items.Length - 1, _selectedIndex + 1);
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _pillX = -1;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            using (SolidBrush brush = new SolidBrush(Parent != null ? Parent.BackColor : AuthStyle.Surface))
                g.FillRectangle(brush, ClientRectangle);
            using (GraphicsPath track = AuthStyle.RoundedRectangle(new RectangleF(0, 0, Width - 1, Height - 1), 9))
            using (SolidBrush brush = new SolidBrush(AuthStyle.Track))
                g.FillPath(brush, track);
            if (_items.Length == 0) return;
            //
            if (_pillX < 0) _pillX = TargetX;
            RectangleF pill = new RectangleF(_pillX, 4, SegmentWidth, Height - 9);
            // A soft shadow under the pill
            using (GraphicsPath shadow = AuthStyle.RoundedRectangle(new RectangleF(pill.X, pill.Y + 1.5f, pill.Width, pill.Height), 7))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(22, 0, 0, 0)))
                g.FillPath(brush, shadow);
            using (GraphicsPath path = AuthStyle.RoundedRectangle(pill, 7))
            {
                using (SolidBrush brush = new SolidBrush(AuthStyle.Surface)) g.FillPath(brush, path);
                if (Focused && ShowFocusCues)
                    using (Pen pen = new Pen(AuthStyle.Accent, 1.2f)) g.DrawPath(pen, path);
            }
            for (int i = 0; i < _items.Length; i++)
            {
                bool selected = i == _selectedIndex;
                Rectangle bounds = new Rectangle((int)(4 + i * SegmentWidth), 0, (int)SegmentWidth, Height);
                Color color = selected ? AuthStyle.Text : i == _hoverIndex ? AuthStyle.Text : AuthStyle.TextDim;
                TextRenderer.DrawText(g, _items[i], selected ? _fontSelected : _font, bounds, color,
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _font.Dispose();
                _fontSelected.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // A check box with a rounded box filled with the accent when checked
    internal sealed class AuthCheckBox : AuthPaintedControl
    {
        private bool _checked;
        private bool _hover;

        public event EventHandler CheckedChanged;

        public AuthCheckBox()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            TabStop = true;
            Height = 22;
            Cursor = Cursors.Hand;
            Font = new Font(AuthStyle.FontName, 9.75f);
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            Checked = !Checked;
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space) { e.Handled = true; Checked = !Checked; }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            using (SolidBrush brush = new SolidBrush(Parent != null ? Parent.BackColor : AuthStyle.Surface))
                g.FillRectangle(brush, ClientRectangle);
            RectangleF box = new RectangleF(1, (Height - 18) / 2f, 18, 18);
            using (GraphicsPath path = AuthStyle.RoundedRectangle(box, 4.5f))
            {
                if (_checked)
                {
                    using (SolidBrush brush = new SolidBrush(_hover ? AuthStyle.AccentHover : AuthStyle.Accent)) g.FillPath(brush, path);
                    using (Pen pen = new Pen(Color.White, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        g.DrawLines(pen, new[] { new PointF(box.X + 4.5f, box.Y + 9.5f), new PointF(box.X + 7.8f, box.Y + 12.6f),
                                                 new PointF(box.X + 13.5f, box.Y + 5.8f) });
                }
                else
                {
                    using (SolidBrush brush = new SolidBrush(AuthStyle.Surface)) g.FillPath(brush, path);
                    using (Pen pen = new Pen(_hover ? AuthStyle.Accent : AuthStyle.BorderHover, 1.2f)) g.DrawPath(pen, path);
                }
                if (Focused && ShowFocusCues)
                    using (GraphicsPath ring = AuthStyle.RoundedRectangle(RectangleF.Inflate(box, 2.5f, 2.5f), 6))
                    using (Pen pen = new Pen(Color.FromArgb(110, AuthStyle.Accent), 1.5f))
                        g.DrawPath(pen, ring);
            }
            Size size = TextRenderer.MeasureText(g, Text, Font);
            TextRenderer.DrawText(g, Text, Font, new Point(28, (Height - size.Height) / 2), AuthStyle.Text, TextFormatFlags.NoPrefix);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) Font.Dispose();
            base.Dispose(disposing);
        }
    }

    // A text link in the accent color, underlined under the mouse
    internal sealed class AuthLink : Label
    {
        private readonly Font _font;
        private readonly Font _fontHover;

        public AuthLink()
        {
            _font = new Font(AuthStyle.FontNameSemibold, 9.75f);
            _fontHover = new Font(AuthStyle.FontNameSemibold, 9.75f, FontStyle.Underline);
            Font = _font;
            ForeColor = AuthStyle.Accent;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            AutoSize = true;
            UseMnemonic = false;
            TabStop = true;
            SetStyle(ControlStyles.Selectable, true);
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Font = _fontHover; ForeColor = AuthStyle.AccentHover; }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Font = _font; ForeColor = AuthStyle.Accent; }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.Handled = true; OnClick(EventArgs.Empty); }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _font.Dispose();
                _fontHover.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // The initials of an account on a teal disc
    internal sealed class AuthAvatar : AuthPaintedControl
    {
        private string _initials = "";
        public string Initials
        {
            get { return _initials; }
            set { _initials = value ?? ""; Invalidate(); }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            using (SolidBrush brush = new SolidBrush(Parent != null ? Parent.BackColor : AuthStyle.Surface))
                g.FillRectangle(brush, ClientRectangle);
            int size = Math.Min(Width, Height) - 2;
            RectangleF disc = new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size);
            using (Pen ring = new Pen(AuthStyle.AccentSoft, 4f)) g.DrawEllipse(ring, RectangleF.Inflate(disc, -2, -2));
            RectangleF inner = RectangleF.Inflate(disc, -5, -5);
            using (LinearGradientBrush brush = new LinearGradientBrush(inner, AuthStyle.AccentBright, AuthStyle.AccentPressed, 45f))
                g.FillEllipse(brush, inner);
            using (Font font = new Font(AuthStyle.FontNameSemibold, Math.Max(8f, size * 0.26f), GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, _initials, font, Rectangle.Round(inner), Color.White,
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // The close button of the window
    internal sealed class AuthCloseButton : AuthPaintedControl
    {
        private bool _hover;
        public AuthCloseButton()
        {
            Size = new Size(32, 32);
            Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            using (SolidBrush brush = new SolidBrush(Parent != null ? Parent.BackColor : AuthStyle.Surface))
                g.FillRectangle(brush, ClientRectangle);
            if (_hover)
                using (GraphicsPath path = AuthStyle.RoundedRectangle(new RectangleF(0, 0, Width - 1, Height - 1), 8))
                using (SolidBrush brush = new SolidBrush(AuthStyle.Track))
                    g.FillPath(brush, path);
            float c = Width / 2f, r = 5.5f;
            using (Pen pen = new Pen(_hover ? AuthStyle.Text : AuthStyle.TextDim, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(pen, c - r, c - r, c + r, c + r);
                g.DrawLine(pen, c + r, c - r, c - r, c + r);
            }
        }
    }

    // A thin bar that shows how strong a password is
    internal sealed class AuthStrengthMeter : AuthPaintedControl
    {
        private int _strength;
        private static readonly Color[] _colors =
        {
            AuthStyle.Track, Color.FromArgb(214, 69, 65), Color.FromArgb(230, 145, 56), Color.FromArgb(68, 160, 120),
            Color.FromArgb(44, 143, 152)
        };
        public int Strength
        {
            get { return _strength; }
            set { _strength = Math.Max(0, Math.Min(4, value)); Invalidate(); }
        }
        public static string Describe(int strength)
        {
            switch (strength)
            {
                case 1: return "Weak";
                case 2: return "Fair";
                case 3: return "Good";
                case 4: return "Strong";
                default: return "";
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            AuthStyle.Smooth(g);
            using (SolidBrush brush = new SolidBrush(Parent != null ? Parent.BackColor : AuthStyle.Surface))
                g.FillRectangle(brush, ClientRectangle);
            float gap = 5f;
            float width = (Width - gap * 3) / 4f;
            for (int i = 0; i < 4; i++)
            {
                Color color = i < _strength ? _colors[_strength] : AuthStyle.Track;
                using (GraphicsPath path = AuthStyle.RoundedRectangle(new RectangleF(i * (width + gap), 0, width, Height - 1), 2))
                using (SolidBrush brush = new SolidBrush(color))
                    g.FillPath(brush, path);
            }
        }
    }

    // The left panel: the product, what it does, and the progress of the start
    internal sealed class AuthBrandPanel : Panel
    {
        private readonly Timer _timer = new Timer { Interval = 16 };
        private readonly Image _artwork;
        private readonly Image _logo;
        private float _phase;
        private bool _loading = true;
        private string _status = "Loading Gearhead Mech Pro";
        private string _version = "";
        private Rectangle _barBounds;
        private readonly Font _fontTitle = new Font(AuthStyle.FontNameSemibold, 17f);
        private readonly Font _fontTagline = new Font(AuthStyle.FontName, 10.5f);
        private readonly Font _fontFeature = new Font(AuthStyle.FontName, 10f);
        private readonly Font _fontStatus = new Font(AuthStyle.FontName, 9f);
        private readonly string[] _features =
        {
            "Import, repair and mesh CAD geometry",
            "Set up and run CalculiX analyses",
            "Explore results and automate with Python",
        };

        public AuthBrandPanel(Image artwork, Image logo)
        {
            _artwork = artwork;
            _logo = logo;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            _timer.Tick += (s, e) =>
            {
                _phase = (_phase + 0.012f) % 1.6f;
                Invalidate(_barBounds);
            };
            _timer.Start();
        }

        public string Product { get; set; } = "Gearhead Mech Pro";
        public string Version
        {
            get { return _version; }
            set { _version = value ?? ""; Invalidate(); }
        }
        public string Status
        {
            get { return _status; }
            set { _status = value ?? ""; Invalidate(); }
        }
        public bool Loading
        {
            get { return _loading; }
            set
            {
                _loading = value;
                _timer.Enabled = value;
                Invalidate();
            }
        }
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            _barBounds = new Rectangle(40, Height - 40, Width - 80, 4);
        }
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
            int left = 40;
            int top = 44;
            if (_logo != null) g.DrawImage(_logo, new Rectangle(left, top, 32, 32));
            TextRenderer.DrawText(g, Product, _fontTitle, new Point(left + 42, top + 1), AuthStyle.BrandText, TextFormatFlags.NoPrefix);
            // Accent rule
            using (SolidBrush brush = new SolidBrush(AuthStyle.AccentBright))
                g.FillRectangle(brush, left, top + 52, 36, 3);
            Rectangle tagline = new Rectangle(left, top + 68, Width - left * 2, 48);
            TextRenderer.DrawText(g, "The graphical pre- and post-processor for the free CalculiX finite element solver.",
                                  _fontTagline, tagline, AuthStyle.BrandTextDim, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            // The artwork on a card
            int cardTop = top + 132;
            Rectangle card = new Rectangle(left, cardTop, Width - left * 2, 140);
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
                y += 32;
            }
            // Status and progress of the start
            TextRenderer.DrawText(g, _status, _fontStatus, new Point(_barBounds.X, _barBounds.Y - 22), AuthStyle.BrandTextDim,
                                  TextFormatFlags.NoPrefix);
            Size version = TextRenderer.MeasureText(g, _version, _fontStatus);
            TextRenderer.DrawText(g, _version, _fontStatus, new Point(_barBounds.Right - version.Width, _barBounds.Y - 22),
                                  AuthStyle.BrandTextDim, TextFormatFlags.NoPrefix);
            using (GraphicsPath track = AuthStyle.RoundedRectangle(_barBounds, 2))
            {
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) g.FillPath(brush, track);
                Region clip = g.Clip;
                g.SetClip(track, CombineMode.Intersect);
                using (SolidBrush brush = new SolidBrush(AuthStyle.AccentBright))
                {
                    if (_loading)
                    {
                        // A segment that sweeps across the track
                        float width = _barBounds.Width * 0.35f;
                        float x = _barBounds.X - width + (_barBounds.Width + width) * _phase;   // past 1 it rests off the track
                        g.FillRectangle(brush, x, _barBounds.Y, width, _barBounds.Height);
                    }
                    else g.FillRectangle(brush, _barBounds);
                }
                g.Clip = clip;
            }
            // The copyright notice of the code base is shown in Help - About, as it was by the startup splash
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _fontTitle.Dispose();
                _fontTagline.Dispose();
                _fontFeature.Dispose();
                _fontStatus.Dispose();
                _artwork?.Dispose();
                _logo?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
