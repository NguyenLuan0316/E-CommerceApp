namespace EcommerceAnalytics.Infrastructure;

public sealed record AppPaths(string RootDirectory, string DatabasePath, string LogDirectory, string BackupDirectory)
{
    public static AppPaths CreateDefault()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(appData)) appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var root = Path.Combine(appData, "EcommerceAnalytics");
        return new(root, Path.Combine(root, "analytics.db"), Path.Combine(root, "logs"), Path.Combine(root, "backups"));
    }

    public void EnsureDirectories()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(BackupDirectory);
    }
}
