using Microsoft.Win32;

namespace PenLink;

/// <summary>Owns the injector and the two links; the window and tray menu only talk to this.</summary>
public sealed class AppController : IDisposable
{
    public Settings Settings { get; } = Settings.Load();
    private readonly PenInjector _injector;
    private readonly PenSession _session;
    private byte[] _pairingKey;

    private TcpReceiver? _tcp;
    private AdbBridge? _adb;
    private UdpReceiver? _udp;

    public string? UsbError { get; private set; }
    public string? WifiError { get; private set; }

    public event Action? Changed;

    public AppController()
    {
        _injector = new PenInjector { PressureGamma = Settings.PressureGamma };
        _session = new PenSession(_injector);
        _pairingKey = Protocol.PairingKey(Settings.PairingCode);
        ApplyMonitor();
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

        if (Settings.UsbEnabled) StartUsb();
        if (Settings.WifiEnabled) StartWifi();
    }

    // ---- status ----

    public bool UsbConnected => _tcp?.Connected == true;
    public bool WifiConnected => _udp?.Connected == true;
    public string? WifiPeer => _udp?.Peer?.Address.ToString();
    public bool WifiWrongCode => _udp != null && !_udp.Connected && DateTime.UtcNow - _udp.LastAuthFailure < TimeSpan.FromSeconds(3);
    public AdbState? Adb => _adb?.State;
    public int PacketsPerSecond => _session.PacketsPerSecond;
    public float Pressure => _session.LastPressure;
    public PenInjector Injector => _injector;

    public string Summary =>
        UsbConnected ? "Connected over USB"
        : WifiConnected ? "Connected over Wi-Fi"
        : WifiWrongCode ? "A phone is using the wrong pairing code"
        : "Waiting for your phone";

    // ---- settings ----

    public void SetUsb(bool on)
    {
        Settings.UsbEnabled = on;
        Settings.Save();
        if (on) StartUsb(); else StopUsb();
        Changed?.Invoke();
    }

    public void SetWifi(bool on)
    {
        Settings.WifiEnabled = on;
        Settings.Save();
        if (on) StartWifi(); else StopWifi();
        Changed?.Invoke();
    }

    public void SetMonitor(string deviceName)
    {
        Settings.Monitor = deviceName;
        Settings.Save();
        ApplyMonitor();
        Changed?.Invoke();
    }

    public void SetPressureGamma(double gamma)
    {
        Settings.PressureGamma = _injector.PressureGamma = gamma;
        Settings.Save();
        Changed?.Invoke();
    }

    public void NewPairingCode()
    {
        Settings.NewPairingCode();
        Settings.Save();
        _pairingKey = Protocol.PairingKey(Settings.PairingCode);
        Log.Info("Pairing code changed");
        Changed?.Invoke();
    }

    public void AdbInstalled()
    {
        // Restart the bridge so it finds the new adb straight away.
        if (Settings.UsbEnabled) { StopUsb(); StartUsb(); }
        Changed?.Invoke();
    }

    // ---- links ----

    private float Aspect()
    {
        var b = Settings.TargetScreen().Bounds;
        return (float)b.Width / b.Height;
    }

    private void ApplyMonitor()
    {
        _injector.Target = Settings.TargetScreen().Bounds;
        var config = Protocol.EncodeConfig(Aspect()); // tell a connected phone the new shape
        _tcp?.Send(config);
        _udp?.Send(config);
    }

    private void OnDisplayChanged(object? sender, EventArgs e)
    {
        Log.Info("Display settings changed");
        ApplyMonitor();
        Changed?.Invoke();
    }

    private void StartUsb()
    {
        if (_tcp != null) return;
        try
        {
            var tcp = new TcpReceiver(_session, Aspect);
            tcp.Start();
            _tcp = tcp;
            _adb = new AdbBridge(() => tcp.Connected);
            _adb.Start();
            UsbError = null;
        }
        catch (Exception e)
        {
            UsbError = $"Port {Protocol.Port} is in use by another program.";
            Log.Error("USB listener failed", e);
        }
    }

    private void StopUsb()
    {
        _adb?.Dispose(); _adb = null;
        _tcp?.Dispose(); _tcp = null;
        UsbError = null;
    }

    private void StartWifi()
    {
        if (_udp != null) return;
        try
        {
            var udp = new UdpReceiver(_session, Aspect, () => _pairingKey);
            udp.Start();
            _udp = udp;
            WifiError = null;
        }
        catch (Exception e)
        {
            WifiError = $"Ports {Protocol.Port}/{Protocol.DiscoveryPort} are in use by another program.";
            Log.Error("Wi-Fi listener failed", e);
        }
    }

    private void StopWifi()
    {
        _udp?.Dispose(); _udp = null;
        WifiError = null;
    }

    public void Dispose()
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        StopUsb();
        StopWifi();
        _session.Dispose();
        _injector.Dispose();
    }
}
