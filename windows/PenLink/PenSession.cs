using System.Diagnostics;

namespace PenLink;

/// <summary>
/// The one place where incoming messages from either transport meet the injector.
/// Keeps simple stats for the tray menu and lifts the pen if packets stop arriving.
/// </summary>
public sealed class PenSession : IDisposable
{
    private readonly PenInjector _injector;
    private readonly System.Threading.Timer _watchdog;
    private long _lastPacketTicks;
    private int _packetsThisSecond, _packetsPerSecond;
    private long _secondStart = Stopwatch.GetTimestamp();

    public string ActiveLink { get; set; } = "";
    public int PacketsPerSecond => _packetsPerSecond;
    public float LastPressure { get; private set; }

    public PenSession(PenInjector injector)
    {
        _injector = injector;
        _watchdog = new System.Threading.Timer(_ => CheckStale(), null, 250, 250);
    }

    /// <summary>Handles one message. Returns a reply to send back, or null.</summary>
    public byte[]? Handle(ReadOnlySpan<byte> msg, Func<ushort, bool>? acceptSeq = null)
    {
        if (msg.IsEmpty) return null;
        switch (msg[0])
        {
            case Protocol.TypePen when Protocol.TryParsePen(msg, out var s):
                if (acceptSeq != null && !acceptSeq(s.Seq)) return null;
                Touch();
                LastPressure = s.InContact ? s.Pressure : 0;
                _injector.Inject(s);
                return null;
            case Protocol.TypePing when msg.Length >= Protocol.PingSize:
                Touch();
                return Protocol.PongFor(msg);
            case Protocol.TypeHello when msg.Length >= Protocol.HelloSize:
                Touch();
                return null;
            default:
                return null;
        }
    }

    public void Disconnected()
    {
        _injector.Lift();
        ActiveLink = "";
    }

    private void Touch()
    {
        long now = Stopwatch.GetTimestamp();
        Interlocked.Exchange(ref _lastPacketTicks, now);
        Interlocked.Increment(ref _packetsThisSecond);
    }

    private void CheckStale()
    {
        long now = Stopwatch.GetTimestamp();
        if (Stopwatch.GetElapsedTime(Interlocked.Read(ref _secondStart), now).TotalSeconds >= 1)
        {
            _packetsPerSecond = Interlocked.Exchange(ref _packetsThisSecond, 0);
            Interlocked.Exchange(ref _secondStart, now);
        }
        // The phone sends a ping every 500 ms, so silence for 1.5 s means the link is gone.
        if ((_injector.InRange || _injector.InContact) &&
            Stopwatch.GetElapsedTime(Interlocked.Read(ref _lastPacketTicks), now).TotalMilliseconds > 1500)
        {
            _injector.Lift();
        }
    }

    public void Dispose() => _watchdog.Dispose();
}
