using System.Buffers.Binary;

namespace PenLink;

/// <summary>Wire format shared with the Android app. See protocol.md.</summary>
public static class Protocol
{
    public const int Port = 47800;
    public const int DiscoveryPort = 47801;
    public const byte Version = 2;

    public const byte TypePen = 1;
    public const byte TypeHello = 2;
    public const byte TypePing = 3;
    public const byte TypeConfig = 4;
    public const byte TypePong = 5;

    public const int PenSize = 32;
    public const int HelloSize = 8;
    public const int PingSize = 12;
    public const int ConfigSize = 8;

    public static readonly byte[] DiscoveryQuery = "PLNK?"u8.ToArray();
    public static readonly byte[] DiscoveryReplyPrefix = "PLNK!"u8.ToArray();

    public static bool TryParsePen(ReadOnlySpan<byte> b, out PenSample s)
    {
        s = default;
        if (b.Length < PenSize || b[0] != TypePen) return false;
        byte flags = b[1];
        s = new PenSample(
            InContact: (flags & 0x01) != 0,
            InRange: (flags & 0x02) != 0,
            Barrel: (flags & 0x04) != 0,
            Eraser: (flags & 0x08) != 0,
            Seq: BinaryPrimitives.ReadUInt16LittleEndian(b[2..]),
            TimestampUs: BinaryPrimitives.ReadUInt64LittleEndian(b[4..]),
            X: BinaryPrimitives.ReadSingleLittleEndian(b[12..]),
            Y: BinaryPrimitives.ReadSingleLittleEndian(b[16..]),
            Pressure: BinaryPrimitives.ReadSingleLittleEndian(b[20..]),
            TiltX: BinaryPrimitives.ReadInt16LittleEndian(b[24..]),
            TiltY: BinaryPrimitives.ReadInt16LittleEndian(b[26..]),
            Rotation: BinaryPrimitives.ReadUInt16LittleEndian(b[28..]));
        return true;
    }

    public static byte[] EncodePen(in PenSample s)
    {
        var b = new byte[PenSize];
        b[0] = TypePen;
        b[1] = (byte)((s.InContact ? 1 : 0) | (s.InRange ? 2 : 0) | (s.Barrel ? 4 : 0) | (s.Eraser ? 8 : 0));
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(2), s.Seq);
        BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(4), s.TimestampUs);
        BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(12), s.X);
        BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(16), s.Y);
        BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(20), s.Pressure);
        BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(24), s.TiltX);
        BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(26), s.TiltY);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(28), s.Rotation);
        return b;
    }

    public static byte[] EncodeConfig(float aspect)
    {
        var b = new byte[ConfigSize];
        b[0] = TypeConfig;
        BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(4), aspect);
        return b;
    }

    /// <summary>Turns a PING into the matching PONG (same body, type 5).</summary>
    public static byte[] PongFor(ReadOnlySpan<byte> ping)
    {
        var b = ping[..PingSize].ToArray();
        b[0] = TypePong;
        return b;
    }

    // ---- Wi-Fi authentication (see protocol.md, "Pairing") ----

    public const byte TypeAuthFailed = 6;
    public const int TagSize = 8;
    public const int NonceSize = 8;

    /// <summary>Key both sides derive from the 6-digit pairing code shown on the PC.</summary>
    public static byte[] PairingKey(string code) =>
        System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("PenLink pairing v1:" + code));

    /// <summary>First 8 bytes of HMAC-SHA256(key, nonce ‖ message).</summary>
    public static byte[] Tag(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> msg)
    {
        Span<byte> input = stackalloc byte[nonce.Length + msg.Length];
        nonce.CopyTo(input);
        msg.CopyTo(input[nonce.Length..]);
        Span<byte> mac = stackalloc byte[32];
        System.Security.Cryptography.HMACSHA256.HashData(key, input, mac);
        return mac[..TagSize].ToArray();
    }

    /// <summary>Checks the tag on the end of an authenticated datagram; returns the message without it.</summary>
    public static bool TryVerify(byte[] key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> datagram, out ReadOnlySpan<byte> msg)
    {
        msg = default;
        if (datagram.Length <= TagSize) return false;
        var body = datagram[..^TagSize];
        var expected = Tag(key, nonce, body);
        if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(expected, datagram[^TagSize..])) return false;
        msg = body;
        return true;
    }

    public static byte[] DiscoveryReply(int port, ReadOnlySpan<byte> nonce)
    {
        var b = new byte[DiscoveryReplyPrefix.Length + 2 + NonceSize];
        DiscoveryReplyPrefix.CopyTo(b, 0);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(DiscoveryReplyPrefix.Length), (ushort)port);
        nonce.CopyTo(b.AsSpan(DiscoveryReplyPrefix.Length + 2));
        return b;
    }

    /// <summary>True if seq <paramref name="a"/> is newer than <paramref name="b"/>, allowing for wrap-around.</summary>
    public static bool SeqNewer(ushort a, ushort b) => a != b && (ushort)(a - b) < 0x8000;
}

public readonly record struct PenSample(
    bool InContact, bool InRange, bool Barrel, bool Eraser,
    ushort Seq, ulong TimestampUs,
    float X, float Y, float Pressure,
    short TiltX, short TiltY, ushort Rotation);
