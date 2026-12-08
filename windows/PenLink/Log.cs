namespace PenLink;

/// <summary>Small rolling log in %LOCALAPPDATA%\PenLink, for troubleshooting.</summary>
public static class Log
{
    private static readonly object Gate = new();
    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PenLink");
    public static string FilePath => Path.Combine(Folder, "penlink.log");

    public static void Info(string message) => Write("INFO ", message);
    public static void Error(string message, Exception? e = null) => Write("ERROR", e == null ? message : $"{message}: {e}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                var info = new FileInfo(FilePath);
                if (info.Exists && info.Length > 1_000_000)
                    File.Move(FilePath, Path.Combine(Folder, "penlink.old.log"), overwrite: true);
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {level} {message}{Environment.NewLine}");
            }
        }
        catch (Exception) { /* logging must never break the app */ }
    }
}
