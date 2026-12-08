using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Win32;

namespace PenLink;

public sealed class Settings
{
    /// <summary>Screen.DeviceName of the monitor the pad maps to; empty means the primary monitor.</summary>
    public string Monitor { get; set; } = "";
    public double PressureGamma { get; set; } = 1.0;
    public bool UsbEnabled { get; set; } = true;
    public bool WifiEnabled { get; set; } = true;
    /// <summary>6-digit code the phone needs before it can send pen input over Wi-Fi.</summary>
    public string PairingCode { get; set; } = "";
    public bool FirstRunDone { get; set; }

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PenLink", "settings.json");

    public static Settings Load()
    {
        Settings s;
        try
        {
            s = File.Exists(FilePath)
                ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings()
                : new Settings();
        }
        catch (Exception e)
        {
            Log.Error("Settings file unreadable, using defaults", e);
            s = new Settings();
        }
        if (s.PairingCode.Length != 6 || !s.PairingCode.All(char.IsAsciiDigit))
        {
            s.NewPairingCode();
            s.Save();
        }
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception e) { Log.Error("Could not save settings", e); }
    }

    public void NewPairingCode() => PairingCode = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public Screen TargetScreen() =>
        Screen.AllScreens.FirstOrDefault(s => s.DeviceName == Monitor) ?? Screen.PrimaryScreen!;

    // "Start with Windows" lives in the registry rather than the settings file, so it is
    // always in step with what Windows will actually do.
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool StartWithWindows
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue("PenLink") is string;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue("PenLink", $"\"{Environment.ProcessPath}\" --minimized");
            else key.DeleteValue("PenLink", throwOnMissingValue: false);
        }
    }
}
