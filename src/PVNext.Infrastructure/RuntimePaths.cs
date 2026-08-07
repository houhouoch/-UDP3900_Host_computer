namespace PVNext.Infrastructure;

public sealed class RuntimePaths
{
    public RuntimePaths(string? rootDirectory = null)
    {
        RootDirectory = rootDirectory
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ITECH", "PVNext");
        DataDirectory = Path.Combine(RootDirectory, "data");
        ReportDirectory = Path.Combine(RootDirectory, "reports");
        LogDirectory = Path.Combine(RootDirectory, "logs");
        PlanDirectory = Path.Combine(RootDirectory, "plans");

        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(ReportDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(PlanDirectory);
    }

    public string RootDirectory { get; }

    public string DataDirectory { get; }

    public string ReportDirectory { get; }

    public string LogDirectory { get; }

    public string PlanDirectory { get; }

    public string DatabasePath => Path.Combine(DataDirectory, "pvnext.db");

    public string DefaultPlanPath => Path.Combine(PlanDirectory, "default-plan.json");

    public string SettingsPath => Path.Combine(DataDirectory, "settings.json");
}
