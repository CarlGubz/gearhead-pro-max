// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace UserControls
{
    // A button of the ribbon. It mirrors an item of the main menu: it is enabled, checked and shown as that item is,
    // and a click performs the item's click, so the ribbon adds no command of its own.
    public class RibbonCommand
    {
        public string Text { get; set; }
        // The icon is made for the current mode each time it is asked for; the images are cached by mode
        public Func<Image> IconFactory { get; set; }
        public Image Icon { get { return IconFactory != null ? IconFactory() : null; } }
        public ToolStripMenuItem Source { get; set; }
        // A collapsed group is shown as one button that opens the group
        internal RibbonGroup CollapsedGroup { get; set; }
        internal Rectangle Bounds;
        internal string[] Lines = new string[0];
        internal bool Enabled = true;
        internal bool Checked;
        internal bool Available = true;
        internal string SourceText;
        //
        public bool IsDropDown
        {
            get { return CollapsedGroup != null || (Source != null && Source.HasDropDownItems); }
        }
    }

    // A group of buttons with its caption under them; the caption opens every command of the group
    public class RibbonGroup
    {
        public string Caption { get; set; }
        public List<RibbonCommand> Commands { get; } = new List<RibbonCommand>();
        // The items listed by the caption: the drop down of a sub menu, or a run of items of the menu
        public List<ToolStripItem> MenuItems { get; } = new List<ToolStripItem>();
        internal Rectangle Bounds;
        internal Rectangle CaptionBounds;
        internal bool Collapsed;
        internal RibbonCommand CollapsedCommand;
    }

    // A tab of the ribbon: one menu of the main menu
    public class RibbonTab
    {
        public string Text { get; set; }
        public ToolStripMenuItem Source { get; set; }
        public List<RibbonGroup> Groups { get; } = new List<RibbonGroup>();
        internal Rectangle Bounds;
    }

    // A workspace of the workspace box: one of the views of the application
    public class RibbonWorkspace
    {
        public string Text { get; set; }
        public RibbonGlyph Glyph { get; set; }
        public string TabText { get; set; }   // the tab selected when the workspace is entered
        // Shown in the workspace drop down
        public string Description { get; set; }
        public string Tabs { get; set; }       // the ribbon tabs of the workspace, as "Mesh · Model · Step"
        public Color AccentColor { get; set; } // the bar and tile of its row; the theme accent when empty
    }

    // The ribbon of the main window: a header bar with the product name, the File menu, Save, Undo, Redo and the name
    // of the document; under it the workspace box and the tabs, each with its groups of large buttons.
    public class GearheadRibbon : Control
    {
        // Variables
        private enum HitKind { None, Tab, MoreTabs, Command, Caption, Workspace, File, HeaderCommand, ThemeToggle, Account }
        private sealed class Hit
        {
            public HitKind Kind;
            public object Tag;
            public Rectangle Bounds;
        }
        private readonly List<RibbonTab> _tabs = new List<RibbonTab>();
        private readonly List<RibbonWorkspace> _workspaces = new List<RibbonWorkspace>();
        private readonly HashSet<ToolStripMenuItem> _keepOpen = new HashSet<ToolStripMenuItem>();
        private readonly List<Hit> _hits = new List<Hit>();
        private readonly ToolTip _toolTip = new ToolTip();
        private readonly Timer _timer = new Timer();
        private RibbonTab _selectedTab;
        private Hit _hot;
        private Hit _pressed;
        private readonly List<RibbonTab> _hiddenTabs = new List<RibbonTab>();   // the tabs of a narrow ribbon's More tabs
        private Rectangle _moreTabsBounds;
        private string _tabsState = "";
        private int _lastWorkspace = int.MinValue;
        private bool _layoutValid;
        private ToolStripDropDown _openDropDown;
        private Rectangle _workspaceBounds;
        private Rectangle _panelBounds;
        private Rectangle _fileBounds;
        private Rectangle _documentBounds;
        private Rectangle _themeBounds;
        private Rectangle _accountBounds;
        private bool _accountCompact;
        private string _accountName;
        private string _accountEmail;
        private string _accountInitials;
        private readonly Dictionary<ToolStripMenuItem, Rectangle> _headerBounds = new Dictionary<ToolStripMenuItem, Rectangle>();
        private string _documentName = "Untitled";
        private bool _headerFileEnabled = true;
        private readonly Dictionary<ToolStripMenuItem, bool> _headerEnabled = new Dictionary<ToolStripMenuItem, bool>();
        // Fonts
        private readonly Font _fontTab = new Font("Segoe UI", 9.75f);
        private readonly Font _fontTabSelected = new Font("Segoe UI Semibold", 9.75f);
        private readonly Font _fontLabel = new Font("Segoe UI", 9f);
        private readonly Font _fontCaption = new Font("Segoe UI", 8.25f);
        private readonly Font _fontProduct = new Font("Segoe UI Semibold", 10.5f);
        private readonly Font _fontHeader = new Font("Segoe UI", 9.75f);
        private readonly Font _fontWorkspace = new Font("Segoe UI Semibold", 10f);
        private const TextFormatFlags TextFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                                                  TextFormatFlags.NoPrefix;


        // Properties
        public List<RibbonTab> Tabs { get { return _tabs; } }
        public List<RibbonWorkspace> Workspaces { get { return _workspaces; } }
        // The drop downs that stay open after a click, as their items are switched one after another
        public HashSet<ToolStripMenuItem> KeepOpenDropDowns { get { return _keepOpen; } }
        public string ProductTitle { get; set; } = "Gearhead Mech Pro";
        public Image Logo { get; set; }
        public ToolStripMenuItem FileMenu { get; set; }
        public ToolStripMenuItem[] HeaderCommands { get; set; } = new ToolStripMenuItem[0];
        // True while the application takes no command from its menus
        public Func<bool> IsBlocked { get; set; }
        public Func<int> GetWorkspace { get; set; }
        public Action<int> SetWorkspace { get; set; }
        public Func<string> GetDocumentName { get; set; }
        // The signed in account, shown at the right of the header; nothing is shown while GetAccountName gives null
        public Func<string> GetAccountName { get; set; }
        public Func<string> GetAccountEmail { get; set; }
        public Func<string> GetAccountInitials { get; set; }
        // A line under the email in the drop down, such as "Online account" or "Signed in offline"
        public Func<string> GetAccountStatus { get; set; }
        // Raised by Sign Out in the account drop down
        public event EventHandler SignOutRequested;
        public string SelectedTabText
        {
            get { return _selectedTab == null ? null : _selectedTab.Text; }
            set
            {
                RibbonTab tab = _tabs.FirstOrDefault(t => t.Text == value);
                if (tab != null && tab != _selectedTab)
                {
                    _selectedTab = tab;
                    InvalidateLayout();
                }
            }
        }
        private float Scale1 { get { return DeviceDpi / 96f; } }
        private int S(float value) { return (int)Math.Round(value * Scale1); }
        private int HeaderHeight { get { return S(36); } }
        private int TabRowHeight { get { return S(32); } }
        private int ButtonsHeight { get { return S(64); } }
        private int CaptionHeight { get { return S(20); } }
        private int PanelHeight { get { return TabRowHeight + 1 + ButtonsHeight + CaptionHeight; } }


        // Constructors
        public GearheadRibbon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint | ControlStyles.Selectable, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = GearheadTheme.Frame;
            Dock = DockStyle.Top;
            Height = PreferredRibbonHeight();
            _toolTip.InitialDelay = 600;
            _toolTip.ReshowDelay = 200;
            _timer.Interval = 200;
            _timer.Tick += (s, e) => RefreshState();
            GearheadTheme.ModeChanged += GearheadTheme_ModeChanged;
        }
        private void GearheadTheme_ModeChanged(object sender, EventArgs e)
        {
            BackColor = GearheadTheme.Frame;
            InvalidateLayout();
        }


        // Methods
        public int PreferredRibbonHeight()
        {
            return HeaderHeight + S(4) + PanelHeight + S(4);
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Height = PreferredRibbonHeight();
            _timer.Start();
        }
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            Height = PreferredRibbonHeight();
            InvalidateLayout();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                GearheadTheme.ModeChanged -= GearheadTheme_ModeChanged;
                _timer.Dispose();
                _toolTip.Dispose();
                _fontTab.Dispose(); _fontTabSelected.Dispose(); _fontLabel.Dispose(); _fontCaption.Dispose();
                _fontProduct.Dispose(); _fontHeader.Dispose(); _fontWorkspace.Dispose();
            }
            base.Dispose(disposing);
        }
        public void InvalidateLayout()
        {
            _layoutValid = false;
            Invalidate();
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            InvalidateLayout();
        }

        // State                                                                                                                 
        // Follows the menu: the enabled, checked and shown state of every button, the name of the document and the
        // workspace
        public void RefreshState()
        {
            if (!IsHandleCreated || !Visible) return;
            try
            {
                bool relayout = false;
                bool repaint = false;
                if (_selectedTab == null && _tabs.Count > 0) { _selectedTab = _tabs[0]; relayout = true; }
                // Workspace
                int workspace = SafeGetWorkspace();
                if (workspace != _lastWorkspace)
                {
                    _lastWorkspace = workspace;
                    if (workspace >= 0 && workspace < _workspaces.Count && _workspaces[workspace].TabText != null)
                    {
                        RibbonTab tab = _tabs.FirstOrDefault(t => t.Text == _workspaces[workspace].TabText);
                        if (tab != null && tab != _selectedTab) { _selectedTab = tab; relayout = true; }
                    }
                    repaint = true;
                }
                // Document
                string documentName = GetDocumentName != null ? GetDocumentName() : null;
                if (string.IsNullOrEmpty(documentName)) documentName = "Untitled";
                if (documentName != _documentName) { _documentName = documentName; relayout = true; }
                // Account
                string accountName = GetAccountName != null ? GetAccountName() : null;
                string accountEmail = GetAccountEmail != null ? GetAccountEmail() : null;
                string accountInitials = GetAccountInitials != null ? GetAccountInitials() : null;
                if (accountName != _accountName || accountEmail != _accountEmail || accountInitials != _accountInitials)
                {
                    _accountName = accountName;
                    _accountEmail = accountEmail;
                    _accountInitials = accountInitials;
                    relayout = true;
                }
                // Header
                if (FileMenu != null)
                {
                    bool enabled = FileMenu.Enabled;
                    if (enabled != _headerFileEnabled) { _headerFileEnabled = enabled; repaint = true; }
                }
                foreach (ToolStripMenuItem item in HeaderCommands)
                {
                    bool enabled = IsUsable(item);
                    bool previous;
                    if (!_headerEnabled.TryGetValue(item, out previous) || previous != enabled)
                    {
                        _headerEnabled[item] = enabled;
                        repaint = true;
                    }
                }
                // Tabs: which of them a narrow ribbon hides depends on the enabled ones
                string tabsState = string.Concat(_tabs.Select(t => t.Source == null ? "2" :
                                                                   (!t.Source.Available ? "0" : (t.Source.Enabled ? "2" : "1"))));
                if (tabsState != _tabsState) { _tabsState = tabsState; relayout = true; }
                // Tabs: the commands of the shown tab
                if (_selectedTab != null)
                {
                    foreach (RibbonGroup group in _selectedTab.Groups)
                    {
                        foreach (RibbonCommand command in group.Commands)
                        {
                            if (command.Source == null) continue;
                            bool available = command.Source.Available;
                            bool enabled = IsUsable(command.Source);
                            bool isChecked = command.Source.Checked;
                            string text = command.Source.Text;
                            if (available != command.Available || text != command.SourceText) relayout = true;
                            if (enabled != command.Enabled || isChecked != command.Checked) repaint = true;
                            command.Available = available;
                            command.Enabled = enabled;
                            command.Checked = isChecked;
                            if (text != command.SourceText)
                            {
                                if (command.SourceText != null) command.Text = CleanText(text);
                                command.SourceText = text;
                            }
                        }
                    }
                }
                if (relayout) InvalidateLayout();
                else if (repaint) Invalidate();
            }
            catch (Exception)
            {
                // The ribbon follows the menu; a failure to read it must never stop the application
            }
        }
        private int SafeGetWorkspace()
        {
            try
            {
                return GetWorkspace != null ? GetWorkspace() : -1;
            }
            catch (Exception)
            {
                return -1;
            }
        }
        private bool Blocked()
        {
            try
            {
                return IsBlocked != null && IsBlocked();
            }
            catch (Exception)
            {
                return false;
            }
        }
        // An item is usable when it and all the items it is in are enabled - a disabled drop down disables its items
        public static bool IsUsable(ToolStripItem item)
        {
            while (item != null)
            {
                if (!item.Enabled) return false;
                item = item.OwnerItem;
            }
            return true;
        }
        public static string CleanText(string text)
        {
            if (text == null) return "";
            text = text.Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&");
            if (text.EndsWith("...")) text = text.Substring(0, text.Length - 3);
            return text.Trim();
        }

        // Layout                                                                                                                
        private void EnsureLayout(Graphics g)
        {
            if (_layoutValid) return;
            _layoutValid = true;
            _hits.Clear();
            _headerBounds.Clear();
            int width = ClientSize.Width;
            // Header
            int x = S(10);
            int headerMid = HeaderHeight / 2;
            x += S(22);   // logo
            Size product = TextRenderer.MeasureText(g, ProductTitle, _fontProduct, Size.Empty, TextFlags);
            x += S(6) + product.Width + S(16);
            if (FileMenu != null)
            {
                Size file = TextRenderer.MeasureText(g, CleanText(FileMenu.Text), _fontHeader, Size.Empty, TextFlags);
                _fileBounds = new Rectangle(x, headerMid - S(13), file.Width + S(26), S(26));
                _hits.Add(new Hit { Kind = HitKind.File, Bounds = _fileBounds });
                x = _fileBounds.Right + S(4);
            }
            foreach (ToolStripMenuItem item in HeaderCommands)
            {
                Rectangle bounds = new Rectangle(x, headerMid - S(13), S(28), S(26));
                _headerBounds[item] = bounds;
                _hits.Add(new Hit { Kind = HitKind.HeaderCommand, Tag = item, Bounds = bounds });
                x = bounds.Right + S(2);
            }
            _themeBounds = new Rectangle(x, headerMid - S(13), S(28), S(26));
            _hits.Add(new Hit { Kind = HitKind.ThemeToggle, Bounds = _themeBounds });
            x = _themeBounds.Right + S(2);
            x += S(10);
            Size document = TextRenderer.MeasureText(g, _documentName, _fontHeader, Size.Empty, TextFlags);
            _documentBounds = new Rectangle(x, headerMid - S(14), Math.Max(S(90), document.Width + S(28)), S(28));
            // Account: the initials on a disc, the name and a chevron, at the right; only the disc where it is narrow
            _accountBounds = Rectangle.Empty;
            if (!string.IsNullOrEmpty(_accountName))
            {
                Size name = TextRenderer.MeasureText(g, _accountName, _fontHeader, Size.Empty, TextFlags);
                int full = S(6) + S(24) + S(8) + name.Width + S(8) + S(8) + S(8);
                int compact = S(6) + S(24) + S(6);
                _accountCompact = width - S(10) - full < _documentBounds.Right + S(16);
                int accountWidth = _accountCompact ? compact : full;
                _accountBounds = new Rectangle(width - S(10) - accountWidth, headerMid - S(15), accountWidth, S(30));
                if (_accountBounds.X > _documentBounds.Right + S(4))
                    _hits.Add(new Hit { Kind = HitKind.Account, Bounds = _accountBounds });
                else _accountBounds = Rectangle.Empty;
            }
            // Body
            int top = HeaderHeight + S(4);
            _workspaceBounds = new Rectangle(S(4), top, S(96), PanelHeight);
            _hits.Add(new Hit { Kind = HitKind.Workspace, Bounds = _workspaceBounds });
            int panelLeft = _workspaceBounds.Right + S(4);
            _panelBounds = new Rectangle(panelLeft, top, Math.Max(S(100), width - panelLeft - S(4)), PanelHeight);
            // Tabs
            LayoutTabs(g);
            // Groups of the selected tab
            if (_selectedTab != null) LayoutGroups(g, _selectedTab);
        }
        // A ribbon too narrow for the tabs first moves them closer to each other and then lists the last ones, those that
        // are disabled in the workspace first, in the drop down of a chevron at the end of the row
        private void LayoutTabs(Graphics g)
        {
            _hiddenTabs.Clear();
            _moreTabsBounds = Rectangle.Empty;
            List<RibbonTab> shown = new List<RibbonTab>();
            foreach (RibbonTab tab in _tabs)
            {
                tab.Bounds = Rectangle.Empty;
                if (tab.Source == null || tab.Source.Available) shown.Add(tab);
            }
            if (shown.Count == 0) return;
            //
            Dictionary<RibbonTab, int> textWidths = shown.ToDictionary(tab => tab,
                tab => TextRenderer.MeasureText(g, tab.Text, _fontTabSelected, Size.Empty, TextFlags).Width);
            int gap = S(2);
            int available = _panelBounds.Width - S(16);
            int free = available - textWidths.Values.Sum() - (shown.Count - 1) * gap;
            int padding = Math.Max(S(10), Math.Min(S(22), free / shown.Count));
            Func<int> tabsWidth = () => shown.Sum(tab => textWidths[tab] + padding) + (shown.Count - 1) * gap;
            if (tabsWidth() > available)
            {
                available -= S(24) + gap;
                foreach (RibbonTab tab in shown.AsEnumerable().Reverse()
                                               .OrderBy(tab => tab.Source == null || tab.Source.Enabled).ToArray())
                {
                    if (tabsWidth() <= available) break;
                    if (tab != _selectedTab) shown.Remove(tab);
                }
                _hiddenTabs.AddRange(textWidths.Keys.Where(tab => !shown.Contains(tab)).OrderBy(tab => _tabs.IndexOf(tab)));
            }
            //
            int x = _panelBounds.X + S(8);
            int y = _panelBounds.Y + S(4);
            int height = TabRowHeight - S(8);
            foreach (RibbonTab tab in shown)
            {
                tab.Bounds = new Rectangle(x, y, textWidths[tab] + padding, height);
                _hits.Add(new Hit { Kind = HitKind.Tab, Tag = tab, Bounds = tab.Bounds });
                x = tab.Bounds.Right + gap;
            }
            if (_hiddenTabs.Count > 0)
            {
                _moreTabsBounds = new Rectangle(x, y, S(24), height);
                _hits.Add(new Hit { Kind = HitKind.MoreTabs, Bounds = _moreTabsBounds });
            }
        }
        private void LayoutGroups(Graphics g, RibbonTab tab)
        {
            int top = _panelBounds.Y + TabRowHeight + 1;
            int available = _panelBounds.Width - S(12);
            List<RibbonGroup> groups = tab.Groups.Where(gr => gr.Commands.Any(c => c.Available)).ToList();
            foreach (RibbonGroup group in groups) group.Collapsed = false;
            // Collapse the widest groups to one button each until the tab fits
            while (true)
            {
                int total = groups.Sum(gr => MeasureGroup(g, gr));
                if (total <= available) break;
                RibbonGroup widest = groups.Where(gr => !gr.Collapsed && gr.Commands.Count(c => c.Available) > 1)
                                           .OrderByDescending(gr => MeasureGroup(g, gr)).FirstOrDefault();
                if (widest == null) break;
                widest.Collapsed = true;
            }
            int x = _panelBounds.X + S(6);
            foreach (RibbonGroup group in groups)
            {
                int groupWidth = MeasureGroup(g, group);
                group.Bounds = new Rectangle(x, top, groupWidth, ButtonsHeight + CaptionHeight);
                List<RibbonCommand> commands = VisibleCommands(group);
                int commandsWidth = commands.Sum(c => MeasureCommand(g, c));
                int cx = x + (groupWidth - commandsWidth) / 2;
                foreach (RibbonCommand command in commands)
                {
                    int w = MeasureCommand(g, command);
                    command.Bounds = new Rectangle(cx, top + S(3), w, ButtonsHeight - S(4));
                    _hits.Add(new Hit { Kind = HitKind.Command, Tag = command, Bounds = command.Bounds });
                    cx += w;
                }
                Size caption = TextRenderer.MeasureText(g, group.Caption, _fontCaption, Size.Empty, TextFlags);
                int captionWidth = caption.Width + S(20);
                group.CaptionBounds = new Rectangle(x + (groupWidth - captionWidth) / 2, top + ButtonsHeight,
                                                    captionWidth, CaptionHeight - S(3));
                _hits.Add(new Hit { Kind = HitKind.Caption, Tag = group, Bounds = group.CaptionBounds });
                x += groupWidth;
            }
        }
        private List<RibbonCommand> VisibleCommands(RibbonGroup group)
        {
            if (group.Collapsed)
            {
                if (group.CollapsedCommand == null)
                {
                    RibbonCommand first = group.Commands.FirstOrDefault();
                    group.CollapsedCommand = new RibbonCommand
                    {
                        Text = group.Caption,
                        IconFactory = first != null ? first.IconFactory : null,
                        CollapsedGroup = group
                    };
                }
                return new List<RibbonCommand> { group.CollapsedCommand };
            }
            return group.Commands.Where(c => c.Available).ToList();
        }
        private int MeasureGroup(Graphics g, RibbonGroup group)
        {
            int commands = VisibleCommands(group).Sum(c => MeasureCommand(g, c));
            Size caption = TextRenderer.MeasureText(g, group.Caption, _fontCaption, Size.Empty, TextFlags);
            return Math.Max(commands, caption.Width + S(24)) + S(10);
        }
        private int MeasureCommand(Graphics g, RibbonCommand command)
        {
            int maxLine = S(88);
            string text = command.Text ?? "";
            Size whole = TextRenderer.MeasureText(g, text, _fontLabel, Size.Empty, TextFlags);
            int arrow = command.IsDropDown ? S(9) : 0;
            if (whole.Width + arrow <= maxLine)
            {
                command.Lines = new[] { text };
            }
            else
            {
                // Two lines, split at the space that balances them best
                string[] words = text.Split(' ');
                string bestA = text, bestB = "";
                int best = int.MaxValue;
                for (int i = 1; i < words.Length; i++)
                {
                    string a = string.Join(" ", words, 0, i);
                    string b = string.Join(" ", words, i, words.Length - i);
                    int wa = TextRenderer.MeasureText(g, a, _fontLabel, Size.Empty, TextFlags).Width;
                    int wb = TextRenderer.MeasureText(g, b, _fontLabel, Size.Empty, TextFlags).Width + arrow;
                    int m = Math.Max(wa, wb);
                    if (m < best) { best = m; bestA = a; bestB = b; }
                }
                command.Lines = bestB.Length > 0 ? new[] { bestA, bestB } : new[] { text };
            }
            int widest = 0;
            for (int i = 0; i < command.Lines.Length; i++)
            {
                int w = TextRenderer.MeasureText(g, command.Lines[i], _fontLabel, Size.Empty, TextFlags).Width;
                if (i == command.Lines.Length - 1) w += arrow;
                widest = Math.Max(widest, w);
            }
            return Math.Max(S(50), Math.Min(widest, S(120)) + S(14));
        }

        // Painting                                                                                                              
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            EnsureLayout(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(GearheadTheme.Frame);
            PaintHeader(g);
            PaintWorkspace(g);
            PaintPanel(g);
        }
        private void PaintHeader(Graphics g)
        {
            Rectangle header = new Rectangle(0, 0, ClientSize.Width, HeaderHeight);
            using (SolidBrush brush = new SolidBrush(GearheadTheme.Header)) g.FillRectangle(brush, header);
            // A light banner is parted from the tabs under it by a line
            if (!GearheadTheme.IsDark)
                using (Pen pen = new Pen(GearheadTheme.DarkBorder))
                    g.DrawLine(pen, 0, HeaderHeight - 1, ClientSize.Width, HeaderHeight - 1);
            int mid = HeaderHeight / 2;
            int x = S(10);
            if (Logo != null) g.DrawImage(Logo, new Rectangle(x, mid - S(10), S(20), S(20)));
            x += S(22) + S(6);
            Size product = TextRenderer.MeasureText(g, ProductTitle, _fontProduct, Size.Empty, TextFlags);
            TextRenderer.DrawText(g, ProductTitle, _fontProduct, new Point(x, mid - product.Height / 2),
                                  GearheadTheme.DarkTextBright, TextFlags);
            // File
            if (FileMenu != null)
            {
                PaintHeaderHover(g, _fileBounds, HitKind.File, null);
                string text = CleanText(FileMenu.Text);
                Size size = TextRenderer.MeasureText(g, text, _fontHeader, Size.Empty, TextFlags);
                Color color = _headerFileEnabled ? GearheadTheme.HeaderText : GearheadTheme.HeaderTextDim;
                TextRenderer.DrawText(g, text, _fontHeader, new Point(_fileBounds.X + S(8), mid - size.Height / 2), color, TextFlags);
                DrawChevron(g, new Point(_fileBounds.X + S(8) + size.Width + S(7), mid), color, S(3));
            }
            // Save, Undo, Redo
            foreach (ToolStripMenuItem item in HeaderCommands)
            {
                Rectangle bounds;
                if (!_headerBounds.TryGetValue(item, out bounds)) continue;
                bool enabled;
                if (!_headerEnabled.TryGetValue(item, out enabled)) enabled = IsUsable(item);
                if (enabled) PaintHeaderHover(g, bounds, HitKind.HeaderCommand, item);
                Image image = item.Image != null ? ThemeImages.Scaled(item.Image, S(18), GearheadTheme.IsDark) : ThemeImages.Glyph(RibbonGlyph.Generic, S(18));
                if (!enabled) image = ThemeImages.Disabled(image);
                g.DrawImage(image, new Rectangle(bounds.X + (bounds.Width - S(18)) / 2, bounds.Y + (bounds.Height - S(18)) / 2, S(18), S(18)));
            }
            // The mode: a moon switches to the dark mode, a sun to the light one
            PaintHeaderHover(g, _themeBounds, HitKind.ThemeToggle, null);
            DrawModeGlyph(g, _themeBounds);
            // Divider and document tab
            using (Pen pen = new Pen(GearheadTheme.DarkBorder))
                g.DrawLine(pen, _documentBounds.X - S(6), mid - S(9), _documentBounds.X - S(6), mid + S(9));
            using (GraphicsPath path = GearheadTheme.RoundedRectangle(_documentBounds, S(4)))
            {
                using (SolidBrush brush = new SolidBrush(GearheadTheme.DocumentTab)) g.FillPath(brush, path);
                // A white tab on the light banner has an outline
                if (!GearheadTheme.IsDark) using (Pen pen = new Pen(GearheadTheme.DarkBorder)) g.DrawPath(pen, path);
            }
            Size document = TextRenderer.MeasureText(g, _documentName, _fontHeader, Size.Empty, TextFlags);
            TextRenderer.DrawText(g, _documentName, _fontHeader,
                                  new Point(_documentBounds.X + (_documentBounds.Width - document.Width) / 2, mid - document.Height / 2),
                                  GearheadTheme.HeaderText, TextFlags);
            PaintAccount(g, mid);
        }
        private void PaintAccount(Graphics g, int mid)
        {
            if (_accountBounds.IsEmpty) return;
            PaintHeaderHover(g, _accountBounds, HitKind.Account, null);
            SmoothingMode smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle disc = new Rectangle(_accountBounds.X + S(6), mid - S(12), S(24), S(24));
            using (SolidBrush brush = new SolidBrush(GearheadTheme.Accent)) g.FillEllipse(brush, disc);
            g.SmoothingMode = smoothing;
            using (Font font = new Font("Segoe UI Semibold", 8f))
                TextRenderer.DrawText(g, _accountInitials ?? "", font, disc, Color.White,
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFlags);
            if (_accountCompact) return;
            Size name = TextRenderer.MeasureText(g, _accountName, _fontHeader, Size.Empty, TextFlags);
            int x = disc.Right + S(8);
            TextRenderer.DrawText(g, _accountName, _fontHeader, new Point(x, mid - name.Height / 2), GearheadTheme.HeaderText, TextFlags);
            DrawChevron(g, new Point(x + name.Width + S(9), mid), GearheadTheme.HeaderText, S(3));
        }
        private void ShowAccountMenu()
        {
            ToolStripDropDownMenu menu = NewDropDown();
            menu.ShowImageMargin = false;
            ToolStripLabel name = new ToolStripLabel(_accountName) { Font = new Font("Segoe UI Semibold", 9.75f), Padding = new Padding(4, 4, 12, 0) };
            menu.Items.Add(name);
            if (!string.IsNullOrEmpty(_accountEmail))
                menu.Items.Add(new ToolStripLabel(_accountEmail) { ForeColor = GearheadTheme.DarkTextDim, Padding = new Padding(4, 0, 12, 2) });
            string status = null;
            try { status = GetAccountStatus?.Invoke(); } catch (Exception) { }
            if (!string.IsNullOrEmpty(status))
                menu.Items.Add(new ToolStripLabel(status) { ForeColor = GearheadTheme.Accent, Padding = new Padding(4, 0, 12, 4) });
            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem signOut = new ToolStripMenuItem("Sign Out");
            signOut.Click += (s, e) =>
            {
                if (Blocked()) return;
                SignOutRequested?.Invoke(this, EventArgs.Empty);
            };
            menu.Items.Add(signOut);
            menu.Disposed += (s, e) => name.Font.Dispose();
            // Under the right end of the chip, so that the drop down stays inside the window
            Size size = menu.GetPreferredSize(Size.Empty);
            int x = Math.Max(0, _accountBounds.Right - size.Width);
            ShowDropDown(menu, new Rectangle(x, _accountBounds.Y, size.Width, _accountBounds.Height));
        }
        private void PaintHeaderHover(Graphics g, Rectangle bounds, HitKind kind, object tag)
        {
            bool hot = _hot != null && _hot.Kind == kind && (tag == null || _hot.Tag == tag);
            if (!hot) return;
            using (GraphicsPath path = GearheadTheme.RoundedRectangle(bounds, S(4)))
            using (SolidBrush brush = new SolidBrush(GearheadTheme.HeaderHover))
                g.FillPath(brush, path);
        }
        private void DrawModeGlyph(Graphics g, Rectangle bounds)
        {
            float size = S(16);
            RectangleF r = new RectangleF(bounds.X + (bounds.Width - size) / 2f, bounds.Y + (bounds.Height - size) / 2f, size, size);
            Color color = GearheadTheme.HeaderText;
            if (!GearheadTheme.IsDark)
            {
                // Moon: a disc with a disc cut out of it
                using (GraphicsPath moon = new GraphicsPath())
                using (Region region = new Region())
                {
                    moon.AddEllipse(r.X + size * 0.08f, r.Y + size * 0.08f, size * 0.84f, size * 0.84f);
                    region.MakeEmpty();
                    region.Union(moon);
                    using (GraphicsPath cut = new GraphicsPath())
                    {
                        cut.AddEllipse(r.X + size * 0.36f, r.Y - size * 0.06f, size * 0.74f, size * 0.74f);
                        region.Exclude(cut);
                    }
                    using (SolidBrush brush = new SolidBrush(color)) g.FillRegion(brush, region);
                }
            }
            else
            {
                // Sun: a disc with rays
                float cx = r.X + size / 2, cy = r.Y + size / 2;
                using (SolidBrush brush = new SolidBrush(color))
                    g.FillEllipse(brush, cx - size * 0.22f, cy - size * 0.22f, size * 0.44f, size * 0.44f);
                using (Pen pen = new Pen(color, Math.Max(1.4f, size / 11f)))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        g.DrawLine(pen, cx + (float)Math.Cos(a) * size * 0.34f, cy + (float)Math.Sin(a) * size * 0.34f,
                                   cx + (float)Math.Cos(a) * size * 0.47f, cy + (float)Math.Sin(a) * size * 0.47f);
                    }
                }
            }
        }
        private void PaintWorkspace(Graphics g)
        {
            Rectangle box = _workspaceBounds;
            bool hot = _hot != null && _hot.Kind == HitKind.Workspace;
            using (GraphicsPath path = GearheadTheme.RoundedRectangle(new RectangleF(box.X + 0.5f, box.Y + 0.5f, box.Width - 1, box.Height - 1), S(5)))
            {
                using (SolidBrush brush = new SolidBrush(hot ? GearheadTheme.DarkHover : GearheadTheme.DarkPanel)) g.FillPath(brush, path);
                using (Pen pen = new Pen(GearheadTheme.DarkBorder)) g.DrawPath(pen, path);
            }
            // The accent line on top
            using (SolidBrush brush = new SolidBrush(GearheadTheme.Accent))
                g.FillRectangle(brush, box.X + S(6), box.Y + 1, box.Width - S(12), S(3));
            int workspace = _lastWorkspace;
            RibbonWorkspace current = workspace >= 0 && workspace < _workspaces.Count ? _workspaces[workspace] : null;
            Image icon = ThemeImages.Glyph(current != null ? current.Glyph : RibbonGlyph.Cube, S(30));
            int iconTop = box.Y + S(18);
            g.DrawImage(icon, new Rectangle(box.X + (box.Width - S(30)) / 2, iconTop, S(30), S(30)));
            string title = current != null ? current.Text : "Workspace";
            Size titleSize = TextRenderer.MeasureText(g, title, _fontWorkspace, Size.Empty, TextFlags);
            TextRenderer.DrawText(g, title, _fontWorkspace, new Point(box.X + (box.Width - titleSize.Width) / 2, iconTop + S(38)),
                                  GearheadTheme.DarkText, TextFlags);
            string caption = "Workspace";
            Size captionSize = TextRenderer.MeasureText(g, caption, _fontCaption, Size.Empty, TextFlags);
            int captionX = box.X + (box.Width - captionSize.Width - S(10)) / 2;
            int captionY = box.Bottom - CaptionHeight + S(1);
            TextRenderer.DrawText(g, caption, _fontCaption, new Point(captionX, captionY), GearheadTheme.DarkTextDim, TextFlags);
            DrawChevron(g, new Point(captionX + captionSize.Width + S(7), captionY + captionSize.Height / 2), GearheadTheme.DarkTextDim, S(3));
        }
        private void PaintPanel(Graphics g)
        {
            Rectangle panel = _panelBounds;
            using (GraphicsPath path = GearheadTheme.RoundedRectangle(new RectangleF(panel.X + 0.5f, panel.Y + 0.5f, panel.Width - 1, panel.Height - 1), S(5)))
            {
                using (SolidBrush brush = new SolidBrush(GearheadTheme.DarkPanel)) g.FillPath(brush, path);
                using (Pen pen = new Pen(GearheadTheme.DarkBorder)) g.DrawPath(pen, path);
            }
            // Tabs
            foreach (RibbonTab tab in _tabs)
            {
                if (tab.Bounds.IsEmpty) continue;
                bool selected = tab == _selectedTab;
                bool hot = _hot != null && _hot.Kind == HitKind.Tab && _hot.Tag == tab;
                if (selected || hot)
                {
                    using (GraphicsPath path = GearheadTheme.RoundedRectangle(tab.Bounds, S(4)))
                    using (SolidBrush brush = new SolidBrush(selected ? GearheadTheme.AccentDark : GearheadTheme.DarkHover))
                        g.FillPath(brush, path);
                }
                bool enabled = tab.Source == null || tab.Source.Enabled;
                Color color = selected ? GearheadTheme.AccentText : (enabled ? GearheadTheme.DarkText : GearheadTheme.DarkTextDisabled);
                Font font = selected ? _fontTabSelected : _fontTab;
                Size size = TextRenderer.MeasureText(g, tab.Text, font, Size.Empty, TextFlags);
                TextRenderer.DrawText(g, tab.Text, font,
                                      new Point(tab.Bounds.X + (tab.Bounds.Width - size.Width) / 2, tab.Bounds.Y + (tab.Bounds.Height - size.Height) / 2),
                                      color, TextFlags);
            }
            if (_hiddenTabs.Count > 0)
            {
                PaintHoverBack(g, _moreTabsBounds, HitKind.MoreTabs, null, false);
                DrawChevron(g, new Point(_moreTabsBounds.X + _moreTabsBounds.Width / 2, _moreTabsBounds.Y + _moreTabsBounds.Height / 2),
                            GearheadTheme.DarkText, S(4));
            }
            // The line under the tabs
            int lineY = panel.Y + TabRowHeight;
            using (Pen pen = new Pen(GearheadTheme.DarkDivider)) g.DrawLine(pen, panel.X + 1, lineY, panel.Right - 2, lineY);
            if (_selectedTab == null) return;
            // Groups
            List<RibbonGroup> groups = _selectedTab.Groups.Where(gr => gr.Commands.Any(c => c.Available)).ToList();
            for (int i = 0; i < groups.Count; i++)
            {
                RibbonGroup group = groups[i];
                foreach (RibbonCommand command in VisibleCommands(group)) PaintCommand(g, command);
                // Caption
                bool hot = _hot != null && _hot.Kind == HitKind.Caption && _hot.Tag == group;
                if (hot)
                {
                    using (GraphicsPath path = GearheadTheme.RoundedRectangle(group.CaptionBounds, S(3)))
                    using (SolidBrush brush = new SolidBrush(GearheadTheme.DarkHover))
                        g.FillPath(brush, path);
                }
                Size caption = TextRenderer.MeasureText(g, group.Caption, _fontCaption, Size.Empty, TextFlags);
                int cx = group.CaptionBounds.X + (group.CaptionBounds.Width - caption.Width - S(10)) / 2;
                int cy = group.CaptionBounds.Y + (group.CaptionBounds.Height - caption.Height) / 2;
                Color captionColor = hot ? GearheadTheme.DarkText : GearheadTheme.DarkTextDim;
                TextRenderer.DrawText(g, group.Caption, _fontCaption, new Point(cx, cy), captionColor, TextFlags);
                DrawChevron(g, new Point(cx + caption.Width + S(7), cy + caption.Height / 2), captionColor, S(3));
                // Separator
                if (i < groups.Count - 1)
                {
                    int x = group.Bounds.Right - 1;
                    using (Pen pen = new Pen(GearheadTheme.DarkDivider))
                        g.DrawLine(pen, x, group.Bounds.Y + S(6), x, panel.Bottom - S(6));
                }
            }
        }
        private void PaintCommand(Graphics g, RibbonCommand command)
        {
            Rectangle bounds = command.Bounds;
            bool enabled = command.CollapsedGroup != null || command.Enabled;
            bool hot = enabled && _hot != null && _hot.Kind == HitKind.Command && _hot.Tag == command;
            bool pressed = hot && _pressed != null && _pressed.Tag == command;
            if (command.Checked && command.CollapsedGroup == null)
            {
                using (GraphicsPath path = GearheadTheme.RoundedRectangle(new RectangleF(bounds.X + 1.5f, bounds.Y + 0.5f, bounds.Width - 3, bounds.Height - 1), S(4)))
                {
                    using (SolidBrush brush = new SolidBrush(GearheadTheme.AccentDark)) g.FillPath(brush, path);
                    using (Pen pen = new Pen(GearheadTheme.Accent)) g.DrawPath(pen, path);
                }
            }
            else if (hot)
            {
                using (GraphicsPath path = GearheadTheme.RoundedRectangle(new RectangleF(bounds.X + 1, bounds.Y, bounds.Width - 2, bounds.Height), S(4)))
                using (SolidBrush brush = new SolidBrush(pressed ? GearheadTheme.DarkPressed : GearheadTheme.DarkHover))
                    g.FillPath(brush, path);
            }
            int iconSize = S(24);
            Image icon = command.Icon ?? ThemeImages.Glyph(RibbonGlyph.Generic, iconSize);
            if (!enabled) icon = ThemeImages.Disabled(icon);
            g.DrawImage(icon, new Rectangle(bounds.X + (bounds.Width - iconSize) / 2, bounds.Y + S(5), iconSize, iconSize));
            Color color = enabled ? GearheadTheme.DarkText : GearheadTheme.DarkTextDisabled;
            int y = bounds.Y + S(33);
            int lineHeight = S(14);
            for (int i = 0; i < command.Lines.Length; i++)
            {
                string line = command.Lines[i];
                Size size = TextRenderer.MeasureText(g, line, _fontLabel, Size.Empty, TextFlags);
                bool last = i == command.Lines.Length - 1;
                int arrow = last && command.IsDropDown ? S(9) : 0;
                int lx = bounds.X + (bounds.Width - size.Width - arrow) / 2;
                TextRenderer.DrawText(g, line, _fontLabel, new Rectangle(lx, y, Math.Min(size.Width, bounds.Width - arrow), size.Height),
                                      color, TextFlags | TextFormatFlags.EndEllipsis);
                if (arrow > 0) DrawChevron(g, new Point(lx + size.Width + S(5), y + size.Height / 2 + S(1)), color, S(3));
                y += lineHeight;
            }
        }
        private void PaintHoverBack(Graphics g, Rectangle bounds, HitKind kind, object tag, bool always)
        {
            bool hot = _hot != null && _hot.Kind == kind && (tag == null || _hot.Tag == tag);
            if (!hot && !always) return;
            using (GraphicsPath path = GearheadTheme.RoundedRectangle(bounds, S(4)))
            using (SolidBrush brush = new SolidBrush(GearheadTheme.DarkHover))
                g.FillPath(brush, path);
        }
        private static void DrawChevron(Graphics g, Point center, Color color, int size)
        {
            SmoothingMode mode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(color, Math.Max(1.2f, size / 2.2f)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawLines(pen, new[] { new PointF(center.X - size, center.Y - size / 2f),
                                         new PointF(center.X, center.Y + size / 2f),
                                         new PointF(center.X + size, center.Y - size / 2f) });
            }
            g.SmoothingMode = mode;
        }

        // Mouse                                                                                                                 
        private Hit HitTest(Point point)
        {
            for (int i = _hits.Count - 1; i >= 0; i--)
            {
                if (_hits[i].Bounds.Contains(point)) return _hits[i];
            }
            return null;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Hit hit = HitTest(e.Location);
            if (!SameHit(hit, _hot))
            {
                _hot = hit;
                Invalidate();
                _toolTip.SetToolTip(this, ToolTipFor(hit));
            }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hot != null)
            {
                _hot = null;
                _pressed = null;
                Invalidate();
            }
            _toolTip.SetToolTip(this, null);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _pressed = HitTest(e.Location);
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Hit pressed = _pressed;
            _pressed = null;
            Invalidate();
            if (e.Button != MouseButtons.Left || pressed == null) return;
            Hit hit = HitTest(e.Location);
            if (!SameHit(hit, pressed)) return;
            Activate(hit);
        }
        private static bool SameHit(Hit a, Hit b)
        {
            if (a == null || b == null) return a == b;
            return a.Kind == b.Kind && a.Tag == b.Tag;
        }
        private string ToolTipFor(Hit hit)
        {
            if (hit == null) return null;
            switch (hit.Kind)
            {
                case HitKind.Command:
                    {
                        RibbonCommand command = (RibbonCommand)hit.Tag;
                        if (command.CollapsedGroup != null) return command.Text;
                        string text = command.Source != null ? CleanText(command.Source.Text) : command.Text;
                        string keys = ShortcutText(command.Source);
                        return keys.Length > 0 ? text + " (" + keys + ")" : text;
                    }
                case HitKind.HeaderCommand:
                    {
                        ToolStripMenuItem item = (ToolStripMenuItem)hit.Tag;
                        string keys = ShortcutText(item);
                        return CleanText(item.Text) + (keys.Length > 0 ? " (" + keys + ")" : "");
                    }
                case HitKind.Caption: return "All " + ((RibbonGroup)hit.Tag).Caption + " commands";
                case HitKind.MoreTabs: return "More tabs";
                case HitKind.Workspace: return "Switch workspace";
                case HitKind.ThemeToggle: return GearheadTheme.IsDark ? "Switch to the light mode" : "Switch to the dark mode";
                case HitKind.Account: return _accountEmail != null ? "Signed in as " + _accountEmail : "Account";
                default: return null;
            }
        }
        private static string ShortcutText(ToolStripMenuItem item)
        {
            if (item == null) return "";
            if (!string.IsNullOrEmpty(item.ShortcutKeyDisplayString)) return item.ShortcutKeyDisplayString;
            if (item.ShortcutKeys == Keys.None) return "";
            return TypeDescriptor.GetConverter(typeof(Keys)).ConvertToString(item.ShortcutKeys);
        }
        private void Activate(Hit hit)
        {
            switch (hit.Kind)
            {
                case HitKind.Tab:
                    SelectTab((RibbonTab)hit.Tag);
                    return;
                case HitKind.MoreTabs:
                    ShowMoreTabsMenu();
                    return;
                case HitKind.Workspace:
                    if (Blocked()) return;
                    ShowWorkspaceMenu();
                    return;
                case HitKind.ThemeToggle:
                    GearheadTheme.Mode = GearheadTheme.IsDark ? ThemeMode.Light : ThemeMode.Dark;
                    return;
                case HitKind.Account:
                    if (Blocked()) return;
                    ShowAccountMenu();
                    return;
                case HitKind.File:
                    if (Blocked() || FileMenu == null || !FileMenu.Enabled) return;
                    ShowDropDown(MirrorItems(FileMenu.DropDownItems.Cast<ToolStripItem>()), _fileBounds);
                    return;
                case HitKind.HeaderCommand:
                    {
                        ToolStripMenuItem item = (ToolStripMenuItem)hit.Tag;
                        if (Blocked() || !IsUsable(item)) return;
                        item.PerformClick();
                        RefreshState();
                        return;
                    }
                case HitKind.Caption:
                    {
                        if (Blocked()) return;
                        RibbonGroup group = (RibbonGroup)hit.Tag;
                        ShowDropDown(MirrorItems(group.MenuItems), group.CaptionBounds);
                        return;
                    }
                case HitKind.Command:
                    {
                        RibbonCommand command = (RibbonCommand)hit.Tag;
                        if (Blocked()) return;
                        if (command.CollapsedGroup != null)
                        {
                            ShowDropDown(MirrorItems(command.CollapsedGroup.MenuItems), command.Bounds);
                            return;
                        }
                        if (command.Source == null || !IsUsable(command.Source)) return;
                        if (command.Source.HasDropDownItems)
                        {
                            ToolStripDropDown dropDown = MirrorItems(command.Source.DropDownItems.Cast<ToolStripItem>());
                            if (_keepOpen.Contains(command.Source)) KeepOpen(dropDown);
                            ShowDropDown(dropDown, command.Bounds);
                            return;
                        }
                        command.Source.PerformClick();
                        RefreshState();
                        return;
                    }
            }
        }
        private void SelectTab(RibbonTab tab)
        {
            _selectedTab = tab;
            InvalidateLayout();
            RefreshState();
        }
        // The tabs a narrow ribbon has no room for
        private void ShowMoreTabsMenu()
        {
            ToolStripDropDownMenu menu = NewDropDown();
            menu.ShowImageMargin = false;
            foreach (RibbonTab tab in _hiddenTabs)
            {
                RibbonTab picked = tab;
                ToolStripMenuItem item = new ToolStripMenuItem(tab.Text.Replace("&", "&&"));
                item.Enabled = tab.Source == null || tab.Source.Enabled;
                item.Click += (s, e) => SelectTab(picked);
                menu.Items.Add(item);
            }
            ShowDropDown(menu, _moreTabsBounds);
        }
        // A card with a row for each workspace, see WorkspaceMenuPanel
        private void ShowWorkspaceMenu()
        {
            WorkspaceMenuPanel panel = new WorkspaceMenuPanel(_workspaces, _lastWorkspace, S);
            ToolStripControlHost host = new ToolStripControlHost(panel) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = panel.Size };
            ToolStripDropDown dropDown = new ToolStripDropDown { Padding = Padding.Empty, DropShadowEnabled = true, BackColor = panel.BackColor };
            dropDown.Items.Add(host);
            panel.WorkspacePicked += index =>
            {
                dropDown.Close(ToolStripDropDownCloseReason.ItemClicked);
                if (Blocked()) return;
                SetWorkspace?.Invoke(index);
                RefreshState();
            };
            ShowDropDown(dropDown, _workspaceBounds);
            panel.Focus();
        }

        // Drop downs                                                                                                            
        private static ToolStripDropDownMenu NewDropDown()
        {
            ToolStripDropDownMenu menu = new ToolStripDropDownMenu();
            menu.Renderer = GearheadTheme.DarkRenderer;
            menu.ShowImageMargin = true;
            menu.ShowCheckMargin = false;
            return menu;
        }
        private void ShowDropDown(ToolStripDropDown dropDown, Rectangle below)
        {
            if (dropDown.Items.Count == 0)
            {
                dropDown.Dispose();
                return;
            }
            if (_openDropDown != null && !_openDropDown.IsDisposed) _openDropDown.Close();
            _openDropDown = dropDown;
            dropDown.Closed += (s, e) =>
            {
                // Disposed once its click is handled
                BeginInvoke((MethodInvoker)(() =>
                {
                    if (_openDropDown == dropDown) _openDropDown = null;
                    dropDown.Dispose();
                }));
            };
            dropDown.Show(this, new Point(below.X, below.Bottom + S(2)));
        }
        // A drop down of mirrors of menu items: a mirror is enabled, checked and shown as its item is, and its click
        // performs the item's click
        private ToolStripDropDownMenu MirrorItems(IEnumerable<ToolStripItem> items)
        {
            ToolStripDropDownMenu menu = NewDropDown();
            AddMirrors(menu.Items, items);
            return menu;
        }
        private void AddMirrors(ToolStripItemCollection target, IEnumerable<ToolStripItem> items)
        {
            foreach (ToolStripItem item in items)
            {
                if (item is ToolStripSeparator)
                {
                    if (target.Count > 0 && !(target[target.Count - 1] is ToolStripSeparator)) target.Add(new ToolStripSeparator());
                    continue;
                }
                ToolStripMenuItem source = item as ToolStripMenuItem;
                if (source == null || !source.Available) continue;
                ToolStripMenuItem mirror = new ToolStripMenuItem(source.Text, ThemeImages.ForTheme(source.Image));
                mirror.Enabled = IsUsable(source);
                mirror.Checked = source.Checked;
                mirror.Tag = source;
                if (!GearheadToolStripRenderer.HasDefaultForeColor(source)) mirror.ForeColor = source.ForeColor;
                string keys = ShortcutText(source);
                if (keys.Length > 0) mirror.ShortcutKeyDisplayString = keys;
                if (source.HasDropDownItems)
                {
                    mirror.DropDown.Renderer = GearheadTheme.DarkRenderer;
                    AddMirrors(mirror.DropDownItems, source.DropDownItems.Cast<ToolStripItem>());
                    if (_keepOpen.Contains(source)) KeepOpen(mirror.DropDown);
                }
                else
                {
                    mirror.Click += Mirror_Click;
                }
                target.Add(mirror);
            }
            // No separator at the end
            while (target.Count > 0 && target[target.Count - 1] is ToolStripSeparator) target.RemoveAt(target.Count - 1);
        }
        private void Mirror_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem mirror = sender as ToolStripMenuItem;
            ToolStripMenuItem source = mirror != null ? mirror.Tag as ToolStripMenuItem : null;
            if (source == null || Blocked() || !IsUsable(source)) return;
            source.PerformClick();
            // The other items of an open drop down follow the switched one
            if (mirror.Owner != null)
            {
                foreach (ToolStripItem sibling in mirror.Owner.Items)
                {
                    if (sibling is ToolStripMenuItem siblingItem && siblingItem.Tag is ToolStripMenuItem siblingSource)
                    {
                        siblingItem.Checked = siblingSource.Checked;
                        siblingItem.Enabled = IsUsable(siblingSource);
                    }
                }
            }
            RefreshState();
        }
        private static void KeepOpen(ToolStripDropDown dropDown)
        {
            dropDown.Closing += (s, e) =>
            {
                if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked) e.Cancel = true;
            };
        }

        // Building                                                                                                              
        // Builds a tab of a menu. A sub menu of the menu is a group of its own, captioned by its text, which shows up to
        // four of its commands - create, edit, duplicate and delete first; a run of plain items between separators is a
        // group captioned by captionFor(first item text), or by the tab, and shows all of them. Every item of a group is
        // listed by its caption.
        public static RibbonTab BuildTab(string text, ToolStripMenuItem menu, Func<string, string> captionFor,
                                         ICollection<ToolStripMenuItem> dropDownOnly, int iconSize)
        {
            RibbonTab tab = new RibbonTab { Text = text, Source = menu };
            List<ToolStripItem> run = new List<ToolStripItem>();
            Action flush = () =>
            {
                if (run.Count(i => i is ToolStripMenuItem) == 0) { run.Clear(); return; }
                ToolStripMenuItem first = run.OfType<ToolStripMenuItem>().First();
                string caption = (captionFor != null ? captionFor(CleanText(first.Text)) : null) ?? text;
                RibbonGroup previous = tab.Groups.Count > 0 ? tab.Groups[tab.Groups.Count - 1] : null;
                RibbonGroup group;
                if (previous != null && previous.Caption == caption && previous.Commands.All(c => c.Source == null ||
                    c.Source.OwnerItem == menu))
                {
                    group = previous;   // runs of the same caption are one group
                    group.MenuItems.Add(new ToolStripSeparator());
                }
                else
                {
                    group = new RibbonGroup { Caption = caption };
                    tab.Groups.Add(group);
                }
                foreach (ToolStripItem item in run)
                {
                    group.MenuItems.Add(item);
                    if (item is ToolStripMenuItem menuItem)
                        group.Commands.Add(CreateCommand(menuItem, null, iconSize));
                }
                run.Clear();
            };
            foreach (ToolStripItem item in menu.DropDownItems)
            {
                if (item is ToolStripSeparator)
                {
                    flush();
                    continue;
                }
                ToolStripMenuItem menuItem = item as ToolStripMenuItem;
                if (menuItem == null) continue;
                if (menuItem.HasDropDownItems && (dropDownOnly == null || !dropDownOnly.Contains(menuItem)))
                {
                    flush();
                    tab.Groups.Add(BuildSubMenuGroup(menuItem, iconSize));
                }
                else run.Add(menuItem);
            }
            flush();
            return tab;
        }
        private static RibbonGroup BuildSubMenuGroup(ToolStripMenuItem subMenu, int iconSize)
        {
            RibbonGroup group = new RibbonGroup { Caption = CleanText(subMenu.Text) };
            group.MenuItems.AddRange(subMenu.DropDownItems.Cast<ToolStripItem>());
            List<ToolStripMenuItem> items = subMenu.DropDownItems.OfType<ToolStripMenuItem>().ToList();
            List<ToolStripMenuItem> shown;
            const int maxShown = 4;
            if (items.Count <= maxShown) shown = items;
            else
            {
                string[] primary = { "Create", "Edit", "Duplicate", "Delete" };
                List<ToolStripMenuItem> chosen = items.Where(i => primary.Contains(CleanText(i.Text))).ToList();
                foreach (ToolStripMenuItem item in items.Where(i => i.Image != null))
                    if (chosen.Count < maxShown && !chosen.Contains(item)) chosen.Add(item);
                foreach (ToolStripMenuItem item in items)
                    if (chosen.Count < maxShown && !chosen.Contains(item)) chosen.Add(item);
                shown = items.Where(i => chosen.Take(maxShown).Contains(i)).ToList();
            }
            foreach (ToolStripMenuItem item in shown) group.Commands.Add(CreateCommand(item, subMenu, iconSize));
            return group;
        }
        private static RibbonCommand CreateCommand(ToolStripMenuItem item, ToolStripMenuItem subMenu, int iconSize)
        {
            string text = CleanText(item.Text);
            return new RibbonCommand
            {
                Text = text,
                Source = item,
                SourceText = item.Text,
                IconFactory = () => IconFor(text, item.Image, subMenu != null ? subMenu.Image : null,
                                            subMenu != null ? CleanText(subMenu.Text) : text, iconSize)
            };
        }
        // The icon of a command: its own image, or the image of its item with a badge that tells the command, or a
        // glyph chosen by its words
        private static Image IconFor(string text, Image own, Image entity, string entityText, int size)
        {
            string lower = text.ToLowerInvariant();
            RibbonGlyph entityGlyph = GlyphFor(entityText.ToLowerInvariant(), RibbonGlyph.Generic);
            if (lower == "create") return ThemeImages.WithBadge(entity, entityGlyph, RibbonBadge.Plus, size);
            if (lower == "edit" || lower.StartsWith("edit ")) 
                return own != null ? ThemeImages.Scaled(own, size) : ThemeImages.WithBadge(entity, entityGlyph, RibbonBadge.Pencil, size);
            if (lower == "duplicate") return ThemeImages.WithBadge(entity, entityGlyph, RibbonBadge.Copy, size);
            if (own != null) return ThemeImages.Scaled(own, size);
            if (lower == "delete") return ThemeImages.WithBadge(entity, entityGlyph, RibbonBadge.Cross, size);
            RibbonGlyph glyph = GlyphFor(lower, RibbonGlyph.Generic);
            if (glyph == RibbonGlyph.Generic && entity != null) return ThemeImages.Scaled(entity, size);
            return ThemeImages.Glyph(glyph, size);
        }
        private static RibbonGlyph GlyphFor(string lower, RibbonGlyph fallback)
        {
            if (lower.Contains("import") || lower.Contains("open")) return RibbonGlyph.Import;
            if (lower.Contains("export")) return RibbonGlyph.Export;
            if (lower.Contains("swap")) return RibbonGlyph.Swap;
            if (lower.Contains("merge") || lower.Contains("fuse") || lower.Contains("append")) return RibbonGlyph.Merge;
            if (lower == "run" || lower.Contains("run history")) return RibbonGlyph.Play;
            if (lower.Contains("check")) return RibbonGlyph.Check;
            if (lower.Contains("monitor")) return RibbonGlyph.Monitor;
            if (lower == "kill") return RibbonGlyph.Stop;
            if (lower.Contains("result") || lower.Contains("output") || lower.Contains("contour")) return RibbonGlyph.Results;
            if (lower.Contains("setting") || lower.Contains("parameter") || lower.Contains("keyword") || lower.Contains("control"))
                return RibbonGlyph.Gear;
            if (lower.Contains("histor") || lower.Contains("regenerat")) return RibbonGlyph.History;
            if (lower.Contains("panel") || lower.Contains("editor") || lower.Contains("plot") || lower.Contains("advisor"))
                return RibbonGlyph.Panel;
            if (lower.Contains("hide") || lower.Contains("show") || lower.Contains("view") || lower.Contains("ids") ||
                lower.Contains("names") || lower.Contains("items")) return RibbonGlyph.Eye;
            if (lower.Contains("color") || lower.Contains("transparency") || lower.Contains("annotation")) return RibbonGlyph.Palette;
            if (lower.Contains("convert") || lower.Contains("converter")) return RibbonGlyph.Convert;
            if (lower.Contains("server") || lower.Contains("automation")) return RibbonGlyph.Server;
            if (lower.Contains("help") || lower.Contains("about") || lower.Contains("home page") || lower == "test")
                return RibbonGlyph.Help;
            if (lower.Contains("analy") || lower.Contains("quality") || lower.Contains("query") || lower.Contains("find"))
                return RibbonGlyph.Ruler;
            if (lower.Contains("mesh") || lower.Contains("node") || lower.Contains("element") || lower.Contains("remesh") ||
                lower.Contains("renumber")) return RibbonGlyph.Mesh;
            if (lower.Contains("part") || lower.Contains("solid") || lower.Contains("shell") || lower.Contains("face") ||
                lower.Contains("compound") || lower.Contains("geometry") || lower.Contains("transform") ||
                lower.Contains("translate") || lower.Contains("rotate") || lower.Contains("mirror") || lower.Contains("scale") ||
                lower.Contains("crop") || lower.Contains("smooth") || lower.Contains("repair") || lower.Contains("defeature") ||
                lower.Contains("split") || lower.Contains("cells") || lower.Contains("bod") || lower.Contains("surface") ||
                lower.Contains("feature") || lower.Contains("point") || lower.Contains("coordinate")) return RibbonGlyph.Cube;
            if (lower.Contains("material") || lower.Contains("section") || lower.Contains("distribution") ||
                lower.Contains("amplitude") || lower.Contains("condition") || lower.Contains("step") || lower.Contains("load") ||
                lower == "bc" || lower.Contains("field") || lower.Contains("constraint") || lower.Contains("contact") ||
                lower.Contains("interaction") || lower.Contains("analysis") || lower.Contains("set")) return RibbonGlyph.Document;
            if (lower.Contains("preview") || lower.Contains("propagate")) return RibbonGlyph.Eye;
            return fallback;
        }
    }
}
