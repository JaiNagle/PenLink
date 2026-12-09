using System.Diagnostics;
using System.Drawing;

namespace PenLink;

/// <summary>The settings and status window. Closing it hides it to the tray.</summary>
public sealed class MainWindow : Form
{
    private static readonly Color Accent = Color.FromArgb(0, 95, 184);
    private static readonly Color CardBack = Color.FromArgb(249, 249, 251);
    private static readonly Color Muted = Color.FromArgb(96, 96, 104);
    private static readonly Color Good = Color.FromArgb(15, 123, 15);
    private static readonly Color Warn = Color.FromArgb(157, 93, 0);

    private readonly AppController _app;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };

    private readonly Label _summary = new() { AutoSize = true };
    private readonly Label _dot = new() { AutoSize = true, Text = "●" };
    private readonly CheckBox _usb = new() { Text = "Connect over a USB cable", AutoSize = true };
    private readonly Label _usbDetail = Detail();
    private readonly Button _download = new() { Text = "Download USB tools", AutoSize = true, Visible = false };
    private readonly LinkLabel _terms = new() { Text = "Google's terms for these tools", AutoSize = true, Visible = false };
    private readonly CheckBox _wifi = new() { Text = "Connect over Wi-Fi", AutoSize = true };
    private readonly Label _code = new() { AutoSize = true };
    private readonly Label _wifiDetail = Detail();
    private readonly ComboBox _monitor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 460 };
    private readonly ComboBox _pressure = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 460 };
    private readonly CheckBox _startup = new() { Text = "Start PenLink when I sign in to Windows", AutoSize = true };
    private bool _loading;

    private static readonly (string Name, double Gamma)[] Curves =
        [("Soft (light touch draws dark)", 0.6), ("Linear", 1.0), ("Firm", 1.6), ("Very firm", 2.2)];

    public bool AllowClose { get; set; }

    public MainWindow(AppController app)
    {
        _app = app;
        Text = "PenLink";
        Icon = AppIcon.Load();
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(24, 16, 24, 20);

        var root = Column();
        root.Controls.Add(Header());
        root.Controls.Add(Card("USB cable  ·  best for drawing", Column(_usb, _usbDetail, Row(_download, _terms))));
        root.Controls.Add(Card("Wi-Fi", Column(_wifi, Row(Caption("Pairing code"), _code, LinkButton("New code", NewCode)), _wifiDetail)));
        root.Controls.Add(Card("Drawing", Column(
            Caption("Pad maps to"), _monitor,
            Caption("Pressure"), _pressure)));
        root.Controls.Add(Card("General", Column(
            _startup,
            Row(LinkButton("Setup guide", ShowGuide), LinkButton("Test the pen", TestPen), LinkButton("Open log folder", OpenLogs)))));
        root.Controls.Add(new Label
        {
            Text = $"PenLink {Application.ProductVersion.Split('+')[0]}  ·  Free software under the GNU GPL v3. No warranty.",
            ForeColor = Muted, AutoSize = true, Margin = new Padding(4, 8, 0, 0), Font = new Font(Font.FontFamily, 8.5f),
        });
        // A Form doesn't offset its children by its own Padding, so place the column explicitly;
        // AutoSize then adds the right and bottom padding.
        root.Location = new Point(Padding.Left, Padding.Top);
        Controls.Add(root);

        _code.Font = new Font("Segoe UI Semibold", 18f);
        _code.ForeColor = Accent;
        _code.Margin = new Padding(8, 0, 12, 0);

        _usb.CheckedChanged += (_, _) => { if (!_loading) _app.SetUsb(_usb.Checked); };
        _wifi.CheckedChanged += (_, _) => { if (!_loading) _app.SetWifi(_wifi.Checked); };
        _monitor.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading && _monitor.SelectedItem is MonitorItem m) _app.SetMonitor(m.Screen.DeviceName);
        };
        _pressure.Items.AddRange(Curves.Select(c => (object)c.Name).ToArray());
        _pressure.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading && _pressure.SelectedIndex >= 0) _app.SetPressureGamma(Curves[_pressure.SelectedIndex].Gamma);
        };
        _startup.CheckedChanged += (_, _) =>
        {
            if (_loading) return;
            try { Settings.StartWithWindows = _startup.Checked; }
            catch (Exception e) { Log.Error("Could not change startup setting", e); }
        };
        _download.Click += async (_, _) => await DownloadAdb();
        _terms.LinkClicked += (_, _) => Open(AdbBridge.PlatformToolsTermsUrl);

        _app.Changed += OnAppChanged;
        _timer.Tick += (_, _) => RefreshStatus();
        LoadValues();
    }

    // ---- layout helpers ----

    private static FlowLayoutPanel Column(params Control[] children)
    {
        var p = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        p.Controls.AddRange(children);
        return p;
    }

    private static FlowLayoutPanel Row(params Control[] children)
    {
        var p = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false, Margin = new Padding(0, 4, 0, 0) };
        foreach (var c in children) c.Anchor = AnchorStyles.Left;
        p.Controls.AddRange(children);
        return p;
    }

    private Control Header()
    {
        _dot.Font = new Font("Segoe UI", 14f);
        _dot.Margin = new Padding(0, 6, 4, 0);
        _summary.Font = new Font("Segoe UI Semibold", 15f);
        _summary.Margin = new Padding(0, 4, 0, 0);
        var row = Row(_dot, _summary);
        row.Margin = new Padding(0, 0, 0, 8);
        return row;
    }

    private const int CardWidth = 540;

    private static Control Card(string title, Control body)
    {
        var heading = new Label { Text = title, AutoSize = true, Font = new Font("Segoe UI Semibold", 10.5f), Margin = new Padding(0, 0, 0, 6) };
        // A FlowLayoutPanel (unlike a Panel) honours its own Padding, which gives the card its inner margin.
        var card = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            BackColor = CardBack, Padding = new Padding(18, 14, 18, 16),
            Margin = new Padding(0, 6, 0, 6), MinimumSize = new Size(CardWidth, 0),
        };
        card.Controls.Add(heading);
        card.Controls.Add(body);
        return card;
    }

    private static Label Detail() => new()
    {
        AutoSize = true, ForeColor = Muted, MaximumSize = new Size(470, 0), Margin = new Padding(22, 2, 0, 0),
    };

    private static Label Caption(string text) => new()
    {
        Text = text, AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 8, 0, 2),
    };

    private static LinkLabel LinkButton(string text, Action onClick)
    {
        var l = new LinkLabel { Text = text, AutoSize = true, Margin = new Padding(0, 6, 16, 0), LinkColor = Accent };
        l.LinkClicked += (_, _) => onClick();
        return l;
    }

    // ---- values ----

    private sealed record MonitorItem(Screen Screen, string Label)
    {
        public override string ToString() => Label;
    }

    private void LoadValues()
    {
        _loading = true;
        try
        {
            _usb.Checked = _app.Settings.UsbEnabled;
            _wifi.Checked = _app.Settings.WifiEnabled;
            _code.Text = _app.Settings.PairingCode.Insert(3, " ");

            _monitor.Items.Clear();
            var current = _app.Settings.TargetScreen();
            int n = 1;
            foreach (var s in Screen.AllScreens)
            {
                var item = new MonitorItem(s, $"Monitor {n++}  ({s.Bounds.Width} × {s.Bounds.Height}){(s.Primary ? ", main display" : "")}");
                _monitor.Items.Add(item);
                if (s.DeviceName == current.DeviceName) _monitor.SelectedItem = item;
            }

            int curve = Array.FindIndex(Curves, c => Math.Abs(c.Gamma - _app.Settings.PressureGamma) < 0.01);
            _pressure.SelectedIndex = curve >= 0 ? curve : 1;

            try { _startup.Checked = Settings.StartWithWindows; } catch (Exception) { }
        }
        finally { _loading = false; }
        RefreshStatus();
    }

    private void OnAppChanged()
    {
        if (IsHandleCreated) BeginInvoke(LoadValues);
    }

    private void RefreshStatus()
    {
        bool connected = _app.UsbConnected || _app.WifiConnected;
        _summary.Text = _app.Summary;
        _dot.ForeColor = connected ? Good : _app.WifiWrongCode ? Warn : Color.Silver;

        _usbDetail.Text = !_app.Settings.UsbEnabled ? "Off."
            : _app.UsbError ?? _app.Adb switch
            {
                AdbState.AdbMissing => "PenLink needs Google's Android USB tools (adb, about 7 MB) to talk to your phone over the cable.",
                AdbState.NoPhone => "Plug in your phone. USB debugging must be turned on (see the setup guide).",
                AdbState.Unauthorized => "Unlock your phone and tap Allow on the \"Allow USB debugging?\" prompt.",
                AdbState.SeveralPhones => "More than one Android device is plugged in. Unplug the others.",
                AdbState.WaitingForApp => "Phone found. Open PenLink on your phone.",
                AdbState.Connected => $"Connected · {_app.PacketsPerSecond} updates/s",
                AdbState.Error => "The USB tools reported an error. Try unplugging the phone and plugging it in again.",
                _ => "Starting…",
            };
        bool missing = _app.Settings.UsbEnabled && _app.Adb == AdbState.AdbMissing;
        _download.Visible = _terms.Visible = missing;

        _wifiDetail.Text = !_app.Settings.WifiEnabled ? "Off."
            : _app.WifiError
              ?? (_app.WifiConnected ? $"Connected to {_app.WifiPeer} · {_app.PacketsPerSecond} updates/s"
              : _app.WifiWrongCode ? "A phone tried to connect with a different code. Enter the code above in the phone app."
              : "On your phone, choose Wi-Fi and enter this code. The phone and PC must be on the same network."
                + AddressHint());
    }

    private string? _addresses;
    private DateTime _addressesAt;

    // "This PC's address" line, so people can type it on the phone if it can't find the PC.
    private string AddressHint()
    {
        if (_addresses == null || DateTime.UtcNow - _addressesAt > TimeSpan.FromSeconds(10))
        {
            _addresses = string.Join(" or ", LocalAddresses.Lan());
            _addressesAt = DateTime.UtcNow;
        }
        return _addresses.Length == 0 ? "" : $"\nIf the phone can't find this PC, enter its address in the phone's Settings: {_addresses}";
    }

    // ---- actions ----

    private void NewCode()
    {
        var answer = MessageBox.Show(this,
            "Make a new pairing code? Phones using the old code will need the new one.",
            "PenLink", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (answer == DialogResult.OK) _app.NewPairingCode();
    }

    private async Task DownloadAdb()
    {
        _download.Enabled = false;
        try
        {
            await AdbBridge.DownloadPlatformToolsAsync(new Progress<string>(s => _download.Text = s));
            _app.AdbInstalled();
        }
        catch (Exception e)
        {
            Log.Error("platform-tools download failed", e);
            MessageBox.Show(this, $"The download didn't work: {e.Message}\n\nCheck your internet connection and try again.",
                "PenLink", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _download.Text = "Download USB tools";
            _download.Enabled = true;
        }
    }

    private void TestPen()
    {
        MessageBox.Show(this,
            "After you click OK, the pen cursor will circle the middle of the chosen monitor for a second. It hovers only, so it won't click anything.",
            "Test the pen", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Task.Run(() => TestPatterns.Circle(_app.Injector, contact: false, delayMs: 300));
    }

    private void ShowGuide() => SetupGuide.Show(this);

    private static void OpenLogs()
    {
        Directory.CreateDirectory(Log.Folder);
        Open(Log.Folder);
    }

    private static void Open(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch (Exception e) { Log.Error($"Could not open {target}", e); }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) { RefreshStatus(); _timer.Start(); } else _timer.Stop();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!AllowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true; // keep running in the tray
            Hide();
            return;
        }
        _app.Changed -= OnAppChanged;
        base.OnFormClosing(e);
    }
}

public static class LocalAddresses
{
    /// <summary>
    /// IPv4 addresses of the PC's real network connections (those with a router), skipping
    /// VPNs, virtual machines and other virtual adapters, which a phone can't reach.
    /// </summary>
    public static List<string> Lan()
    {
        var result = new List<string>();
        try
        {
            foreach (var nif in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nif.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                if (nif.NetworkInterfaceType is not (System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211
                    or System.Net.NetworkInformation.NetworkInterfaceType.Ethernet
                    or System.Net.NetworkInformation.NetworkInterfaceType.GigabitEthernet)) continue;
                string desc = nif.Description;
                if (new[] { "Virtual", "VPN", "Tailscale", "WireGuard", "NordLynx", "TAP-", "Hyper-V", "VMware", "Loopback" }
                    .Any(w => desc.Contains(w, StringComparison.OrdinalIgnoreCase))) continue;
                var props = nif.GetIPProperties();
                if (!props.GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
                                                    && !g.Address.Equals(System.Net.IPAddress.Any))) continue;
                foreach (var a in props.UnicastAddresses)
                    if (a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        result.Add(a.Address.ToString());
            }
        }
        catch (System.Net.NetworkInformation.NetworkInformationException) { }
        return result;
    }
}

public static class SetupGuide
{
    public const string Text =
        "1. Install PenLink on your Android phone (a phone with a stylus, such as a Galaxy S Ultra, works best).\n\n" +
        "USB cable (lowest delay):\n" +
        "2. On the phone, turn on Developer options: Settings → About phone → Software information → tap \"Build number\" 7 times.\n" +
        "3. Turn on Settings → Developer options → USB debugging.\n" +
        "4. Plug the phone into this PC and tap Allow on the phone.\n" +
        "5. Open PenLink on the phone and choose USB.\n\n" +
        "Wi-Fi:\n" +
        "2. Make sure the phone and PC are on the same network.\n" +
        "3. Open PenLink on the phone, choose Wi-Fi and enter the pairing code shown in this window.\n" +
        "4. If Windows asks whether PenLink may use the network, allow it. If the phone asks to find \"Nearby devices\", allow that too.\n" +
        "If the phone keeps searching: enter this PC's address (shown in the Wi-Fi section of this window) in the phone app under Settings → PC address. " +
        "VPN apps (NordVPN, etc.) and guest or public Wi-Fi can also stop devices seeing each other. Turn on the VPN's \"allow local network\" option, or use USB.\n\n" +
        "In your drawing app, use Windows Ink for the pen (in Krita: Settings → Configure Krita → Tablet settings → Windows 8+ Pointer Input).";

    public static void Show(IWin32Window owner) =>
        MessageBox.Show(owner, Text, "PenLink setup guide", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
