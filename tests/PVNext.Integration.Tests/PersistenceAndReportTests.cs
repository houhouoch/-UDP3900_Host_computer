using PVNext.Core.Testing;
using PVNext.Infrastructure.Persistence;
using PVNext.Infrastructure.Reporting;
using PVNext.Simulator;

namespace PVNext.Integration.Tests;

public sealed class PersistenceAndReportTests
{
    [Fact]
    public async Task PassingRunIsStoredAndProducesConsistentArtifacts()
    {
        using var directory = new TemporaryDirectory();
        var repository = new SqliteRunRepository(Path.Combine(directory.Path, "runs.db"));
        await repository.InitializeAsync();
        await using var session = new SimulatedInstrumentSession { ResponseDelay = TimeSpan.Zero };
        var run = await new TestEngine().RunAsync(TestPlan.CreateDemo(), session, "integration-test");
        run.DeviceIdentity = "ITECH,PVNEXT-SIM,SIM0001,1.0.0";

        await repository.SaveAsync(run);
        var recent = await repository.GetRecentAsync(10);
        var artifacts = await new RunReportExporter().ExportAsync(run, directory.Path);

        var restored = Assert.Single(recent);
        Assert.Equal(TestRunStatus.Passed, restored.Status);
        Assert.Equal(run.StepResults.Count, restored.StepResults.Count);
        Assert.Equal(run.Measurements.Count, restored.Measurements.Count);
        Assert.True(new FileInfo(artifacts.CsvPath).Length > 50);
        Assert.True(new FileInfo(artifacts.PdfPath).Length > 1_000);
        var csv = await File.ReadAllTextAsync(artifacts.CsvPath);
        Assert.Contains("Passed", csv, StringComparison.Ordinal);
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "PVNext.Tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
