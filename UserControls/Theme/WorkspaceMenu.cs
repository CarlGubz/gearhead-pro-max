// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace UserControls
{
    // The drop down of the workspace box: a card with a row for each workspace - an accent bar, an icon tile, the name
    // with a "Current" badge, a description and the ribbon tabs it uses - and a note under them.
    // Mouse: a click picks a workspace. Keys: Up and Down move, Enter picks, Esc closes.
    internal sealed class WorkspaceMenuPanel : Control
    {
        // Variables
        private readonly List<RibbonWorkspace> _workspaces;
        private readonly int _current;
        private readonly Func<float, int> S;
        private readonly List<Rectangle> _rows = new List<Rectangle>();
        private int _hot = -1;
        private int _keyboard = -1;
        private Rectangle _noteBounds;
        private readonly Font _fontHeader;
        private readonly Font _fontTitle;
        private readonly Font _fontBadge;
        private readonly Font _fontText;
        private readonly Font _fontNote;
        private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        private const string NoteText = "Every workspace works on the same model, history and selection; only the view " +
                                        "and the ribbon tab change. The switcher is locked while a command is running.";

        public event Action<int> WorkspacePicked;


        // Constructors
        public WorkspaceMenuPanel(List<RibbonWorkspace> workspaces, int current, Func<float, int> scale)
        {
            _workspaces = workspaces;
            _current = current;
            S = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            _fontHeader = new Font("Segoe UI Semibold", 8f);
            _fontTitle = new Font("Segoe UI Semibold", 10.5f);
            _fontBadge = new Font("Segoe UI Semibold", 7.5f);
            _fontText = new Font("Segoe UI", 9f);
            _fontNote = new Font("Segoe UI", 8.25f);
            BackColor = Surface;
            BuildLayout();
        }


        // Colors - light or dark with the frame
        private static Color Surface { get { return GearheadTheme.IsDark ? GearheadTheme.DarkPanel : Color.White; } }
        private static Color Border { get { return GearheadTheme.DarkBorder; } }
        private static Color TextColor { get { return GearheadTheme.DarkTextBright; } }
        private static Color TextDim { get { return GearheadTheme.DarkTextDim; } }
        private static Color Selected { get { return GearheadTheme.IsDark ? GearheadTheme.AccentDark : Color.FromArgb(222, 240, 243); } }
        private static Color Hover { get { return GearheadTheme.IsDark ? GearheadTheme.DarkHover : Color.FromArgb(243, 246, 248); } }
        private static Color AccentOf(RibbonWorkspace workspace)
        {
            return workspace.AccentColor.IsEmpty ? GearheadTheme.Accent : workspace.AccentColor;
        }
        private static Color Tint(Color color, int alpha, Color over)
        {
            // The color laid over the surface at the given strength, as an opaque color
            float a = alpha / 255f;
            return Color.FromArgb((int)(color.R * a + over.R * (1 - a)), (int)(color.G * a + over.G * (1 - a)),
                                  (int)(color.B * a + over.B * (1 - a)));
        }


        // Layout
        private void BuildLayout()
        {
            int width = S(560);
            int pad = S(10);
            int y = S(34);   // under the header
            _rows.Clear();
            {
                foreach (RibbonWorkspace workspace in _workspaces)
                {
                    int height = S(16) + _fontTitle.Height + S(4);
                    if (!string.IsNullOrEmpty(workspace.Description)) height += _fontText.Height + S(2);
                    if (!string.IsNullOrEmpty(workspace.Tabs)) height += _fontText.Height + S(2);
                    height = Math.Max(height + S(10), S(72));
                    _rows.Add(new Rectangle(pad, y, width - 2 * pad, height));
                    y += height + S(6);
                }
                y += S(4);
                Size note = TextRenderer.MeasureText(NoteText, _fontNote, new Size(width - 2 * S(18), 0),
                                                     Flags | TextFormatFlags.WordBreak);
                _noteBounds = new Rectangle(S(18), y + S(10), width - 2 * S(18), note.Height);
                Size = new Size(width, _noteBounds.Bottom + S(14));
            }
        }


        // Input
        private int RowAt(Point point)
        {
            for (int i = 0; i < _rows.Count; i++) if (_rows[i].Contains(point)) return i;
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hot = RowAt(e.Location);
            Cursor = hot >= 0 ? Cursors.Hand : Cursors.Default;
            if (hot != _hot) { _hot = hot; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hot = -1;
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int row = RowAt(e.Location);
            if (e.Button == MouseButtons.Left && row >= 0) WorkspacePicked?.Invoke(row);
        }
        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Enter || base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int start = _keyboard >= 0 ? _keyboard : _current;
            if (e.KeyCode == Keys.Down) _keyboard = Math.Min(_rows.Count - 1, start + 1);
            else if (e.KeyCode == Keys.Up) _keyboard = Math.Max(0, start - 1);
            else if (e.KeyCode == Keys.Enter && start >= 0) { WorkspacePicked?.Invoke(start); return; }
            else return;
            e.Handled = true;
            Invalidate();
        }


        // Painting
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush brush = new SolidBrush(Surface)) g.FillRectangle(brush, ClientRectangle);
            // Header
            TextRenderer.DrawText(g, "WORKSPACE", _fontHeader, new Point(S(18), S(14)), TextDim, Flags);
            // Rows
            for (int i = 0; i < _rows.Count; i++) PaintRow(g, i);
            // Note under a divider
            using (Pen pen = new Pen(GearheadTheme.DarkDivider))
                g.DrawLine(pen, S(14), _noteBounds.Y - S(10), Width - S(14), _noteBounds.Y - S(10));
            TextRenderer.DrawText(g, NoteText, _fontNote, _noteBounds, TextDim, Flags | TextFormatFlags.WordBreak);
            // Outline
            using (Pen pen = new Pen(Border)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
        private void PaintRow(Graphics g, int index)
        {
            RibbonWorkspace workspace = _workspaces[index];
            Rectangle row = _rows[index];
            Color accent = AccentOf(workspace);
            bool current = index == _current;
            bool hot = index == _hot || index == _keyboard;
            // Background
            if (current || hot)
            {
                using (GraphicsPath path = GearheadTheme.RoundedRectangle(row, S(4)))
                using (SolidBrush brush = new SolidBrush(current ? Selected : Hover))
                    g.FillPath(brush, path);
            }
            if (index == _keyboard)
                using (GraphicsPath path = GearheadTheme.RoundedRectangle(new RectangleF(row.X + 0.5f, row.Y + 0.5f, row.Width - 1, row.Height - 1), S(4)))
                using (Pen pen = new Pen(accent))
                    g.DrawPath(pen, path);
            // Accent bar
            using (SolidBrush brush = new SolidBrush(accent))
                g.FillRectangle(brush, row.X, row.Y + S(2), S(3), row.Height - S(4));
            // Icon tile
            int tileSize = S(44);
            Rectangle tile = new Rectangle(row.X + S(18), row.Y + (row.Height - tileSize) / 2, tileSize, tileSize);
            using (GraphicsPath path = GearheadTheme.RoundedRectangle(tile, S(8)))
            using (SolidBrush brush = new SolidBrush(Tint(accent, GearheadTheme.IsDark ? 60 : 34, Surface)))
                g.FillPath(brush, path);
            int iconSize = S(26);
            g.DrawImage(ThemeImages.Glyph(workspace.Glyph, iconSize),
                        new Rectangle(tile.X + (tileSize - iconSize) / 2, tile.Y + (tileSize - iconSize) / 2, iconSize, iconSize));
            // Texts
            int x = tile.Right + S(16);
            int y = row.Y + S(12);
            string title = workspace.Text ?? "";
            Size titleSize = TextRenderer.MeasureText(g, title, _fontTitle, Size.Empty, Flags);
            TextRenderer.DrawText(g, title, _fontTitle, new Point(x, y), TextColor, Flags);
            if (current)
            {
                Size badgeText = TextRenderer.MeasureText(g, "Current", _fontBadge, Size.Empty, Flags);
                Rectangle badge = new Rectangle(x + titleSize.Width + S(8), y + (titleSize.Height - badgeText.Height - S(4)) / 2,
                                                badgeText.Width + S(12), badgeText.Height + S(4));
                using (GraphicsPath path = GearheadTheme.RoundedRectangle(badge, badge.Height / 2f))
                using (SolidBrush brush = new SolidBrush(accent))
                    g.FillPath(brush, path);
                TextRenderer.DrawText(g, "Current", _fontBadge, new Point(badge.X + S(6), badge.Y + S(2)), Color.White, Flags);
            }
            y += titleSize.Height + S(4);
            int textWidth = row.Right - x - S(10);
            if (!string.IsNullOrEmpty(workspace.Description))
            {
                TextRenderer.DrawText(g, workspace.Description, _fontText, new Rectangle(x, y, textWidth, _fontText.Height + S(2)),
                                      TextColor, Flags | TextFormatFlags.EndEllipsis);
                y += _fontText.Height + S(2);
            }
            if (!string.IsNullOrEmpty(workspace.Tabs))
                TextRenderer.DrawText(g, workspace.Tabs, _fontText, new Rectangle(x, y, textWidth, _fontText.Height + S(2)),
                                      TextDim, Flags | TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fontHeader.Dispose();
                _fontTitle.Dispose();
                _fontBadge.Dispose();
                _fontText.Dispose();
                _fontNote.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
