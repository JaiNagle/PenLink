using System.Diagnostics;
using System.IO.Compression;

namespace PenLink;

/// <summary>
/// Keeps `adb reverse tcp:47800 tcp:47800` in place so the phone's app can reach
/// the PC over the USB cable by connecting to its own localhost.
/// </summary>
public sealed class AdbBridge : IDisposable
{
    public const string PlatformToolsUrl = "https://dl.google.com/android/repository/platform-tools-latest-windows.zip";
    public const string PlatformToolsTermsUrl = "https://developer.android.com/studio/releases/platform-tools";
    private static readonly string OwnToolsDir = Path.Combine(Log.Folder, "platform-tools");

    private readonly Func<bool> _connected;
    private readonly CancellationTokenSource _cts = new();
    private string _lastStatus = "";

    public AdbState State { get; private set; } = AdbState.Starting;
    public string? AdbPath { get; private set; } = FindAdb();

    public AdbBridge(Func<bool> connected) => _connected = connected;

    public void Start() => new Thread(Loop) { IsBackground = true, Name = "PenLink adb" }.Start();

    private void Loop()
    {
        while (!_cts.IsCancellationRequested)
        {
            AdbPath ??= FindAdb();
            if (AdbPath == null)
            {
                State = AdbState.AdbMissing;
            }
            else if (_connected())
            {
                State = AdbState.Connected;
            }
            else
            {
                var (code, output) = Run($"reverse tcp:{Protocol.Port} tcp:{Protocol.Port}");
                State = code == 0 ? AdbState.WaitingForApp
                    : output.Contains("unauthorized", StringComparison.OrdinalIgnoreCase) ? AdbState.Unauthorized
                    : output.Contains("no devices", StringComparison.OrdinalIgnoreCase) || output.Contains("not found", StringComparison.OrdinalIgnoreCase) ? AdbState.NoPhone
                    : output.Contains("more than one", StringComparison.OrdinalIgnoreCase) ? AdbState.SeveralPhones
                    : AdbState.Error;
                if (output != _lastStatus && State == AdbState.Error) Log.Info($"adb reverse failed: {output.Trim()}");
                _lastStatus = output;
            }
            _cts.Token.WaitHandle.WaitOne(2000);
        }
    }

    private (int, string) Run(string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(AdbPath!, args)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            })!;
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(8000)) { p.Kill(); return (-1, "timeout"); }
            return (p.ExitCode, stdout.Result + stderr.Result);
        }
        catch (Exception e)
        {
            return (-1, e.Message);
        }
    }

    private static string? FindAdb()
    {
        var candidates = new List<string>
        {
            Path.Combine(OwnToolsDir, "adb.exe"),
            Path.Combine(AppContext.BaseDirectory, "platform-tools", "adb.exe"),
        };
        foreach (var env in new[] { "ANDROID_HOME", "ANDROID_SDK_ROOT" })
            if (Environment.GetEnvironmentVariable(env) is { Length: > 0 } root)
                candidates.Add(Path.Combine(root, "platform-tools", "adb.exe"));
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Android", "Sdk", "platform-tools", "adb.exe"));
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            if (dir.Length > 0) candidates.Add(Path.Combine(dir.Trim('"'), "adb.exe"));
        return candidates.FirstOrDefault(File.Exists);
    }

    /// <summary>
    /// Downloads Google's Android platform-tools (which contain adb) into PenLink's own
    /// folder. Only called after the user clicks the download button.
    /// </summary>
    public static async Task DownloadPlatformToolsAsync(IProgress<string> progress)
    {
        var zip = Path.Combine(Path.GetTempPath(), $"penlink-platform-tools-{Guid.NewGuid():N}.zip");
        try
        {
            progress.Report("Downloading…");
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
            await using (var file = File.Create(zip))
            {
                using var response = await http.GetAsync(PlatformToolsUrl, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();
                await response.Content.CopyToAsync(file);
            }

            progress.Report("Installing…");
            var parent = Directory.GetParent(OwnToolsDir)!.FullName;
            if (Directory.Exists(OwnToolsDir)) Directory.Delete(OwnToolsDir, recursive: true);
            // The zip holds a single "platform-tools" folder.
            await Task.Run(() => ZipFile.ExtractToDirectory(zip, parent, overwriteFiles: true));
            if (!File.Exists(Path.Combine(OwnToolsDir, "adb.exe")))
                throw new InvalidDataException("The download did not contain adb.exe.");
            Log.Info("Installed platform-tools");
        }
        finally
        {
            try { File.Delete(zip); } catch (Exception) { }
        }
    }

    public void Dispose() => _cts.Cancel();
}

public enum AdbState { Starting, AdbMissing, NoPhone, Unauthorized, SeveralPhones, WaitingForApp, Connected, Error }
