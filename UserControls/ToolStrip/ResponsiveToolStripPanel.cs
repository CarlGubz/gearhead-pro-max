// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace UserControls
{
    // A row of tool strips that follows the width of the window. At a display scaling of 125 % or more the window has
    // fewer pixels to lay itself out in, and a ToolStripPanel then hides the last buttons of a strip in its overflow.
    //
    // The strips are placed in the order they were added, in as few rows as their smallest widths allow. The room left in
    // a row is given to its flexible combo boxes, up to the width each would like to have, so a long name is shortened
    // before a button is hidden. Only a strip that is wider than the window by itself uses its overflow button.
    public class ResponsiveToolStripPanel : Panel
    {
        // Variables
        private const int StripSpacing = 6;
        private const int RowSpacing = 1;
        private readonly List<ToolStrip> _strips = new List<ToolStrip>();
        private readonly Dictionary<ToolStripComboBox, FlexibleWidth> _flexibleWidths =
            new Dictionary<ToolStripComboBox, FlexibleWidth>();
        private bool _layingOut;
        //
        private sealed class FlexibleWidth
        {
            public int Minimum;
            public int Preferred;
        }


        // Constructors
        public ResponsiveToolStripPanel()
        {
            DoubleBuffered = true;
            Dock = DockStyle.Top;
            Padding = new Padding(3, 1, 3, 1);
        }


        // Methods
        public void AddStrip(ToolStrip toolStrip)
        {
            // The panel places the strips, so they have no grip to be dragged by
            toolStrip.GripStyle = ToolStripGripStyle.Hidden;
            toolStrip.Dock = DockStyle.None;
            toolStrip.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            toolStrip.AutoSize = false;
            toolStrip.CanOverflow = true;
            foreach (ToolStripItem item in toolStrip.Items)
            {
                item.AvailableChanged += StripItem_Changed;
                if (item is ToolStripLabel) item.TextChanged += StripItem_Changed;
            }
            //
            _strips.Add(toolStrip);
            Controls.Add(toolStrip);
        }
        // A combo box that gives up some of its width before the strips take another row
        public void SetFlexibleWidth(ToolStripComboBox comboBox, int minimumWidth)
        {
            _flexibleWidths[comboBox] = new FlexibleWidth
            {
                Minimum = Math.Min(minimumWidth, comboBox.Width),
                Preferred = comboBox.Width
            };
            PerformLayout();
        }
        // The width a flexible combo box has when there is enough room for it
        public void SetPreferredWidth(ToolStripComboBox comboBox, int preferredWidth)
        {
            FlexibleWidth flexibleWidth;
            if (!_flexibleWidths.TryGetValue(comboBox, out flexibleWidth))
            {
                comboBox.Width = preferredWidth;
                PerformLayout();
                return;
            }
            flexibleWidth.Preferred = Math.Max(flexibleWidth.Minimum, preferredWidth);
            PerformLayout();
        }
        private void StripItem_Changed(object sender, EventArgs e)
        {
            PerformLayout();
        }
        protected override void OnLayout(LayoutEventArgs e)
        {
            // A minimized window has no width
            if (_layingOut || ClientSize.Width <= Padding.Horizontal) return;
            //
            _layingOut = true;
            try
            {
                LayoutStrips();
            }
            finally
            {
                _layingOut = false;
            }
        }
        private void LayoutStrips()
        {
            int width = ClientSize.Width - Padding.Horizontal;
            int y = Padding.Top;
            foreach (List<ToolStrip> row in GetRows(width))
            {
                GrowFlexibleItems(row, width);
                //
                int x = Padding.Left;
                int rowHeight = 0;
                foreach (ToolStrip toolStrip in row)
                {
                    Size size = toolStrip.GetPreferredSize(Size.Empty);
                    Rectangle bounds = new Rectangle(x, y, Math.Min(size.Width, width), size.Height);
                    if (toolStrip.Bounds != bounds) toolStrip.Bounds = bounds;
                    x += bounds.Width + StripSpacing;
                    rowHeight = Math.Max(rowHeight, bounds.Height);
                }
                y += rowHeight + RowSpacing;
            }
            int height = y - RowSpacing + Padding.Bottom;
            if (Height != height) Height = height;
        }
        private List<List<ToolStrip>> GetRows(int width)
        {
            List<List<ToolStrip>> rows = new List<List<ToolStrip>>();
            int rowWidth = 0;
            foreach (ToolStrip toolStrip in _strips)
            {
                int minimumWidth = GetMinimumWidth(toolStrip);
                if (rows.Count > 0 && rowWidth + StripSpacing + minimumWidth <= width)
                {
                    rows[rows.Count - 1].Add(toolStrip);
                    rowWidth += StripSpacing + minimumWidth;
                }
                else
                {
                    rows.Add(new List<ToolStrip> { toolStrip });
                    rowWidth = minimumWidth;
                }
            }
            return rows;
        }
        private void GrowFlexibleItems(List<ToolStrip> row, int width)
        {
            int free = width - row.Sum(GetMinimumWidth) - (row.Count - 1) * StripSpacing;
            foreach (ToolStripComboBox comboBox in row.SelectMany(GetFlexibleItems).ToArray())
            {
                FlexibleWidth flexibleWidth = _flexibleWidths[comboBox];
                int growth = Math.Max(0, Math.Min(free, flexibleWidth.Preferred - flexibleWidth.Minimum));
                free -= growth;
                if (comboBox.Width != flexibleWidth.Minimum + growth)
                    comboBox.Size = new Size(flexibleWidth.Minimum + growth, comboBox.Height);
            }
        }
        private int GetMinimumWidth(ToolStrip toolStrip)
        {
            return toolStrip.GetPreferredSize(Size.Empty).Width -
                   GetFlexibleItems(toolStrip).Sum(comboBox => comboBox.Width - _flexibleWidths[comboBox].Minimum);
        }
        private IEnumerable<ToolStripComboBox> GetFlexibleItems(ToolStrip toolStrip)
        {
            return toolStrip.Items.OfType<ToolStripComboBox>()
                            .Where(comboBox => comboBox.Available && _flexibleWidths.ContainsKey(comboBox));
        }
    }
}
