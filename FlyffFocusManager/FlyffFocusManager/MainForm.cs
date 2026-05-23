using System.Diagnostics;
using System.Text;

namespace FlyffFocusManager;

public sealed class MainForm : Form
{
    private readonly AppConfig _config;
    private readonly ListBox _sessionList = new();
    private readonly TextBox _nameText = new();
    private readonly TextBox _profileText = new();
    private readonly TextBox _urlText = new();
    private readonly ComboBox _browserCombo = new();
    private readonly TextBox _customBrowserPathText = new();
    private readonly NumericUpDown _hoverDelay = new();
    private readonly CheckBox _enableHoverFocus = new();
    private readonly Label _boundLabel = new();
    private readonly Label _statusLabel = new();
    private readonly System.Windows.Forms.Timer _hoverTimer = new();
    private readonly System.Windows.Forms.Timer _bindTimer = new();

    private IntPtr _lastHoveredWindow = IntPtr.Zero;
    private DateTime _hoverStartedAt = DateTime.MinValue;
    private DateTime _lastFocusAttemptAt = DateTime.MinValue;
    private SessionDefinition? _pendingBindSession;
    private int _bindCountdownSeconds;

    public MainForm()
    {
        _config = ConfigStore.Load();

        Text = "Flyff Universe Session Focus Manager";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 1040;
        Height = 700;
        MinimumSize = new Size(960, 620);

        BuildUi();
        LoadConfigIntoUi();

        _hoverTimer.Interval = 50;
        _hoverTimer.Tick += HoverTimerOnTick;
        _hoverTimer.Start();

        _bindTimer.Interval = 1000;
        _bindTimer.Tick += BindTimerOnTick;

        FormClosing += (_, _) => SaveAllSettings();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(12)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        Controls.Add(root);

        var leftPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 7,
            ColumnCount = 1,
            Padding = new Padding(0, 0, 12, 0)
        };
        leftPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.Controls.Add(leftPanel, 0, 0);

        var title = new Label
        {
            Text = "Sessions",
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 8)
        };
        leftPanel.Controls.Add(title, 0, 0);

        _sessionList.Dock = DockStyle.Fill;
        _sessionList.SelectedIndexChanged += (_, _) => LoadSelectedSessionIntoDetails();
        leftPanel.Controls.Add(_sessionList, 0, 1);

        leftPanel.Controls.Add(MakeButton("Launch Selected", (_, _) => LaunchSelected()), 0, 2);
        leftPanel.Controls.Add(MakeButton("Bind Hovered Window in 3 sec", (_, _) => StartBindCountdown()), 0, 3);
        leftPanel.Controls.Add(MakeButton("Unbind Selected", (_, _) => UnbindSelected()), 0, 4);
        leftPanel.Controls.Add(MakeButton("Add Session", (_, _) => AddSession()), 0, 5);
        leftPanel.Controls.Add(MakeButton("Remove Session", (_, _) => RemoveSelectedSession()), 0, 6);

        var rightPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 9,
            ColumnCount = 2
        };
        rightPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        rightPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.Controls.Add(rightPanel, 1, 0);

        var header = new Label
        {
            Text = "Safe focus manager",
            Dock = DockStyle.Fill,
            Font = new Font(Font.FontFamily, 13, FontStyle.Bold),
            Padding = new Padding(0, 0, 0, 8)
        };
        rightPanel.Controls.Add(header, 0, 0);
        rightPanel.SetColumnSpan(header, 2);

        AddLabeledControl(rightPanel, 1, "Session name", _nameText);
        AddLabeledControl(rightPanel, 2, "Profile folder", _profileText);
        AddLabeledControl(rightPanel, 3, "Launch URL", _urlText);

        _browserCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _browserCombo.Items.AddRange(new object[] { "Chrome", "Edge" });
        AddLabeledControl(rightPanel, 4, "Browser", _browserCombo);
        AddLabeledControl(rightPanel, 5, "Custom browser path", _customBrowserPathText);

        _hoverDelay.Minimum = 100;
        _hoverDelay.Maximum = 2000;
        _hoverDelay.Increment = 50;
        AddLabeledControl(rightPanel, 6, "Hover delay, ms", _hoverDelay);

        _enableHoverFocus.Text = "Enable focus-follows-mouse for bound session windows only";
        _enableHoverFocus.Dock = DockStyle.Fill;
        _enableHoverFocus.CheckedChanged += (_, _) =>
        {
            _config.EnableHoverFocus = _enableHoverFocus.Checked;
            SaveAllSettings();
            SetStatus(_enableHoverFocus.Checked ? "Hover focus enabled." : "Hover focus disabled.");
        };
        rightPanel.Controls.Add(new Label(), 0, 7);
        rightPanel.Controls.Add(_enableHoverFocus, 1, 7);

        var instructions = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Text = BuildInstructionsText(),
            BackColor = SystemColors.Window,
            BorderStyle = BorderStyle.FixedSingle
        };
        rightPanel.Controls.Add(instructions, 0, 8);
        rightPanel.SetColumnSpan(instructions, 2);

        _boundLabel.Dock = DockStyle.Fill;
        _boundLabel.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(_boundLabel, 0, 1);

        var bottomPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1
        };
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        root.Controls.Add(bottomPanel, 1, 1);

        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        bottomPanel.Controls.Add(_statusLabel, 0, 0);
        bottomPanel.Controls.Add(MakeButton("Save", (_, _) => SaveAllSettings()), 1, 0);
        bottomPanel.Controls.Add(MakeButton("Open Profiles", (_, _) => OpenProfilesFolder()), 2, 0);
        bottomPanel.Controls.Add(MakeButton("Open Config", (_, _) => OpenConfigFolder()), 3, 0);

        rightPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        for (var i = 1; i <= 7; i++) rightPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
    }

    private static string BuildInstructionsText()
    {
        var builder = new StringBuilder();
        builder.AppendLine("How to use:");
        builder.AppendLine("1. Select a session, then click Launch Selected.");
        builder.AppendLine("2. Log in normally inside the real Chrome/Edge window. This app never sees your password, cookies, tokens, or page contents.");
        builder.AppendLine("3. Select the same session in this app, click Bind Hovered Window in 3 sec, then move your mouse over that browser window.");
        builder.AppendLine("4. Enable hover focus. When your pointer rests over a bound session window, this app activates that window only.");
        builder.AppendLine();
        builder.AppendLine("Safety rules intentionally enforced by this project:");
        builder.AppendLine("- No synthetic keypresses or mouse clicks.");
        builder.AppendLine("- No key broadcasting or key routing.");
        builder.AppendLine("- No embedded webview.");
        builder.AppendLine("- No JavaScript/CSS injection.");
        builder.AppendLine("- No memory, packet, cookie, token, or password access.");
        builder.AppendLine("- Only already-bound browser windows can be auto-focused.");
        return builder.ToString();
    }

    private static Button MakeButton(string text, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 3, 0, 3)
        };
        button.Click += click;
        return button;
    }

    private static void AddLabeledControl(TableLayoutPanel panel, int row, string label, Control control)
    {
        var labelControl = new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(0, 4, 0, 4);
        panel.Controls.Add(labelControl, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    private void LoadConfigIntoUi()
    {
        _browserCombo.SelectedItem = _config.Browser.Equals("Edge", StringComparison.OrdinalIgnoreCase) ? "Edge" : "Chrome";
        _customBrowserPathText.Text = _config.CustomBrowserPath;
        _hoverDelay.Value = _config.HoverDelayMs;
        _enableHoverFocus.Checked = _config.EnableHoverFocus;
        RefreshSessionList();
        if (_sessionList.Items.Count > 0) _sessionList.SelectedIndex = 0;
        SetStatus("Ready. Hover focus is off until enabled.");
    }

    private void RefreshSessionList()
    {
        var selectedIndex = _sessionList.SelectedIndex;
        _sessionList.Items.Clear();
        foreach (var session in _config.Sessions)
        {
            var boundText = session.IsBound && NativeMethods.IsWindow(session.BoundWindowHandle) ? "bound" : "not bound";
            _sessionList.Items.Add($"{session.Name}  [{boundText}]");
        }

        if (_sessionList.Items.Count == 0) return;
        _sessionList.SelectedIndex = Math.Clamp(selectedIndex, 0, _sessionList.Items.Count - 1);
    }

    private SessionDefinition? SelectedSession
    {
        get
        {
            var index = _sessionList.SelectedIndex;
            return index < 0 || index >= _config.Sessions.Count ? null : _config.Sessions[index];
        }
    }

    private void LoadSelectedSessionIntoDetails()
    {
        var session = SelectedSession;
        if (session is null)
        {
            _nameText.Text = "";
            _profileText.Text = "";
            _urlText.Text = "";
            _boundLabel.Text = "No session selected.";
            return;
        }

        _nameText.Text = session.Name;
        _profileText.Text = session.ProfileName;
        _urlText.Text = session.Url;
        UpdateBoundLabel(session);
    }

    private void ApplyDetailsToSelectedSession()
    {
        var session = SelectedSession;
        if (session is null) return;

        session.Name = string.IsNullOrWhiteSpace(_nameText.Text) ? session.Name : _nameText.Text.Trim();
        session.ProfileName = ConfigStore.SanitizeProfileName(string.IsNullOrWhiteSpace(_profileText.Text) ? session.Name : _profileText.Text);
        session.Url = string.IsNullOrWhiteSpace(_urlText.Text) ? "https://universe.flyff.com/play" : _urlText.Text.Trim();
        _profileText.Text = session.ProfileName;
    }

    private void SaveAllSettings()
    {
        ApplyDetailsToSelectedSession();
        _config.Browser = _browserCombo.SelectedItem?.ToString() ?? "Chrome";
        _config.CustomBrowserPath = _customBrowserPathText.Text.Trim();
        _config.HoverDelayMs = (int)_hoverDelay.Value;
        _config.EnableHoverFocus = _enableHoverFocus.Checked;
        ConfigStore.Save(_config);
        RefreshSessionList();
        SetStatus("Saved.");
    }

    private void LaunchSelected()
    {
        var session = SelectedSession;
        if (session is null) return;

        ApplyDetailsToSelectedSession();
        SaveAllSettings();

        try
        {
            BrowserLauncher.LaunchSession(session, _config);
            SetStatus($"Launched {session.Name}. Log in in the browser, then bind its window.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                "Could not launch the browser. Check Browser/Custom browser path settings.\n\n" + ex.Message,
                "Launch failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void StartBindCountdown()
    {
        var session = SelectedSession;
        if (session is null) return;

        ApplyDetailsToSelectedSession();
        _pendingBindSession = session;
        _bindCountdownSeconds = 3;
        SetStatus($"Move your mouse over the {session.Name} browser window. Binding in {_bindCountdownSeconds}...");
        _bindTimer.Start();
    }

    private void BindTimerOnTick(object? sender, EventArgs e)
    {
        if (_pendingBindSession is null)
        {
            _bindTimer.Stop();
            return;
        }

        _bindCountdownSeconds--;
        if (_bindCountdownSeconds > 0)
        {
            SetStatus($"Move your mouse over the {_pendingBindSession.Name} browser window. Binding in {_bindCountdownSeconds}...");
            return;
        }

        _bindTimer.Stop();
        var hwnd = NativeMethods.GetRootWindowUnderCursor();
        if (hwnd == IntPtr.Zero || hwnd == Handle || !NativeMethods.IsWindowVisible(hwnd))
        {
            SetStatus("No valid window found under the mouse. Try binding again.");
            _pendingBindSession = null;
            return;
        }

        _pendingBindSession.BoundWindowHandle = hwnd;
        _pendingBindSession.BoundWindowTitle = NativeMethods.GetWindowTitle(hwnd);
        UpdateBoundLabel(_pendingBindSession);
        RefreshSessionList();
        SetStatus($"Bound {_pendingBindSession.Name} to: {_pendingBindSession.BoundWindowTitle}");
        _pendingBindSession = null;
    }

    private void UnbindSelected()
    {
        var session = SelectedSession;
        if (session is null) return;

        session.BoundWindowHandle = IntPtr.Zero;
        session.BoundWindowTitle = "Not bound";
        RefreshSessionList();
        UpdateBoundLabel(session);
        SetStatus($"Unbound {session.Name}.");
    }

    private void AddSession()
    {
        ApplyDetailsToSelectedSession();
        var number = _config.Sessions.Count + 1;
        var session = new SessionDefinition
        {
            Name = "Session " + number,
            ProfileName = "Session_" + number,
            Url = "https://universe.flyff.com/play"
        };
        _config.Sessions.Add(session);
        SaveAllSettings();
        RefreshSessionList();
        _sessionList.SelectedIndex = _config.Sessions.Count - 1;
        SetStatus("Added a new session.");
    }

    private void RemoveSelectedSession()
    {
        var index = _sessionList.SelectedIndex;
        if (index < 0 || index >= _config.Sessions.Count) return;

        var session = _config.Sessions[index];
        var result = MessageBox.Show(
            this,
            $"Remove session '{session.Name}' from the manager? This does not delete the browser profile folder.",
            "Remove session",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (result != DialogResult.Yes) return;

        _config.Sessions.RemoveAt(index);
        SaveAllSettings();
        RefreshSessionList();
        if (_sessionList.Items.Count > 0) _sessionList.SelectedIndex = Math.Clamp(index, 0, _sessionList.Items.Count - 1);
        SetStatus("Removed session.");
    }

    private void HoverTimerOnTick(object? sender, EventArgs e)
    {
        if (!_enableHoverFocus.Checked) return;

        var hwnd = NativeMethods.GetRootWindowUnderCursor();
        if (hwnd == IntPtr.Zero || hwnd == Handle)
        {
            ResetHoverTracking();
            return;
        }

        var session = _config.Sessions.FirstOrDefault(s =>
            s.BoundWindowHandle == hwnd &&
            NativeMethods.IsWindow(s.BoundWindowHandle) &&
            NativeMethods.IsWindowVisible(s.BoundWindowHandle));

        if (session is null)
        {
            ResetHoverTracking();
            return;
        }

        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == hwnd)
        {
            ResetHoverTracking();
            return;
        }

        if (_lastHoveredWindow != hwnd)
        {
            _lastHoveredWindow = hwnd;
            _hoverStartedAt = DateTime.UtcNow;
            return;
        }

        var now = DateTime.UtcNow;
        if ((now - _hoverStartedAt).TotalMilliseconds < (int)_hoverDelay.Value) return;
        if ((now - _lastFocusAttemptAt).TotalMilliseconds < 250) return;

        _lastFocusAttemptAt = now;
        if (NativeMethods.TryFocusWindow(hwnd))
        {
            SetStatus($"Focused {session.Name}.");
            ResetHoverTracking();
        }
    }

    private void ResetHoverTracking()
    {
        _lastHoveredWindow = IntPtr.Zero;
        _hoverStartedAt = DateTime.MinValue;
    }

    private void UpdateBoundLabel(SessionDefinition session)
    {
        var title = session.IsBound && NativeMethods.IsWindow(session.BoundWindowHandle)
            ? NativeMethods.GetWindowTitle(session.BoundWindowHandle)
            : "Not bound";
        session.BoundWindowTitle = title;
        _boundLabel.Text = $"Selected: {session.Name} | Bound window: {title}";
    }

    private void OpenProfilesFolder()
    {
        Directory.CreateDirectory(ConfigStore.ProfilesDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = ConfigStore.ProfilesDirectory,
            UseShellExecute = true
        });
    }

    private void OpenConfigFolder()
    {
        Directory.CreateDirectory(ConfigStore.AppDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = ConfigStore.AppDirectory,
            UseShellExecute = true
        });
    }

    private void SetStatus(string message)
    {
        _statusLabel.Text = message;
    }
}
