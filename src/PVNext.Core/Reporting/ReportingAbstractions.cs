using PVNext.Core.Testing;

namespace PVNext.Core.Reporting;

public sealed record ReportArtifacts(string CsvPath, string PdfPath);

public interface IRunRepository
{
    Task InitializeAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(TestRun run, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TestRun>> GetRecentAsync(
        int count,
        CancellationToken cancellationToken = default);
}

public interface IRunReportExporter
{
    Task<ReportArtifacts> ExportAsync(
        TestRun run,
        string outputDirectory,
        CancellationToken cancellationToken = default);
}
