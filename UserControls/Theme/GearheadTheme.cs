// Gearhead Pro Max - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Contributors: Gearhead Pro Max fork

using System;
using System.Drawing;
using System.Windows.Forms;

namespace UserControls
{
    // The colors of the Gearhead Pro Max user interface: a dark gunmetal frame (menu bar, status bar) around light steel
    // tool bars and panels, with a signal orange accent for hover, selection and the active state.
    //
    // Install() makes the Gearhead renderer the renderer of every menu, tool bar, status bar and context menu on the
    // calling thread that keeps the default RenderMode (ManagerRenderMode). Apply(form) colors the strips and the
    // splitters of one form. Nothing here changes what a control does - only how it is painted.
    public static class GearheadTheme
    {
        // Palette
        // Frame
        public static readonly Color Gunmetal = Color.FromArgb(30, 40, 51);           // #1E2833 menu and status bar
        public static readonly Color GunmetalLight = Color.FromArgb(48, 62, 77);      // #303E4D hover on the frame
        public static readonly Color GunmetalBorder = Color.FromArgb(18, 24, 31);     // #12181F
        public static readonly Color FrameText = Color.FromArgb(240, 243, 246);       // #F0F3F6 text on the frame
        // Accent
        public static readonly Color Accent = Color.FromArgb(242, 140, 40);           // #F28C28 signal orange
        public static readonly Color AccentDark = Color.FromArgb(209, 109, 18);       // #D16D12 borders of the accent
        public static readonly Color AccentLight = Color.FromArgb(253, 231, 207);     // #FDE7CF hover
        public static readonly Color AccentPressed = Color.FromArgb(249, 196, 140);   // #F9C48C pressed and checked
        // Surfaces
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
                statusStrip.BackColor = Gunmetal;
                statusStrip.ForeColor = FrameText;
            }
            else if (control is MenuStrip menuStrip)
            {
                menuStrip.BackColor = Gunmetal;
                menuStrip.ForeColor = FrameText;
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
    }

    // The colors of the professional renderer
    public class GearheadColorTable : ProfessionalColorTable
    {
        public GearheadColorTable()
        {
            UseSystemColors = false;
        }
        // Buttons and items on a light strip
        public override Color ButtonSelectedHighlight { get { return GearheadTheme.AccentLight; } }
        public override Color ButtonSelectedHighlightBorder { get { return GearheadTheme.AccentDark; } }
        public override Color ButtonPressedHighlight { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonPressedHighlightBorder { get { return GearheadTheme.AccentDark; } }
        public override Color ButtonCheckedHighlight { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonCheckedHighlightBorder { get { return GearheadTheme.AccentDark; } }
        public override Color ButtonSelectedBorder { get { return GearheadTheme.AccentDark; } }
        public override Color ButtonSelectedGradientBegin { get { return GearheadTheme.AccentLight; } }
        public override Color ButtonSelectedGradientMiddle { get { return GearheadTheme.AccentLight; } }
        public override Color ButtonSelectedGradientEnd { get { return GearheadTheme.AccentLight; } }
        public override Color ButtonPressedBorder { get { return GearheadTheme.AccentDark; } }
        public override Color ButtonPressedGradientBegin { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonPressedGradientMiddle { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonPressedGradientEnd { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonCheckedGradientBegin { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonCheckedGradientMiddle { get { return GearheadTheme.AccentPressed; } }
        public override Color ButtonCheckedGradientEnd { get { return GearheadTheme.AccentPressed; } }
        public override Color CheckBackground { get { return GearheadTheme.AccentPressed; } }
        public override Color CheckSelectedBackground { get { return GearheadTheme.Accent; } }
        public override Color CheckPressedBackground { get { return GearheadTheme.Accent; } }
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
        // The menu bar
        public override Color MenuStripGradientBegin { get { return GearheadTheme.Gunmetal; } }
        public override Color MenuStripGradientEnd { get { return GearheadTheme.Gunmetal; } }
        public override Color MenuItemSelected { get { return GearheadTheme.AccentLight; } }
        public override Color MenuItemBorder { get { return GearheadTheme.AccentDark; } }
        public override Color MenuItemSelectedGradientBegin { get { return GearheadTheme.GunmetalLight; } }
        public override Color MenuItemSelectedGradientEnd { get { return GearheadTheme.GunmetalLight; } }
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
        // The status bar
        public override Color StatusStripGradientBegin { get { return GearheadTheme.Gunmetal; } }
        public override Color StatusStripGradientEnd { get { return GearheadTheme.Gunmetal; } }
    }

    // The professional renderer with the Gearhead colors and the text of the dark frame drawn light
    public class GearheadToolStripRenderer : ToolStripProfessionalRenderer
    {
        public GearheadToolStripRenderer()
            : base(new GearheadColorTable())
        {
            RoundedEdges = false;
        }
        // An item on the menu bar or the status bar sits on the dark frame unless it is opened or hovered on the menu
        // bar, where the light drop down color is painted behind it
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
        private static bool HasDefaultForeColor(ToolStripItem item)
        {
            Color color = item.ForeColor;
            return color == SystemColors.ControlText || color == SystemColors.MenuText ||
                   color == Control.DefaultForeColor || color == GearheadTheme.FrameText || color.IsEmpty;
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item != null && e.Item.Enabled && HasDefaultForeColor(e.Item))
                e.TextColor = IsOnDarkFrame(e.Item) ? GearheadTheme.FrameText : GearheadTheme.Text;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            if (e.Item != null && e.Item.Enabled && IsOnDarkFrame(e.Item)) e.ArrowColor = GearheadTheme.FrameText;
            base.OnRenderArrow(e);
        }
        // A thin orange line under the menu bar separates the frame from the tool bars
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is MenuStrip && !(e.ToolStrip is ToolStripDropDown))
            {
                Rectangle bounds = e.ToolStrip.ClientRectangle;
                using (Pen pen = new Pen(GearheadTheme.Accent, 2))
                {
                    e.Graphics.DrawLine(pen, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
                }
                return;
            }
            if (e.ToolStrip is StatusStrip)
            {
                Rectangle bounds = e.ToolStrip.ClientRectangle;
                using (Pen pen = new Pen(GearheadTheme.Accent, 1))
                {
                    e.Graphics.DrawLine(pen, bounds.Left, bounds.Top, bounds.Right, bounds.Top);
                }
                return;
            }
            base.OnRenderToolStripBorder(e);
        }
    }
}
