using System.Drawing;

namespace PenLink;

public static class AppIcon
{
    private static Icon? _icon;

    /// <summary>The icon embedded in PenLink.exe (from penlink.ico).</summary>
    public static Icon Load() =>
        _icon ??= (Environment.ProcessPath is { } exe ? Icon.ExtractAssociatedIcon(exe) : null) ?? SystemIcons.Application;
}

/// <summary>Tray icon and app lifetime. The real UI is <see cref="MainWindow"/>.</summary>
public sealed class TrayApp : ApplicationContext
{
    private readonly AppController _app = new();
    private readonly MainWindow _window;
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _status = new() { Enabled = false };
    private readonly System.Windows.Forms.Timer _refresh = new() { Interval = 1000 };
    private bool _wasConnected;

    public TrayApp(bool startMinimized)
    {
        _window = new MainWindow(_app);

        var menu = new ContextMenuStrip();
        menu.Items.Add(_status);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Open PenLink", null, (_, _) => ShowWindow());
        menu.Items.Add("Setup guide", null, (_, _) => SetupGuide.Show(_window));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _icon = new NotifyIcon { Icon = AppIcon.Load(), Text = "PenLink", Visible = true, ContextMenuStrip = menu };
        _icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowWindow(); };

        _refresh.Tick += (_, _) => RefreshStatus();
        _refresh.Start();
        RefreshStatus();

        if (!_app.Settings.FirstRunDone || !startMinimized)
        {
            ShowWindow();
            if (!_app.Settings.FirstRunDone)
            {
                _app.Settings.FirstRunDone = true;
                _app.Settings.Save();
                SetupGuide.Show(_window);
            }
        }
        else
        {
            _icon.ShowBalloonTip(3000, "PenLink is running", "Open PenLink on your phone to start drawing.", ToolTipIcon.None);
        }
    }

    public void ShowWindowFromOutside() => ShowWindow();

    private void ShowWindow()
    {
        _window.Show();
        if (_window.WindowState == FormWindowState.Minimized) _window.WindowState = FormWindowState.Normal;
        _window.Activate();
    }

    private void RefreshStatus()
    {
        _status.Text = _app.Summary;
        var tip = "PenLink: " + _app.Summary;
        _icon.Text = tip.Length > 63 ? tip[..63] : tip;

        bool connected = _app.UsbConnected || _app.WifiConnected;
        if (connected && !_wasConnected && !_window.Visible)
            _icon.ShowBalloonTip(2000, "PenLink", _app.Summary, ToolTipIcon.None);
        _wasConnected = connected;
    }

    protected override void ExitThreadCore()
    {
        _refresh.Stop();
        _icon.Visible = false;
        _icon.Dispose();
        _window.AllowClose = true;
        _window.Close();
        _app.Dispose();
        base.ExitThreadCore();
    }
}
