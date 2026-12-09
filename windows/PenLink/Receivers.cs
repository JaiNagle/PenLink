using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace PenLink;

/// <summary>USB link: the phone reaches this loopback listener through `adb reverse`.</summary>
public sealed class TcpReceiver : IDisposable
{
    private readonly PenSession _session;
    private readonly Func<float> _aspect;
    private readonly CancellationTokenSource _cts = new();
    private TcpListener? _listener;
    private volatile NetworkStream? _stream;

    public bool Connected => _stream != null;

    public TcpReceiver(PenSession session, Func<float> aspect)
    {
        _session = session;
        _aspect = aspect;
    }

    public void Start()
    {
        _listener = new TcpListener(IPAddress.Loopback, Protocol.Port);
        _listener.Start();
        Log.Info("USB listener started");
        new Thread(AcceptLoop) { IsBackground = true, Name = "PenLink TCP", Priority = ThreadPriority.AboveNormal }.Start();
    }

    private void AcceptLoop()
    {
        while (!_cts.IsCancellationRequested)
        {
            TcpClient client;
            try { client = _listener!.AcceptTcpClient(); }
            catch (Exception) { return; } // listener stopped

            using (client)
            {
                client.NoDelay = true;
                var stream = client.GetStream();
                _stream = stream;
                _session.ActiveLink = "USB";
                Log.Info("USB phone connected");
                try
                {
                    Send(Protocol.EncodeConfig(_aspect()));
                    ReadLoop(stream);
                }
                catch (Exception) { /* phone went away */ }
                finally
                {
                    _stream = null;
                    _session.Disconnected();
                    Log.Info("USB phone disconnected");
                }
            }
        }
    }

    private void ReadLoop(NetworkStream stream)
    {
        var header = new byte[2];
        var body = new byte[1024];
        while (!_cts.IsCancellationRequested)
        {
            stream.ReadExactly(header);
            int len = BinaryPrimitives.ReadUInt16LittleEndian(header);
            if (len == 0 || len > body.Length) throw new InvalidDataException("bad frame length");
            stream.ReadExactly(body, 0, len);
            var reply = _session.Handle(body.AsSpan(0, len));
            if (reply != null) Send(reply);
        }
    }

    /// <summary>Sends a message to the phone, if one is connected.</summary>
    public void Send(byte[] msg)
    {
        var s = _stream;
        if (s == null) return;
        var frame = new byte[msg.Length + 2];
        BinaryPrimitives.WriteUInt16LittleEndian(frame, (ushort)msg.Length);
        msg.CopyTo(frame, 2);
        lock (this)
        {
            try { s.Write(frame); } catch (Exception) { /* read loop handles the drop */ }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _listener?.Stop();
        _stream?.Close();
    }
}

/// <summary>
/// Wi-Fi link: UDP datagrams plus a broadcast discovery responder. Every datagram
/// from the phone carries a tag made with the pairing code, so other devices on the
/// network cannot move the pen.
/// </summary>
public sealed class UdpReceiver : IDisposable
{
    private readonly PenSession _session;
    private readonly Func<float> _aspect;
    private readonly Func<byte[]> _key;
    private UdpClient? _data, _discovery;
    private volatile IPEndPoint? _peer;
    private ushort _lastSeq;
    private bool _haveSeq;
    private DateTime _lastPacket;

    // Nonces handed out in recent discovery replies to each phone address, newest first.
    // A phone may ask more than once (several broadcast addresses) and sign with any of
    // the answers, so a few are kept; the one that verifies is then tried first.
    private readonly Dictionary<IPAddress, List<byte[]>> _nonces = new();
    private const int NoncesKept = 4;
    // Failed tags per address, so a device guessing codes gets ignored for a while.
    private readonly Dictionary<IPAddress, (int count, DateTime since, DateTime lastReply)> _failures = new();

    public bool Connected => _peer != null && DateTime.UtcNow - _lastPacket < TimeSpan.FromSeconds(2);
    public IPEndPoint? Peer => _peer;
    /// <summary>Set when a phone is sending with the wrong pairing code.</summary>
    public DateTime LastAuthFailure { get; private set; }

    public UdpReceiver(PenSession session, Func<float> aspect, Func<byte[]> key)
    {
        _session = session;
        _aspect = aspect;
        _key = key;
    }

    public void Start()
    {
        _data = new UdpClient(new IPEndPoint(IPAddress.Any, Protocol.Port));
        _discovery = new UdpClient(new IPEndPoint(IPAddress.Any, Protocol.DiscoveryPort));
        IgnoreConnReset(_data);
        IgnoreConnReset(_discovery);
        new Thread(DataLoop) { IsBackground = true, Name = "PenLink UDP", Priority = ThreadPriority.AboveNormal }.Start();
        new Thread(DiscoveryLoop) { IsBackground = true, Name = "PenLink discovery" }.Start();
        Log.Info("Wi-Fi listener started");
    }

    // Stops Windows reporting ICMP "port unreachable" from an old peer as a receive error.
    private static void IgnoreConnReset(UdpClient c)
    {
        const int SIO_UDP_CONNRESET = -1744830452;
        try { c.Client.IOControl(SIO_UDP_CONNRESET, [0, 0, 0, 0], null); } catch (Exception) { }
    }

    private void DataLoop()
    {
        var any = new IPEndPoint(IPAddress.Any, 0);
        while (true)
        {
            byte[] datagram;
            try { datagram = _data!.Receive(ref any); }
            catch (ObjectDisposedException) { return; }
            catch (SocketException) { if (_data == null) return; continue; }

            if (!TryVerifyFrom(any.Address, datagram, out var msg))
            {
                RejectFrom(any);
                continue;
            }

            _lastPacket = DateTime.UtcNow;
            if (!any.Equals(_peer))
            {
                _peer = new IPEndPoint(any.Address, any.Port);
                _haveSeq = false;
                _session.ActiveLink = "Wi-Fi";
                Log.Info($"Wi-Fi phone connected from {any.Address}");
                Send(Protocol.EncodeConfig(_aspect()));
            }

            var reply = _session.Handle(msg, AcceptSeq);
            if (reply != null) Send(reply);
        }
    }

    private bool TryVerifyFrom(IPAddress from, byte[] datagram, out ReadOnlySpan<byte> msg)
    {
        msg = default;
        byte[][] candidates;
        lock (_nonces)
        {
            if (!_nonces.TryGetValue(from, out var list)) return false;
            candidates = list.ToArray();
        }
        var key = _key();
        foreach (var nonce in candidates)
        {
            if (!Protocol.TryVerify(key, nonce, datagram, out msg)) continue;
            if (nonce != candidates[0])
                lock (_nonces)
                    if (_nonces.TryGetValue(from, out var list) && list.Remove(nonce)) list.Insert(0, nonce);
            return true;
        }
        return false;
    }

    private void RejectFrom(IPEndPoint from)
    {
        var now = DateTime.UtcNow;
        lock (_failures)
        {
            _failures.TryGetValue(from.Address, out var f);
            if (now - f.since > TimeSpan.FromMinutes(1)) f = (0, now, f.lastReply);
            f.count++;
            bool blocked = f.count > 50;
            // Tell the phone (at most once a second) so it can ask for the right code.
            if (!blocked && now - f.lastReply > TimeSpan.FromSeconds(1))
            {
                f.lastReply = now;
                try { _data?.Send([Protocol.TypeAuthFailed, 0, 0, 0], 4, from); } catch (Exception) { }
            }
            _failures[from.Address] = f;
        }
        if (now - LastAuthFailure > TimeSpan.FromSeconds(10)) Log.Info($"Rejected packets from {from.Address} (wrong or missing pairing code)");
        LastAuthFailure = now;
    }

    private bool AcceptSeq(ushort seq)
    {
        if (_haveSeq && !Protocol.SeqNewer(seq, _lastSeq)) return false; // late or duplicate datagram
        _lastSeq = seq;
        _haveSeq = true;
        return true;
    }

    private void DiscoveryLoop()
    {
        var any = new IPEndPoint(IPAddress.Any, 0);
        while (true)
        {
            byte[] msg;
            try { msg = _discovery!.Receive(ref any); }
            catch (ObjectDisposedException) { return; }
            catch (SocketException) { if (_discovery == null) return; continue; }
            if (!msg.AsSpan().SequenceEqual(Protocol.DiscoveryQuery)) continue;

            // A fresh nonce per discovery, so packets recorded in an earlier session can't be replayed.
            var nonce = System.Security.Cryptography.RandomNumberGenerator.GetBytes(Protocol.NonceSize);
            lock (_nonces)
            {
                if (!_nonces.TryGetValue(any.Address, out var list)) _nonces[any.Address] = list = new List<byte[]>();
                list.Insert(0, nonce);
                if (list.Count > NoncesKept) list.RemoveRange(NoncesKept, list.Count - NoncesKept);
            }
            var reply = Protocol.DiscoveryReply(Protocol.Port, nonce);
            try { _discovery.Send(reply, reply.Length, any); } catch (SocketException) { }
        }
    }

    public void Send(byte[] msg)
    {
        var peer = _peer;
        if (peer == null) return;
        try { _data?.Send(msg, msg.Length, peer); } catch (Exception) { }
    }

    public void Dispose()
    {
        var d = _data; var q = _discovery;
        _data = null; _discovery = null;
        d?.Dispose();
        q?.Dispose();
        if (_peer != null) _session.Disconnected();
        _peer = null;
    }
}
