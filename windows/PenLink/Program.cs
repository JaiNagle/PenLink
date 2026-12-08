using System.Runtime.InteropServices;

namespace PenLink;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--selftest")) return SelfTest();

        ApplicationConfiguration.Initialize();

        if (args.Contains("--test-hover"))
        {
            // Hover only: moves the pen cursor without touching anything.
            using var injector = new PenInjector { Target = Settings.Load().TargetScreen().Bounds };
            TestPatterns.Circle(injector, contact: false, delayMs: 0);
            Console.Out.WriteLine(injector.LastError == 0 ? "hover test OK" : $"hover test failed: Win32 error {injector.LastError}");
            return injector.LastError == 0 ? 0 : 1;
        }

        // Starting PenLink again just brings the running copy's window forward.
        using var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "PenLink.ShowWindow");
        using var mutex = new Mutex(true, "PenLink.SingleInstance", out bool first);
        if (!first)
        {
            showSignal.Set();
            return 0;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Log.Error("Unhandled UI error", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Error("Unhandled error", e.ExceptionObject as Exception);
        Log.Info($"PenLink {Application.ProductVersion} starting");

        try
        {
            var tray = new TrayApp(startMinimized: args.Contains("--minimized"));
            var context = SynchronizationContext.Current!;
            new Thread(() =>
            {
                while (showSignal.WaitOne()) context.Post(_ => tray.ShowWindowFromOutside(), null);
            }) { IsBackground = true, Name = "PenLink show signal" }.Start();
            Application.Run(tray);
        }
        catch (Exception e)
        {
            Log.Error("Startup failed", e);
            MessageBox.Show(e.Message, "PenLink couldn't start", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        Log.Info("PenLink exiting");
        return 0;
    }

    /// <summary>Checks the wire format against the test vector in protocol.md, and the native struct sizes.</summary>
    private static int SelfTest()
    {
        int failures = 0;
        void Check(bool ok, string what)
        {
            Console.Out.WriteLine($"{(ok ? "PASS" : "FAIL")}  {what}");
            if (!ok) failures++;
        }

        var vector = Convert.FromHexString(
            "0103020140420F0000000000" + "0000003F" + "0000803E" + "0000403F" + "F6FF" + "1400" + "5A00" + "0000");
        var expected = new PenSample(true, true, false, false, 0x0102, 1_000_000, 0.5f, 0.25f, 0.75f, -10, 20, 90);

        Check(Protocol.TryParsePen(vector, out var parsed) && parsed == expected, "decode test vector");
        Check(Protocol.EncodePen(expected).AsSpan().SequenceEqual(vector), "encode test vector");
        Check(Protocol.SeqNewer(1, 0xFFFF) && !Protocol.SeqNewer(0xFFFF, 1) && !Protocol.SeqNewer(5, 5), "seq wrap-around");
        var ping = new byte[] { 3, 0, 7, 0, 1, 2, 3, 4, 5, 6, 7, 8 };
        var pong = Protocol.PongFor(ping);
        Check(pong[0] == Protocol.TypePong && pong.AsSpan(1).SequenceEqual(ping.AsSpan(1)), "ping → pong");
        var tag = Protocol.Tag(Protocol.PairingKey("123456"), [0, 1, 2, 3, 4, 5, 6, 7], vector);
        Check(Convert.ToHexString(tag) == "52840AAAE516FE4C", "pairing tag test vector");
        var signed = vector.Concat(tag).ToArray();
        Check(Protocol.TryVerify(Protocol.PairingKey("123456"), [0, 1, 2, 3, 4, 5, 6, 7], signed, out _), "accepts correct code");
        Check(!Protocol.TryVerify(Protocol.PairingKey("654321"), [0, 1, 2, 3, 4, 5, 6, 7], signed, out _), "rejects wrong code");
        Check(PenInjector.PenInfoSize == 120, $"POINTER_PEN_INFO is 120 bytes (got {PenInjector.PenInfoSize})");
        Check(PenInjector.TypeInfoSize == 152, $"POINTER_TYPE_INFO is 152 bytes (got {PenInjector.TypeInfoSize})");
        Check(RuntimeInformation.ProcessArchitecture == Architecture.X64, "running as x64");

        Console.Out.WriteLine(failures == 0 ? "All checks passed." : $"{failures} check(s) failed.");
        return failures == 0 ? 0 : 1;
    }
}
