// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace UserControls
{
    // The colors of the Gearhead Mech Pro user interface.
    //
    // The frame of the main window - the ribbon, the tool bars under it and the status bar - is dark: warm charcoal
    // panels with a teal accent for the selected tab, hover and the checked state. The dialogs and the panels inside the
    // window keep light steel strips with the same teal accent.
    //
    // Install() makes the light renderer the renderer of every strip on the calling thread that keeps the default
    // RenderMode (ManagerRenderMode). ApplyDark(strip) gives one strip the dark renderer. Apply(form) colors the strips
    // and the splitters of a form. Nothing here changes what a control does - only how it is painted.
    public static class GearheadTheme
    {
        // Palette
        // The frame of the main window - the ribbon, the tool bars under it and the status bar - follows the mode. The
        // header bar is dark in both modes. The names say "Dark" for the frame colors, whichever the mode.
        // The banner on top is dark in the dark mode and light in the light one
        public static Color Header { get { return IsDark ? Color.FromArgb(33, 30, 28) : Color.FromArgb(245, 245, 246); } }        // #211E1C / #F5F5F6
        public static Color HeaderText { get { return IsDark ? Color.FromArgb(237, 233, 230) : Color.FromArgb(46, 46, 48); } }    // #EDE9E6 / #2E2E30
        public static Color HeaderTextDim { get { return IsDark ? Color.FromArgb(110, 105, 100) : Color.FromArgb(166, 166, 168); } }
        public static Color HeaderHover { get { return IsDark ? Color.FromArgb(64, 59, 55) : Color.FromArgb(228, 230, 232); } }
        public static Color Frame { get { return IsDark ? Color.FromArgb(55, 50, 46) : Color.FromArgb(234, 233, 232); } }        // #37322E / #EAE9E8
        public static Color DarkPanel { get { return IsDark ? Color.FromArgb(46, 42, 39) : Color.FromArgb(246, 247, 249); } }    // #2E2A27 / #F6F7F9
        public static Color DarkBorder { get { return IsDark ? Color.FromArgb(73, 68, 63) : Color.FromArgb(220, 218, 219); } }   // #49443F / #DCDADB
        public static Color DarkDivider { get { return IsDark ? Color.FromArgb(60, 55, 51) : Color.FromArgb(231, 231, 231); } }  // #3C3733 / #E7E7E7
        public static Color DarkHover { get { return IsDark ? Color.FromArgb(64, 59, 55) : Color.FromArgb(232, 237, 239); } }    // #403B37 / #E8EDEF
        public static Color DarkPressed { get { return IsDark ? Color.FromArgb(78, 72, 67) : Color.FromArgb(214, 225, 229); } }  // #4E4843 / #D6E1E5
        public static Color DarkText { get { return IsDark ? Color.FromArgb(228, 225, 223) : Color.FromArgb(60, 60, 62); } }     // #E4E1DF / #3C3C3E
        public static Color DarkTextBright { get { return HeaderText; } }
        public static Color DarkTextDim { get { return IsDark ? Color.FromArgb(159, 154, 149) : Color.FromArgb(142, 142, 144); } } // #9F9A95 / #8E8E90
        public static Color DarkTextDisabled { get { return IsDark ? Color.FromArgb(110, 105, 100) : Color.FromArgb(166, 166, 168); } }
        public static Color DocumentTab { get { return IsDark ? Color.FromArgb(45, 62, 66) : Color.White; } }                    // #2D3E42 / #FFFFFF
        public static Color StatusBack { get { return IsDark ? Color.FromArgb(33, 30, 28) : Color.FromArgb(246, 247, 249); } }
        public static Color FieldBack { get { return IsDark ? Color.FromArgb(38, 35, 32) : Color.White; } }
        // Accent
        public static Color Accent { get { return IsDark ? Color.FromArgb(7, 154, 176) : Color.FromArgb(44, 143, 152); } }       // #079AB0 / #2C8F98
        public static Color AccentDark { get { return IsDark ? Color.FromArgb(1, 79, 91) : Color.FromArgb(205, 234, 240); } }    // selected tab, checked: #014F5B / #CDEAF0
        public static Color AccentText { get { return IsDark ? Color.FromArgb(232, 246, 248) : Color.FromArgb(31, 94, 104); } }  // text on it: #E8F6F8 / #1F5E68
        public static readonly Color AccentLight = Color.FromArgb(214, 238, 242);     // #D6EEF2 hover on light strips
        public static readonly Color AccentPressed = Color.FromArgb(169, 220, 229);   // #A9DCE5 pressed on light strips
        // Light surfaces (dialogs and panels)
        public static readonly Color SteelLight = Color.FromArgb(238, 241, 244);      // #EEF1F4 tool bar top
        public static readonly Color Steel = Color.FromArgb(220, 226, 232);           // #DCE2E8 tool bar bottom
        public static readonly Color SteelBorder = Color.FromArgb(183, 193, 203);     // #B7C1CB
        public static readonly Color Panel = Color.FromArgb(244, 246, 248);           // #F4F6F8 drop downs and panels
        public static readonly Color Splitter = Color.FromArgb(200, 208, 216);        // #C8D0D8
        public static readonly Color Text = Color.FromArgb(28, 34, 41);               // #1C2229
        // The 3D view: a cool steel gradient
        public static readonly Color ViewportTop = Color.FromArgb(196, 207, 218);     // #C4CFDA
        public static readonly Color ViewportBottom = Color.FromArgb(243, 245, 247);  // #F3F5F7
        public static readonly Color ViewportSolid = Color.FromArgb(236, 239, 242);   // #ECEFF2
        //
        private static GearheadDarkRenderer _darkRenderer;
        private static ThemeMode _mode = ThemeMode.Light;
        private static readonly System.Collections.Generic.List<WeakReference<ToolStrip>> _frameStrips =
            new System.Collections.Generic.List<WeakReference<ToolStrip>>();
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ToolStripItem, Image> _originalImages =
            new System.Runtime.CompilerServices.ConditionalWeakTable<ToolStripItem, Image>();
        // Raised on the user interface thread after the mode changed
        public static event EventHandler ModeChanged;


        // Properties
        public static ThemeMode Mode
        {
            get { return _mode; }
            set
            {
                if (value == _mode) return;
                _mode = value;
                ThemeImages.ClearCache();
                RefreshFrameStrips();
                ModeChanged?.Invoke(null, EventArgs.Empty);
            }
        }
        public static bool IsDark { get { return _mode == ThemeMode.Dark; } }
        public static ToolStripRenderer DarkRenderer
        {
            get
            {
                if (_darkRenderer == null) _darkRenderer = new GearheadDarkRenderer();
                return _darkRenderer;
            }
        }


        // Methods
        // Sets the renderer of the strips created on this thread; ToolStripManager keeps one renderer per thread
        public static void Install()
        {
            ToolStripManager.VisualStylesEnabled = true;
            ToolStripManager.Renderer = new GearheadToolStripRenderer();
        }
        // Colors the strips and the splitters of a form and of all its child controls
        public static void Apply(Control root)
        {
            if (root == null) return;
            try
            {
                ApplyToControl(root);
            }
            catch (Exception)
            {
                // A theme must never stop the application
            }
        }
        private static void ApplyToControl(Control control)
        {
            if (control is StatusStrip statusStrip)
            {
                ApplyDark(statusStrip);
            }
            else if (control is MenuStrip menuStrip)
            {
                menuStrip.BackColor = Header;
                menuStrip.ForeColor = DarkText;
            }
            else if (control is ToolStrip toolStrip)
            {
                toolStrip.BackColor = SteelLight;
            }
            else if (control is ToolStripPanel toolStripPanel)
            {
                toolStripPanel.BackColor = Steel;
            }
            else if (control is SplitContainer splitContainer)
            {
                // The splitter is the back color of the container, which the two panels cover. The panels take the
                // back color of the container unless they have their own, so they are given the panel color first
                if (splitContainer.Panel1.BackColor == SystemColors.Control) splitContainer.Panel1.BackColor = Panel;
                if (splitContainer.Panel2.BackColor == SystemColors.Control) splitContainer.Panel2.BackColor = Panel;
                splitContainer.BackColor = Splitter;
            }
            //
            foreach (Control child in control.Controls) ApplyToControl(child);
        }
        // Paints a strip of the dark frame: its background, its text and its hosted combo and text boxes, and lightens
        // the dark glyphs of its images so that they stay visible on the dark background
        public static void ApplyDark(ToolStrip toolStrip)
        {
            if (toolStrip == null) return;
            bool registered = false;
            foreach (WeakReference<ToolStrip> reference in _frameStrips)
            {
                ToolStrip strip;
                if (reference.TryGetTarget(out strip) && strip == toolStrip) registered = true;
            }
            if (!registered) _frameStrips.Add(new WeakReference<ToolStrip>(toolStrip));
            PaintFrameStrip(toolStrip);
        }
        private static void RefreshFrameStrips()
        {
            foreach (WeakReference<ToolStrip> reference in _frameStrips.ToArray())
            {
                ToolStrip strip;
                if (reference.TryGetTarget(out strip) && !strip.IsDisposed) PaintFrameStrip(strip);
                else _frameStrips.Remove(reference);
            }
        }
        private static void PaintFrameStrip(ToolStrip toolStrip)
        {
            try
            {
                // The renderer is set once: it reads the colors of the current mode each time it paints
                if (toolStrip.Renderer != DarkRenderer) toolStrip.Renderer = DarkRenderer;
                toolStrip.BackColor = toolStrip is StatusStrip ? StatusBack : DarkPanel;
                toolStrip.ForeColor = DarkText;
                foreach (ToolStripItem item in toolStrip.Items) ApplyDarkToItem(item);
                toolStrip.Invalidate();
            }
            catch (Exception)
            {
                // A theme must never stop the application
            }
        }
        private static void ApplyDarkToItem(ToolStripItem item)
        {
            if (item.Image != null && !(item is ToolStripControlHost))
            {
                // The image the item came with is kept, so that a change of mode starts from it
                Image original;
                if (!_originalImages.TryGetValue(item, out original))
                {
                    original = item.Image;
                    _originalImages.Add(item, original);
                }
                else if (item.Image != original && item.Image != ThemeImages.ForDark(original))
                {
                    // The application replaced the image meanwhile: that one is the original now
                    original = item.Image;
                    _originalImages.AddOrUpdate(item, original);
                }
                item.Image = ThemeImages.ForTheme(original);
            }
            //
            if (item is ToolStripComboBox comboBox)
            {
                comboBox.FlatStyle = FlatStyle.Flat;
                comboBox.ComboBox.BackColor = FieldBack;
                comboBox.ComboBox.ForeColor = DarkText;
            }
            else if (item is ToolStripTextBox textBox)
            {
                textBox.BorderStyle = BorderStyle.FixedSingle;
                textBox.TextBox.BackColor = FieldBack;
                textBox.TextBox.ForeColor = DarkText;
            }
            //
            if (item is ToolStripDropDownItem dropDownItem && dropDownItem.HasDropDownItems)
            {
                foreach (ToolStripItem child in dropDownItem.DropDownItems) ApplyDarkToItem(child);
            }
        }
        // Rounded rectangles of the ribbon
        public static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public enum ThemeMode
    {
        Light,
        Dark
    }

    // The colors of the light strips: steel with a teal accent
    public class GearheadColorTable : ProfessionalColorTable
    {
        public GearheadColorTable()
        {
            UseSystemColors = false;
        }
        // Buttons and items on a light strip
        public override Color ButtonSelectedHighlight { get { return GearheadTheme.AccentLight; } }
        public override Color ButtonSelectedHighlightBorder { get { return GearheadTheme.Accent; } }
        public override Color ButtonPressedHighlight { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonPressedHighlightBorder { get { return GearheadTheme.Accent; } }
        public override Color ButtonCheckedHighlight { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonCheckedHighlightBorder { get { return GearheadTheme.Accent; } }
        public override Color ButtonSelectedBorder { get { return GearheadTheme.Accent; } }
        public override Color ButtonSelectedGradientBegin { get { return GearheadTheme.AccentLight; } }
        public override Color ButtonSelectedGradientMiddle { get { return GearheadTheme.AccentLight; } }
        public override Color ButtonSelectedGradientEnd { get { return GearheadTheme.AccentLight; } }
        public override Color ButtonPressedBorder { get { return GearheadTheme.Accent; } }
        public override Color ButtonPressedGradientBegin { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonPressedGradientMiddle { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonPressedGradientEnd { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonCheckedGradientBegin { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonCheckedGradientMiddle { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonCheckedGradientEnd { get { return GearheadTheme.AccentPressed; } }
        public override Color CheckBackground { get { return GearheadTheme.AccentPressed; } }
        public override Color CheckSelectedBackground { get { return GearheadTheme.AccentLight; } }
        public override Color CheckPressedBackground { get { return GearheadTheme.AccentPressed; } }
        // Tool bars
        public override Color ToolStripBorder { get { return GearheadTheme.SteelBorder; } }
        public override Color ToolStripGradientBegin { get { return GearheadTheme.SteelLight; } }
        public override Color ToolStripGradientMiddle { get { return GearheadTheme.SteelLight; } }
        public override Color ToolStripGradientEnd { get { return GearheadTheme.Steel; } }
        public override Color ToolStripContentPanelGradientBegin { get { return GearheadTheme.Steel; } }
        public override Color ToolStripContentPanelGradientEnd { get { return GearheadTheme.Steel; } }
        public override Color ToolStripPanelGradientBegin { get { return GearheadTheme.Steel; } }
        public override Color ToolStripPanelGradientEnd { get { return GearheadTheme.Steel; } }
        public override Color GripDark { get { return GearheadTheme.SteelBorder; } }
        public override Color GripLight { get { return Color.White; } }
        public override Color SeparatorDark { get { return GearheadTheme.SteelBorder; } }
        public override Color SeparatorLight { get { return Color.White; } }
        public override Color OverflowButtonGradientBegin { get { return GearheadTheme.Steel; } }
        public override Color OverflowButtonGradientMiddle { get { return GearheadTheme.Steel; } }
        public override Color OverflowButtonGradientEnd { get { return GearheadTheme.SteelBorder; } }
        // A menu bar
        public override Color MenuStripGradientBegin { get { return GearheadTheme.Header; } }
        public override Color MenuStripGradientEnd { get { return GearheadTheme.Header; } }
        public override Color MenuItemSelected { get { return GearheadTheme.AccentLight; } }
        public override Color MenuItemBorder { get { return GearheadTheme.Accent; } }
        public override Color MenuItemSelectedGradientBegin { get { return GearheadTheme.DarkHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return GearheadTheme.DarkHover; } }
        public override Color MenuItemPressedGradientBegin { get { return GearheadTheme.Panel; } }
        public override Color MenuItemPressedGradientMiddle { get { return GearheadTheme.Panel; } }
        public override Color MenuItemPressedGradientEnd { get { return GearheadTheme.Panel; } }
        // Drop downs and context menus
        public override Color MenuBorder { get { return GearheadTheme.SteelBorder; } }
        public override Color ToolStripDropDownBackground { get { return GearheadTheme.Panel; } }
        public override Color ImageMarginGradientBegin { get { return GearheadTheme.SteelLight; } }
        public override Color ImageMarginGradientMiddle { get { return GearheadTheme.SteelLight; } }
        public override Color ImageMarginGradientEnd { get { return GearheadTheme.Steel; } }
        public override Color ImageMarginRevealedGradientBegin { get { return GearheadTheme.SteelLight; } }
        public override Color ImageMarginRevealedGradientMiddle { get { return GearheadTheme.SteelLight; } }
        public override Color ImageMarginRevealedGradientEnd { get { return GearheadTheme.Steel; } }
        // A status bar
        public override Color StatusStripGradientBegin { get { return GearheadTheme.Header; } }
        public override Color StatusStripGradientEnd { get { return GearheadTheme.Header; } }
    }

    // The professional renderer with the light colors; the text of a menu bar or a status bar, which sit on the dark
    // frame, is drawn light
    public class GearheadToolStripRenderer : ToolStripProfessionalRenderer
    {
        public GearheadToolStripRenderer()
            : base(new GearheadColorTable())
        {
            RoundedEdges = false;
        }
        private static bool IsOnDarkFrame(ToolStripItem item)
        {
            if (item == null) return false;
            ToolStrip owner = item.Owner;
            if (owner is StatusStrip) return true;
            if (owner is MenuStrip && !(owner is ToolStripDropDown))
            {
                if (item is ToolStripMenuItem menuItem && menuItem.Pressed) return false;
                return true;
            }
            return false;
        }
        // Only the default text color is replaced; an item colored on purpose, as a warning, keeps its color
        internal static bool HasDefaultForeColor(ToolStripItem item)
        {
            Color color = item.ForeColor;
            return color == SystemColors.ControlText || color == SystemColors.MenuText ||
                   color == Control.DefaultForeColor || color == GearheadTheme.DarkText || color.IsEmpty;
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item != null && e.Item.Enabled && HasDefaultForeColor(e.Item))
                e.TextColor = IsOnDarkFrame(e.Item) ? GearheadTheme.DarkText : GearheadTheme.Text;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            if (e.Item != null && e.Item.Enabled && IsOnDarkFrame(e.Item)) e.ArrowColor = GearheadTheme.DarkText;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            // A menu bar or a status bar of the frame has no border
            if (e.ToolStrip is MenuStrip && !(e.ToolStrip is ToolStripDropDown)) return;
            if (e.ToolStrip is StatusStrip) return;
            base.OnRenderToolStripBorder(e);
        }
    }

    // The colors of the dark strips: charcoal with a teal accent
    public class GearheadDarkColorTable : ProfessionalColorTable
    {
        public GearheadDarkColorTable()
        {
            UseSystemColors = false;
        }
        public override Color ButtonSelectedHighlight { get { return GearheadTheme.DarkHover; } }
        public override Color ButtonSelectedHighlightBorder { get { return GearheadTheme.DarkHover; } }
        public override Color ButtonPressedHighlight { get { return GearheadTheme.DarkPressed; } }
        public override Color ButtonPressedHighlightBorder { get { return GearheadTheme.DarkPressed; } }
        public override Color ButtonCheckedHighlight { get { return GearheadTheme.AccentDark; } }
        public override Color ButtonCheckedHighlightBorder { get { return GearheadTheme.Accent; } }
        public override Color ButtonSelectedBorder { get { return GearheadTheme.DarkHover; } }
        public override Color ButtonSelectedGradientBegin { get { return GearheadTheme.DarkHover; } }
        public override Color ButtonSelectedGradientMiddle { get { return GearheadTheme.DarkHover; } }
        public override Color ButtonSelectedGradientEnd { get { return GearheadTheme.DarkHover; } }
        public override Color ButtonPressedBorder { get { return GearheadTheme.DarkPressed; } }
        public override Color ButtonPressedGradientBegin { get { return GearheadTheme.DarkPressed; } }
        public override Color ButtonPressedGradientMiddle { get { return GearheadTheme.DarkPressed; } }
        public override Color ButtonPressedGradientEnd { get { return GearheadTheme.DarkPressed; } }
        public override Color ButtonCheckedGradientBegin { get { return GearheadTheme.AccentDark; } }
        public override Color ButtonCheckedGradientMiddle { get { return GearheadTheme.AccentDark; } }
        public override Color ButtonCheckedGradientEnd { get { return GearheadTheme.AccentDark; } }
        public override Color CheckBackground { get { return GearheadTheme.AccentDark; } }
        public override Color CheckSelectedBackground { get { return GearheadTheme.AccentDark; } }
        public override Color CheckPressedBackground { get { return GearheadTheme.AccentDark; } }
        public override Color ToolStripBorder { get { return GearheadTheme.DarkBorder; } }
        public override Color ToolStripGradientBegin { get { return GearheadTheme.DarkPanel; } }
        public override Color ToolStripGradientMiddle { get { return GearheadTheme.DarkPanel; } }
        public override Color ToolStripGradientEnd { get { return GearheadTheme.DarkPanel; } }
        public override Color ToolStripContentPanelGradientBegin { get { return GearheadTheme.Frame; } }
        public override Color ToolStripContentPanelGradientEnd { get { return GearheadTheme.Frame; } }
        public override Color ToolStripPanelGradientBegin { get { return GearheadTheme.Frame; } }
        public override Color ToolStripPanelGradientEnd { get { return GearheadTheme.Frame; } }
        public override Color GripDark { get { return GearheadTheme.DarkBorder; } }
        public override Color GripLight { get { return GearheadTheme.DarkPanel; } }
        public override Color SeparatorDark { get { return GearheadTheme.DarkBorder; } }
        public override Color SeparatorLight { get { return GearheadTheme.DarkPanel; } }
        public override Color OverflowButtonGradientBegin { get { return GearheadTheme.DarkPanel; } }
        public override Color OverflowButtonGradientMiddle { get { return GearheadTheme.DarkPanel; } }
        public override Color OverflowButtonGradientEnd { get { return GearheadTheme.DarkBorder; } }
        public override Color MenuStripGradientBegin { get { return GearheadTheme.Header; } }
        public override Color MenuStripGradientEnd { get { return GearheadTheme.Header; } }
        public override Color MenuItemSelected { get { return GearheadTheme.AccentDark; } }
        public override Color MenuItemBorder { get { return GearheadTheme.AccentDark; } }
        public override Color MenuItemSelectedGradientBegin { get { return GearheadTheme.DarkHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return GearheadTheme.DarkHover; } }
        public override Color MenuItemPressedGradientBegin { get { return GearheadTheme.DarkPanel; } }
        public override Color MenuItemPressedGradientMiddle { get { return GearheadTheme.DarkPanel; } }
        public override Color MenuItemPressedGradientEnd { get { return GearheadTheme.DarkPanel; } }
        public override Color MenuBorder { get { return GearheadTheme.DarkBorder; } }
        public override Color ToolStripDropDownBackground { get { return GearheadTheme.DarkPanel; } }
        public override Color ImageMarginGradientBegin { get { return GearheadTheme.DarkPanel; } }
        public override Color ImageMarginGradientMiddle { get { return GearheadTheme.DarkPanel; } }
        public override Color ImageMarginGradientEnd { get { return GearheadTheme.DarkPanel; } }
        public override Color ImageMarginRevealedGradientBegin { get { return GearheadTheme.DarkPanel; } }
        public override Color ImageMarginRevealedGradientMiddle { get { return GearheadTheme.DarkPanel; } }
        public override Color ImageMarginRevealedGradientEnd { get { return GearheadTheme.DarkPanel; } }
        public override Color StatusStripGradientBegin { get { return GearheadTheme.StatusBack; } }
        public override Color StatusStripGradientEnd { get { return GearheadTheme.StatusBack; } }
    }

    // The renderer of the dark frame: the ribbon's drop downs, the tool bars under the ribbon and the status bar
    public class GearheadDarkRenderer : ToolStripProfessionalRenderer
    {
        public GearheadDarkRenderer()
            : base(new GearheadDarkColorTable())
        {
            RoundedEdges = false;
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item != null && GearheadToolStripRenderer.HasDefaultForeColor(e.Item))
                e.TextColor = e.Item.Enabled ? GearheadTheme.DarkText : GearheadTheme.DarkTextDisabled;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item != null && !e.Item.Enabled ? GearheadTheme.DarkTextDisabled : GearheadTheme.DarkText;
            base.OnRenderArrow(e);
        }
        // A hovered menu item is a teal band
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Owner is ToolStripDropDown && e.Item.Selected && e.Item.Enabled)
            {
                Rectangle bounds = new Rectangle(2, 0, e.Item.Width - 3, e.Item.Height);
                using (SolidBrush brush = new SolidBrush(GearheadTheme.AccentDark)) e.Graphics.FillRectangle(brush, bounds);
                return;
            }
            base.OnRenderMenuItemBackground(e);
        }
        // A light check mark on the teal box
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle box = e.ImageRectangle;
            box.Inflate(1, 1);
            using (SolidBrush brush = new SolidBrush(GearheadTheme.AccentDark)) e.Graphics.FillRectangle(brush, box);
            using (Pen pen = new Pen(GearheadTheme.Accent)) e.Graphics.DrawRectangle(pen, box.X, box.Y, box.Width - 1, box.Height - 1);
            if (e.Image != null && e.Item is ToolStripMenuItem menuItem && menuItem.Image != null)
            {
                e.Graphics.DrawImage(e.Image, e.ImageRectangle);
                return;
            }
            SmoothingMode mode = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float x = box.X + box.Width * 0.22f, y = box.Y + box.Height * 0.52f;
            using (Pen pen = new Pen(GearheadTheme.AccentText, 1.8f))
            {
                e.Graphics.DrawLines(pen, new PointF[] { new PointF(x, y),
                                                         new PointF(box.X + box.Width * 0.42f, box.Y + box.Height * 0.72f),
                                                         new PointF(box.X + box.Width * 0.78f, box.Y + box.Height * 0.28f) });
            }
            e.Graphics.SmoothingMode = mode;
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (Pen pen = new Pen(GearheadTheme.DarkBorder))
            {
                // A strip with the flow layout calls its separators vertical, also the wide ones between its rows
                if (e.Vertical && e.Item.Height >= e.Item.Width)
                {
                    int x = e.Item.Width / 2;
                    e.Graphics.DrawLine(pen, x, 4, x, e.Item.Height - 4);
                }
                else
                {
                    // The line of a drop down starts after its image margin
                    int left = e.ToolStrip is ToolStripDropDown ? 28 : 4;
                    int y = e.Item.Height / 2;
                    e.Graphics.DrawLine(pen, left, y, e.Item.Width - 4, y);
                }
            }
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown)
            {
                using (Pen pen = new Pen(GearheadTheme.DarkBorder))
                {
                    Rectangle r = e.ToolStrip.ClientRectangle;
                    e.Graphics.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
                }
                return;
            }
            if (e.ToolStrip is StatusStrip)
            {
                using (Pen pen = new Pen(GearheadTheme.DarkBorder))
                {
                    e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
                }
                return;
            }
            // Tool bars sit in a dark panel and need no frame of their own
        }
    }
}
