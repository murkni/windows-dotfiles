using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    private const string InstanceMutexName = @"Local\KomorebiKeybindsHelper";
    internal static readonly int ActivateMessage = RegisterWindowMessage("KomorebiKeybindsHelperActivate");

    [STAThread]
    private static void Main()
    {
        bool created;
        using (var mutex = new Mutex(true, InstanceMutexName, out created))
        {
            if (!created)
            {
                var existing = FindWindow(null, "Keybinds");
                if (existing != IntPtr.Zero)
                    PostMessage(existing, ActivateMessage, IntPtr.Zero, IntPtr.Zero);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var appDirectory = Path.GetDirectoryName(Application.ExecutablePath);
            using (var form = new MainForm(appDirectory))
                Application.Run(form);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string windowName);

    [DllImport("user32.dll")]
    private static extern int RegisterWindowMessage(string message);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);
}

internal sealed class MainForm : Form
{
    private const int Radius = 16;
    private const int WmNcLButtonDown = 0x00A1;
    private const int HtCaption = 0x0002;
    private const int WmNcHitTest = 0x0084;
    private const int WmDwmColorizationColorChanged = 0x0320;
    private const int WmSettingChange = 0x001A;

    private static readonly Font TitleFont = new Font("Segoe UI Semibold", 21F, FontStyle.Regular, GraphicsUnit.Point);
    private static readonly Font SubtitleFont = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

    private readonly string appDirectory;
    private readonly Panel header;
    private readonly Panel tabBar;
    private readonly Panel statusBar;
    private readonly Label titleLabel;
    private readonly Label subtitleLabel;
    private readonly Label statsLabel;
    private readonly Label sourceLabel;
    private readonly Label statusLabel;
    private readonly Label readOnlyLabel;
    private readonly Label searchGlyph;
    private readonly Label searchPlaceholder;
    private readonly Panel searchPanel;
    private readonly TextBox searchBox;
    private readonly Button refreshButton;
    private readonly Button settingsButton;
    private readonly Button maximizeButton;
    private readonly Button closeButton;
    private readonly Button keyboardTab;
    private readonly Button keybindsTab;
    private readonly Button gesturesTab;
    private readonly Button customTab;
    private readonly Button addCustomButton;
    private readonly Button editCustomButton;
    private readonly Button deleteCustomButton;
    private readonly BindingView bindingView;
    private readonly KeyboardView keyboardView;

    private HelperSettings settings;
    private string customPath;
    private List<CustomBinding> customBindings;
    private List<BindingEntry> customEntries;
    private List<BindingEntry> keybinds;
    private List<BindingEntry> gestures;
    private List<WorkspaceInfo> workspaces;
    private List<string> warnings;
    private string currentMode = "Keyboard";
    private bool fullscreen;
    private Rectangle restoreBounds;
    private FormWindowState restoreState;

    public MainForm(string appDirectory)
    {
        this.appDirectory = appDirectory;
        Text = "Keybinds";
        Name = "KeybindsHelper";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = true;
        KeyPreview = true;
        ClientSize = new Size(1120, 720);
        MinimumSize = new Size(760, 540);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

        var contentPanel = new Panel { Name = "contentPanel", Dock = DockStyle.Fill, Tag = "background" };
        statusBar = new Panel { Name = "statusBar", Dock = DockStyle.Bottom, Height = 30, Tag = "header" };
        tabBar = new Panel { Name = "tabBar", Dock = DockStyle.Top, Height = 54, Tag = "surface" };
        header = new Panel { Name = "header", Dock = DockStyle.Top, Height = 94, Tag = "header" };

        titleLabel = new Label
        {
            Name = "titleLabel",
            Text = "⌨  Keybinds",
            Location = new Point(28, 16),
            Size = new Size(470, 36),
            Font = TitleFont,
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            Tag = "text"
        };
        subtitleLabel = new Label
        {
            Name = "subtitleLabel",
            Location = new Point(30, 57),
            Size = new Size(430, 20),
            Font = SubtitleFont,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            Tag = "muted"
        };
        statsLabel = new Label
        {
            Name = "statsLabel",
            Location = new Point(460, 57),
            Size = new Size(440, 20),
            Font = SubtitleFont,
            ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleRight,
            BackColor = Color.Transparent,
            Tag = "muted"
        };

        searchPanel = new Panel
        {
            Name = "searchPanel",
            Location = new Point(554, 22),
            Size = new Size(300, 32),
            Tag = "input"
        };
        searchGlyph = new Label
        {
            Name = "searchGlyph",
            Text = "\uE721",
            Location = new Point(526, 22),
            Size = new Size(24, 32),
            Font = new Font("Segoe MDL2 Assets", 14F),
            ForeColor = Theme.Dim,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent,
            Tag = "dim",
            Cursor = Cursors.Hand
        };
        searchBox = new TextBox
        {
            Name = "filterBox",
            AccessibleName = "Fuzzy search keybinds and gestures",
            Location = new Point(10, 5),
            Size = new Size(280, 22),
            BorderStyle = BorderStyle.None,
            AutoSize = false,
            Tag = "input",
            TabIndex = 0
        };
        searchPlaceholder = new Label
        {
            Name = "searchPlaceholder",
            Text = "Fuzzy search (Ctrl+F)",
            Location = new Point(12, 5),
            Size = new Size(276, 22),
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Theme.Dim,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Color.Transparent,
            Tag = "dim"
        };
        searchBox.TextChanged += (sender, args) =>
        {
            searchPlaceholder.Visible = searchBox.Text.Length == 0;
            ApplyFilter();
        };
        searchBox.GotFocus += (sender, args) => searchPlaceholder.Visible = false;
        searchBox.LostFocus += (sender, args) => searchPlaceholder.Visible = searchBox.Text.Length == 0;
        searchBox.KeyDown += SearchBoxKeyDown;
        searchPlaceholder.Click += (sender, args) => searchBox.Focus();
        searchGlyph.Click += (sender, args) => searchBox.Focus();
        searchPanel.Click += (sender, args) => searchBox.Focus();
        searchPanel.Controls.Add(searchPlaceholder);
        searchPanel.Controls.Add(searchBox);

        refreshButton = CreateIconButton("\uE72C", "refreshButton", "Refresh", "surface");
        refreshButton.Click += (sender, args) => Reload();
        settingsButton = CreateIconButton("\uE713", "settingsButton", "Settings", "surface");
        settingsButton.Click += (sender, args) => EditSettings();
        maximizeButton = CreateIconButton("\uE922", "maximizeButton", "Maximize or restore", "surface");
        maximizeButton.Click += (sender, args) => ToggleMaximize();
        closeButton = CreateIconButton("\uE711", "closeButton", "Close", "danger");
        closeButton.Click += (sender, args) => Close();

        header.Controls.Add(titleLabel);
        header.Controls.Add(subtitleLabel);
        header.Controls.Add(statsLabel);
        header.Controls.Add(searchGlyph);
        header.Controls.Add(searchPanel);
        header.Controls.Add(refreshButton);
        header.Controls.Add(settingsButton);
        header.Controls.Add(maximizeButton);
        header.Controls.Add(closeButton);

        keyboardTab = CreateTabButton("▦  &Keyboard", "keyboardTab", "112");
        keyboardTab.Location = new Point(24, 10);
        keyboardTab.Click += (sender, args) => SwitchMode("Keyboard");
        keybindsTab = CreateTabButton("⌨  &Keybinds", "keybindsTab", "112");
        keybindsTab.Location = new Point(144, 10);
        keybindsTab.Click += (sender, args) => SwitchMode("Keybinds");
        gesturesTab = CreateTabButton("☝  &Gestures", "gesturesTab", "108");
        gesturesTab.Location = new Point(264, 10);
        gesturesTab.Click += (sender, args) => SwitchMode("Gestures");
        customTab = CreateTabButton("☆  &Custom", "customTab", "96");
        customTab.Location = new Point(380, 10);
        customTab.Click += (sender, args) => SwitchMode("Custom");

        addCustomButton = CreateTabButton("✚  Add", "addCustomButton", "84");
        addCustomButton.Visible = false;
        addCustomButton.Click += (sender, args) => AddCustom();
        editCustomButton = CreateTabButton("✎  Edit", "editCustomButton", "68");
        editCustomButton.Visible = false;
        editCustomButton.Enabled = false;
        editCustomButton.Click += (sender, args) => EditCustom();
        deleteCustomButton = CreateTabButton("✕  Delete", "deleteCustomButton", "76");
        deleteCustomButton.Visible = false;
        deleteCustomButton.Enabled = false;
        deleteCustomButton.Click += (sender, args) => DeleteCustom();
        sourceLabel = new Label
        {
            Name = "sourceLabel",
            Location = new Point(590, 17),
            Size = new Size(322, 22),
            Font = SubtitleFont,
            ForeColor = Theme.Dim,
            TextAlign = ContentAlignment.MiddleRight,
            BackColor = Color.Transparent,
            Tag = "dim"
        };

        tabBar.Controls.Add(keyboardTab);
        tabBar.Controls.Add(keybindsTab);
        tabBar.Controls.Add(gesturesTab);
        tabBar.Controls.Add(customTab);
        tabBar.Controls.Add(addCustomButton);
        tabBar.Controls.Add(editCustomButton);
        tabBar.Controls.Add(deleteCustomButton);
        tabBar.Controls.Add(sourceLabel);

        bindingView = new BindingView { Dock = DockStyle.Fill };
        bindingView.SelectionChanged += (sender, args) => UpdateStatus();
        bindingView.EntryActivated += (sender, args) => ActivateSelected();
        keyboardView = new KeyboardView { Dock = DockStyle.Fill };
        keyboardView.SelectionChanged += (sender, args) =>
        {
            if (currentMode == "Keyboard")
                UpdateStatus();
        };
        contentPanel.Controls.Add(keyboardView);
        contentPanel.Controls.Add(bindingView);

        statusLabel = new Label
        {
            Name = "statusLabel",
            Location = new Point(12, 7),
            Size = new Size(590, 18),
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = Theme.Muted,
            AutoEllipsis = true,
            BackColor = Color.Transparent,
            Tag = "muted"
        };
        readOnlyLabel = new Label
        {
            Name = "readOnlyLabel",
            Text = "Read-only configs · custom entries stored separately",
            Location = new Point(610, 7),
            Size = new Size(318, 18),
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = Theme.Dim,
            TextAlign = ContentAlignment.MiddleRight,
            BackColor = Color.Transparent,
            Tag = "dim"
        };
        statusBar.Controls.Add(statusLabel);
        statusBar.Controls.Add(readOnlyLabel);

        Controls.Add(contentPanel);
        Controls.Add(tabBar);
        Controls.Add(header);
        Controls.Add(statusBar);

        MouseDown += DragWindow;
        header.MouseDown += DragWindow;
        titleLabel.MouseDown += DragWindow;
        subtitleLabel.MouseDown += DragWindow;
        statsLabel.MouseDown += DragWindow;
        header.MouseDoubleClick += (sender, args) => ToggleMaximize();
        titleLabel.MouseDoubleClick += (sender, args) => ToggleMaximize();
        subtitleLabel.MouseDoubleClick += (sender, args) => ToggleMaximize();
        statsLabel.MouseDoubleClick += (sender, args) => ToggleMaximize();
        Resize += (sender, args) => LayoutChrome();
        KeyDown += (sender, args) =>
        {
            if (args.KeyCode == Keys.Escape)
            {
                if (searchBox.Text.Length > 0)
                    searchBox.Clear();
                else if (fullscreen)
                    ToggleFullscreen();
                else
                    Close();
                args.Handled = true;
                args.SuppressKeyPress = true;
            }
            else if (args.KeyCode == Keys.F11)
            {
                ToggleFullscreen();
                args.Handled = true;
            }
            else if (args.Control && (args.KeyCode == Keys.F || args.KeyCode == Keys.K))
            {
                FocusSearch();
                args.Handled = true;
                args.SuppressKeyPress = true;
            }
            else if (args.KeyCode == Keys.OemQuestion && !searchBox.Focused)
            {
                FocusSearch();
                args.Handled = true;
                args.SuppressKeyPress = true;
            }
        };

        Theme.Changed += ThemeChanged;
        Reload();
        SetMode("Keyboard");
        LayoutChrome();
        Shown += (sender, args) => LayoutChrome();
        keyboardView.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Theme.Changed -= ThemeChanged;
        base.Dispose(disposing);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Program.ActivateMessage)
        {
            Activate();
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            if (fullscreen)
                TopMost = true;
        }
        else if (m.Msg == WmDwmColorizationColorChanged || m.Msg == WmSettingChange)
        {
            Theme.Refresh();
        }
        else if (m.Msg == WmNcHitTest && !fullscreen && WindowState != FormWindowState.Maximized)
        {
            var screenX = (short)((long)m.LParam & 0xFFFF);
            var screenY = (short)((long)m.LParam >> 16);
            var point = PointToClient(new Point(screenX, screenY));
            const int edge = 8;
            const int htLeft = 10;
            const int htRight = 11;
            const int htTop = 12;
            const int htTopLeft = 13;
            const int htTopRight = 14;
            const int htBottom = 15;
            const int htBottomLeft = 16;
            const int htBottomRight = 17;
            var left = point.X <= edge;
            var right = point.X >= ClientSize.Width - edge - 1;
            var top = point.Y <= edge;
            var bottom = point.Y >= ClientSize.Height - edge - 1;
            int result;
            if (top && left)
                result = htTopLeft;
            else if (top && right)
                result = htTopRight;
            else if (bottom && left)
                result = htBottomLeft;
            else if (bottom && right)
                result = htBottomRight;
            else if (left)
                result = htLeft;
            else if (right)
                result = htRight;
            else if (top)
                result = htTop;
            else if (bottom)
                result = htBottom;
            else
            {
                base.WndProc(ref m);
                return;
            }
            m.Result = (IntPtr)result;
            return;
        }
        base.WndProc(ref m);
    }

    private void Reload()
    {
        try
        {
            settings = SettingsStore.Load(appDirectory);
            var themePath = string.IsNullOrWhiteSpace(settings.Theme)
                ? null
                : ConfigRepository.ResolvePath(settings.Theme, appDirectory, true);
            Theme.Initialize(themePath);
            ApplyTheme();

            customPath = ConfigRepository.ResolvePath(settings.CustomBindings, appDirectory, true);
            customBindings = CustomStore.Load(customPath);
            customEntries = customBindings.Select(ConfigRepository.FromCustom).ToList();

            var data = ConfigRepository.Load(settings, appDirectory);
            keybinds = data.Keybinds;
            gestures = data.Gestures;
            workspaces = data.Workspaces;
            warnings = data.Warnings;
            if (!string.IsNullOrEmpty(Theme.Error))
                warnings.Add(Theme.Error);

            subtitleLabel.Text = string.Format(
                "{0} · {1} · {2}",
                Path.GetFileName(settings.WhkdConfig),
                Path.GetFileName(settings.KomorebiConfig),
                Path.GetFileName(settings.GesturesScript));
            statsLabel.Text = string.Format(
                "{0} keybinds · {1} gestures · {2} workspaces",
                keybinds.Count,
                gestures.Count,
                workspaces.Count);
            keyboardView.SetBindings((keybinds ?? new List<BindingEntry>()).Concat(customEntries ?? new List<BindingEntry>()));
            SetMode(currentMode);
        }
        catch (Exception error)
        {
            statusLabel.Text = error.Message;
        }
    }

    private void SetMode(string mode)
    {
        currentMode = mode;
        searchPanel.Visible = true;
        searchGlyph.Visible = true;
        addCustomButton.Visible = mode == "Custom";
        editCustomButton.Visible = mode == "Custom";
        deleteCustomButton.Visible = mode == "Custom";
        sourceLabel.Visible = mode != "Custom";
        UpdateTabColors();
        ApplyFilter();
        LayoutChrome();
        FocusPrimaryInput();
    }

    private void SwitchMode(string mode)
    {
        if (searchBox.Text.Length > 0)
            searchBox.Clear();
        SetMode(mode);
    }

    private void ApplyFilter()
    {
        if (bindingView == null || keyboardView == null)
            return;

        var query = searchBox == null ? string.Empty : searchBox.Text.Trim();
        var searchActive = query.Length > 0;
        if (currentMode == "Keyboard" && !searchActive)
        {
            keyboardView.Visible = true;
            bindingView.Visible = false;
            keyboardView.BringToFront();
            if (searchBox != null && searchBox.Focused)
                keyboardView.Focus();
            UpdateStatus();
            return;
        }

        IEnumerable<BindingEntry> source;
        if (currentMode == "Keyboard")
            source = (keybinds ?? new List<BindingEntry>())
                .Concat(gestures ?? new List<BindingEntry>())
                .Concat(customEntries ?? new List<BindingEntry>());
        else if (currentMode == "Gestures")
            source = gestures ?? new List<BindingEntry>();
        else if (currentMode == "Custom")
            source = customEntries ?? new List<BindingEntry>();
        else
            source = keybinds ?? new List<BindingEntry>();

        var hits = FuzzySearch.Rank(source, query);
        var filtered = hits.Select(hit => hit.Entry).ToList();
        keyboardView.Visible = false;
        bindingView.Visible = true;
        bindingView.BringToFront();
        bindingView.SetEntries(filtered, hits, searchActive);
        UpdateStatus();
    }

    private void FocusSearch()
    {
        if (searchPanel == null || searchBox == null)
            return;
        searchPanel.Visible = true;
        searchGlyph.Visible = true;
        searchBox.Focus();
        searchBox.SelectAll();
    }

    private void FocusPrimaryInput()
    {
        if (searchBox == null)
            return;
        if (currentMode == "Keyboard" && searchBox.Text.Trim().Length == 0)
            keyboardView.Focus();
        else
            searchBox.Focus();
    }

    private void UpdateStatus()
    {
        if (statusLabel == null)
            return;
        var query = searchBox == null ? string.Empty : searchBox.Text.Trim();
        if (query.Length > 0)
        {
            var count = bindingView.Entries.Count;
            statusLabel.Text = string.Format(
                "{0} match{1} · fuzzy search",
                count,
                count == 1 ? string.Empty : "es");
            editCustomButton.Enabled = currentMode == "Custom" && bindingView.SelectedEntry != null;
            deleteCustomButton.Enabled = currentMode == "Custom" && bindingView.SelectedEntry != null;
            return;
        }
        if (currentMode == "Keyboard")
        {
            var selected = keyboardView.SelectedEntry;
            statusLabel.Text = selected == null
                ? (string.IsNullOrEmpty(keyboardView.SelectedKeyId)
                    ? string.Format("{0} keybinds · select a layer and click a key", (keybinds ?? new List<BindingEntry>()).Count)
                    : string.Format("No shortcut · {0}", keyboardView.SelectedKeyId))
                : string.Format("{0} · {1} · {2}", selected.Input, selected.Action, selected.Category);
            editCustomButton.Enabled = false;
            deleteCustomButton.Enabled = false;
            return;
        }
        if (warnings != null && warnings.Count > 0)
            statusLabel.Text = string.Join(" | ", warnings);
        else
            statusLabel.Text = string.Format("Showing {0} {1}", (bindingView.Entries ?? new List<BindingEntry>()).Count, currentMode.ToLowerInvariant());
        editCustomButton.Enabled = currentMode == "Custom" && bindingView.SelectedEntry != null;
        deleteCustomButton.Enabled = currentMode == "Custom" && bindingView.SelectedEntry != null;
    }

    private void SearchBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (bindingView == null || !bindingView.Visible || bindingView.Entries.Count == 0)
            return;

        var selected = bindingView.SelectedIndex;
        var count = bindingView.Entries.Count;
        if (e.KeyCode == Keys.Down)
            bindingView.SelectedIndex = selected < 0 ? 0 : selected + 1;
        else if (e.KeyCode == Keys.Up)
            bindingView.SelectedIndex = selected <= 0 ? 0 : selected - 1;
        else if (e.KeyCode == Keys.PageDown)
            bindingView.SelectedIndex = Math.Min(count - 1, (selected < 0 ? 0 : selected) + 10);
        else if (e.KeyCode == Keys.PageUp)
            bindingView.SelectedIndex = Math.Max(0, (selected < 0 ? 0 : selected) - 10);
        else if (e.KeyCode == Keys.Enter)
            ActivateSelected();
        else
            return;

        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private void ActivateSelected()
    {
        var entry = bindingView == null ? null : bindingView.SelectedEntry;
        if (entry == null)
            return;
        if (currentMode == "Custom" && entry.Custom != null)
        {
            EditCustom();
            return;
        }
        if (string.IsNullOrEmpty(entry.Input))
            return;
        try
        {
            Clipboard.SetText(entry.Input);
            statusLabel.Text = "Copied " + entry.Input;
        }
        catch (Exception error)
        {
            statusLabel.Text = error.Message;
        }
    }

    private void EditSettings()
    {
        HelperSettings edited;
        using (var dialog = new SettingsForm(settings))
        {
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            edited = dialog.GetSettings();
        }
        SettingsStore.Save(appDirectory, edited);
        Reload();
    }

    private void AddCustom()
    {
        using (var dialog = new CustomBindingForm(null))
        {
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            customBindings.Add(dialog.Binding);
        }
        CustomStore.Save(customPath, customBindings);
        Reload();
        SetMode("Custom");
    }

    private void EditCustom()
    {
        var entry = bindingView.SelectedEntry;
        if (entry == null || entry.Custom == null)
            return;

        var index = customBindings.IndexOf(entry.Custom);
        if (index < 0)
            return;
        using (var dialog = new CustomBindingForm(entry.Custom))
        {
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            customBindings[index] = dialog.Binding;
        }
        CustomStore.Save(customPath, customBindings);
        Reload();
        SetMode("Custom");
    }

    private void DeleteCustom()
    {
        var entry = bindingView.SelectedEntry;
        if (entry == null || entry.Custom == null)
            return;
        var answer = MessageBox.Show(
            this,
            "Delete this custom entry?",
            "Custom keybind",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
            return;

        customBindings.Remove(entry.Custom);
        CustomStore.Save(customPath, customBindings);
        Reload();
        SetMode("Custom");
    }

    private void LayoutChrome()
    {
        if (header == null || tabBar == null || statusBar == null)
            return;
        SetRoundedRegion();
        maximizeButton.Text = fullscreen || WindowState == FormWindowState.Maximized ? "\uE923" : "\uE922";
        LayoutHeader();
        LayoutTabs();
        LayoutStatus();
    }

    private void LayoutHeader()
    {
        var right = header.Width - 24;
        closeButton.Location = new Point(right - 40, 22);
        maximizeButton.Location = new Point(right - 86, 22);
        settingsButton.Location = new Point(right - 132, 22);
        refreshButton.Location = new Point(right - 178, 22);

        var searchWidth = header.Width < 900 ? 220 : 300;
        searchPanel.Size = new Size(searchWidth, 32);
        searchPanel.Location = new Point(refreshButton.Left - searchWidth - 12, 22);
        searchGlyph.Location = new Point(searchPanel.Left - 28, 22);
        searchBox.Width = searchWidth - 20;
        searchPlaceholder.Width = searchWidth - 24;
        titleLabel.Width = Math.Max(120, searchGlyph.Left - titleLabel.Left - 14);
        subtitleLabel.Width = Math.Max(120, titleLabel.Right - subtitleLabel.Left);
        statsLabel.Visible = header.Width >= 980;
        statsLabel.Location = new Point(Math.Max(300, titleLabel.Left + 250), 57);
        statsLabel.Width = Math.Max(100, searchGlyph.Left - statsLabel.Left - 12);
        statsLabel.BringToFront();
        searchGlyph.BringToFront();
        searchPanel.BringToFront();
    }

    private void LayoutTabs()
    {
        var right = tabBar.Width - 24;
        deleteCustomButton.Location = new Point(right - 76, 10);
        editCustomButton.Location = new Point(right - 150, 10);
        addCustomButton.Location = new Point(right - 242, 10);
        sourceLabel.Width = Math.Max(120, right - keyboardTab.Right - 20);
        sourceLabel.Location = new Point(right - sourceLabel.Width, 17);
        if (tabBar.Width < 900)
            sourceLabel.Visible = false;
        else
            sourceLabel.Visible = currentMode != "Custom";
    }

    private void LayoutStatus()
    {
        readOnlyLabel.Visible = statusBar.Width >= 850;
        readOnlyLabel.Width = 318;
        readOnlyLabel.Location = new Point(statusBar.Width - 330, 7);
        statusLabel.Width = Math.Max(120, statusBar.Width - (readOnlyLabel.Visible ? 350 : 28));
    }

    private void UpdateTabColors()
    {
        keyboardTab.BackColor = currentMode == "Keyboard" ? Theme.Selected : Theme.Surface;
        keybindsTab.BackColor = currentMode == "Keybinds" ? Theme.Selected : Theme.Surface;
        gesturesTab.BackColor = currentMode == "Gestures" ? Theme.Selected : Theme.Surface;
        customTab.BackColor = currentMode == "Custom" ? Theme.Selected : Theme.Surface;
        keyboardTab.ForeColor = currentMode == "Keyboard" ? Theme.Text : Theme.Muted;
        keybindsTab.ForeColor = currentMode == "Keybinds" ? Theme.Text : Theme.Muted;
        gesturesTab.ForeColor = currentMode == "Gestures" ? Theme.Text : Theme.Muted;
        customTab.ForeColor = currentMode == "Custom" ? Theme.Text : Theme.Muted;
    }

    private void ThemeChanged(object sender, EventArgs args)
    {
        if (InvokeRequired)
        {
            BeginInvoke(new Action(ApplyTheme));
            return;
        }
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        if (IsDisposed || Disposing)
            return;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Theme.Apply(this);
        if (sourceLabel != null)
        {
            sourceLabel.Text = string.IsNullOrEmpty(Theme.CustomName)
                ? "whkdrc · komorebi.json · gestures.ps1"
                : Theme.CustomName + " · whkdrc · komorebi.json · gestures.ps1";
        }
        UpdateTabColors();
        Invalidate(true);
    }

    private void ToggleMaximize()
    {
        if (fullscreen)
        {
            ToggleFullscreen();
            return;
        }
        WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        LayoutChrome();
    }

    private void ToggleFullscreen()
    {
        if (fullscreen)
        {
            fullscreen = false;
            TopMost = false;
            Bounds = restoreBounds;
            WindowState = restoreState;
        }
        else
        {
            restoreBounds = Bounds;
            restoreState = WindowState;
            fullscreen = true;
            TopMost = true;
            WindowState = FormWindowState.Normal;
            Bounds = Screen.FromHandle(Handle).Bounds;
        }
        LayoutChrome();
    }

    private void SetRoundedRegion()
    {
        if (fullscreen || WindowState == FormWindowState.Maximized)
        {
            if (Region != null)
            {
                Region.Dispose();
                Region = null;
            }
            return;
        }

        var diameter = Radius * 2;
        var path = new GraphicsPath();
        path.AddArc(0, 0, diameter, diameter, 180, 90);
        path.AddArc(ClientSize.Width - diameter - 1, 0, diameter, diameter, 270, 90);
        path.AddArc(ClientSize.Width - diameter - 1, ClientSize.Height - diameter - 1, diameter, diameter, 0, 90);
        path.AddArc(0, ClientSize.Height - diameter - 1, diameter, diameter, 90, 90);
        path.CloseFigure();
        var roundedRegion = new Region(path);
        if (Region != null)
            Region.Dispose();
        Region = roundedRegion;
        path.Dispose();
    }

    private void DragWindow(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || fullscreen)
            return;
        ReleaseCapture();
        SendMessage(Handle, WmNcLButtonDown, new IntPtr(HtCaption), IntPtr.Zero);
    }

    private static Button CreateIconButton(string glyph, string name, string accessibleName, string role)
    {
        var button = new Button
        {
            Text = glyph,
            Name = name,
            AccessibleName = accessibleName,
            Size = new Size(40, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Surface,
            ForeColor = Theme.Muted,
            Font = new Font("Segoe MDL2 Assets", 12F, FontStyle.Regular, GraphicsUnit.Point),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Tag = role
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Theme.Hover;
        button.FlatAppearance.MouseDownBackColor = Theme.Selected;
        return button;
    }

    private static Button CreateTabButton(string text, string name, string width)
    {
        var button = new Button
        {
            Text = text,
            Name = name,
            AccessibleName = name,
            Size = new Size(int.Parse(width), 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Surface,
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Tag = "surface"
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Theme.Hover;
        button.FlatAppearance.MouseDownBackColor = Theme.Selected;
        return button;
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);
}

internal sealed class SettingsForm : Form
{
    private readonly TextBox whkdBox;
    private readonly TextBox komorebiBox;
    private readonly TextBox gesturesBox;
    private readonly TextBox customBox;
    private readonly TextBox themeBox;

    public SettingsForm(HelperSettings settings)
    {
        Text = "Keybinds settings";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(620, 450);
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9F);

        Controls.Add(new Label
        {
            Text = "Source paths and theme",
            Location = new Point(24, 20),
            Size = new Size(360, 28),
            Font = new Font("Segoe UI Semibold", 16F),
            ForeColor = Theme.Text,
            Tag = "text"
        });
        Controls.Add(new Label
        {
            Text = "Use %USERPROFILE% or absolute paths. Leave Theme empty for the Windows light/dark theme and accent color. A custom JSON may contain flat colors or dark/light variants.",
            Location = new Point(24, 54),
            Size = new Size(570, 38),
            Font = new Font("Segoe UI", 9F),
            ForeColor = Theme.Muted,
            Tag = "muted"
        });

        whkdBox = AddPathRow("whkdrc", settings.WhkdConfig, 102);
        komorebiBox = AddPathRow("komorebi.json", settings.KomorebiConfig, 156);
        gesturesBox = AddPathRow("gestures.ps1", settings.GesturesScript, 210);
        customBox = AddPathRow("custom JSON", settings.CustomBindings, 264);
        themeBox = AddPathRow("Theme JSON", settings.Theme, 318);

        var saveButton = CreateDialogButton("&Save", true);
        saveButton.Location = new Point(410, 394);
        saveButton.DialogResult = DialogResult.OK;
        var cancelButton = CreateDialogButton("&Cancel", false);
        cancelButton.Location = new Point(514, 394);
        cancelButton.DialogResult = DialogResult.Cancel;
        Controls.Add(saveButton);
        Controls.Add(cancelButton);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
        ActiveControl = whkdBox;
        Theme.Changed += ThemeChanged;
        Theme.Apply(this);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Theme.Changed -= ThemeChanged;
        base.OnFormClosed(e);
    }

    public HelperSettings GetSettings()
    {
        return new HelperSettings
        {
            WhkdConfig = whkdBox.Text,
            KomorebiConfig = komorebiBox.Text,
            GesturesScript = gesturesBox.Text,
            CustomBindings = customBox.Text,
            Theme = themeBox.Text
        };
    }

    private TextBox AddPathRow(string label, string value, int y)
    {
        Controls.Add(new Label
        {
            Text = label,
            Location = new Point(24, y + 5),
            Size = new Size(120, 20),
            ForeColor = Theme.Muted,
            Tag = "muted"
        });
        var box = new TextBox
        {
            Name = label,
            AccessibleName = label + " path",
            Text = value,
            Location = new Point(150, y),
            Size = new Size(344, 30),
            BackColor = Theme.Input,
            BorderStyle = BorderStyle.FixedSingle,
            ForeColor = Theme.Text,
            Font = new Font("Segoe UI", 9F),
            Tag = "input"
        };
        var browse = CreateDialogButton("&Browse", false);
        browse.Location = new Point(506, y - 1);
        browse.Size = new Size(88, 32);
        browse.Click += (sender, args) =>
        {
            using (var dialog = new OpenFileDialog { Filter = "Config and theme files|*.*", CheckFileExists = false })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    box.Text = dialog.FileName;
            }
        };
        Controls.Add(box);
        Controls.Add(browse);
        return box;
    }

    private void ThemeChanged(object sender, EventArgs args)
    {
        if (InvokeRequired)
            BeginInvoke(new Action(() => Theme.Apply(this)));
        else
            Theme.Apply(this);
    }

    private static Button CreateDialogButton(string text, bool accent)
    {
        var button = new Button
        {
            Text = text,
            Size = new Size(96, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = accent ? Theme.Accent : Theme.Surface,
            ForeColor = accent ? Theme.OnAccent : Theme.Text,
            Font = new Font("Segoe UI Semibold", 9F),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand,
            Tag = accent ? "accent" : "surface"
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = accent ? Theme.AccentHover : Theme.Hover;
        return button;
    }
}

internal sealed class CustomBindingForm : Form
{
    private readonly TextBox inputBox;
    private readonly TextBox actionBox;
    private readonly TextBox descriptionBox;

    public CustomBindingForm(CustomBinding binding)
    {
        Text = binding == null ? "Add custom keybind" : "Edit custom keybind";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(520, 380);
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9F);

        Controls.Add(new Label
        {
            Text = binding == null ? "Custom entry" : "Edit entry",
            Location = new Point(24, 20),
            Size = new Size(300, 28),
            Font = new Font("Segoe UI Semibold", 16F),
            ForeColor = Theme.Text,
            Tag = "text"
        });
        Controls.Add(new Label
        {
            Text = "Stored in custom-bindings.json. The Komorebi and whkd configs are never modified.",
            Location = new Point(24, 54),
            Size = new Size(472, 30),
            Font = new Font("Segoe UI", 9F),
            ForeColor = Theme.Muted,
            Tag = "muted"
        });

        inputBox = AddField("Input", binding == null ? string.Empty : binding.Input, 100, false);
        actionBox = AddField("Action", binding == null ? string.Empty : binding.Action, 168, false);
        descriptionBox = AddField("Description", binding == null ? string.Empty : binding.Description, 236, true);

        var saveButton = CreateDialogButton("&Save", true);
        saveButton.Location = new Point(310, 326);
        saveButton.Click += (sender, args) => Save();
        var cancelButton = CreateDialogButton("&Cancel", false);
        cancelButton.Location = new Point(414, 326);
        cancelButton.DialogResult = DialogResult.Cancel;
        Controls.Add(saveButton);
        Controls.Add(cancelButton);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
        ActiveControl = inputBox;
        Theme.Changed += ThemeChanged;
        Theme.Apply(this);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Theme.Changed -= ThemeChanged;
        base.OnFormClosed(e);
    }

    public CustomBinding Binding { get; private set; }

    private TextBox AddField(string label, string value, int y, bool multiline)
    {
        Controls.Add(new Label
        {
            Text = label,
            Location = new Point(24, y),
            Size = new Size(472, 18),
            ForeColor = Theme.Muted,
            Tag = "muted"
        });
        var box = new TextBox
        {
            Name = label,
            AccessibleName = label,
            Text = value,
            Location = new Point(24, y + 24),
            Size = new Size(472, multiline ? 44 : 30),
            Multiline = multiline,
            BackColor = Theme.Input,
            BorderStyle = BorderStyle.FixedSingle,
            ForeColor = Theme.Text,
            Font = new Font("Segoe UI", 9.5F),
            Tag = "input"
        };
        Controls.Add(box);
        return box;
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(inputBox.Text) || string.IsNullOrWhiteSpace(actionBox.Text))
        {
            MessageBox.Show(this, "Input and Action are required.", "Custom keybind", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Binding = new CustomBinding
        {
            Input = inputBox.Text.Trim(),
            Action = actionBox.Text.Trim(),
            Description = descriptionBox.Text.Trim()
        };
        DialogResult = DialogResult.OK;
        Close();
    }

    private void ThemeChanged(object sender, EventArgs args)
    {
        if (InvokeRequired)
            BeginInvoke(new Action(() => Theme.Apply(this)));
        else
            Theme.Apply(this);
    }

    private static Button CreateDialogButton(string text, bool accent)
    {
        var button = new Button
        {
            Text = text,
            Size = new Size(96, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = accent ? Theme.Accent : Theme.Surface,
            ForeColor = accent ? Theme.OnAccent : Theme.Text,
            Font = new Font("Segoe UI Semibold", 9F),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand,
            Tag = accent ? "accent" : "surface"
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = accent ? Theme.AccentHover : Theme.Hover;
        return button;
    }
}
