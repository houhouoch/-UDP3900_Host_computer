using System.Globalization;
using System.Text;
using PVNext.App.Models.V2;
using PVNext.Infrastructure;

namespace PVNext.App.Services.V2;

public interface ITrendExportService
{
    Task<string> ExportCsvAsync(int channel, IReadOnlyList<TrendSample> samples, CancellationToken cancellationToken = default);

    string CreateImagePath(int channel);
}

public sealed class TrendExportService(RuntimePaths paths) : ITrendExportService
{
    public async Task<string> ExportCsvAsync(int channel, IReadOnlyList<TrendSample> samples, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(paths.ReportDirectory, $"trend-ch{channel:00}-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        await using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 16_384, true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
        await writer.WriteLineAsync("seconds,voltage,current,power".AsMemory(), cancellationToken);
        foreach (var sample in samples)
        {
            var line = string.Create(CultureInfo.InvariantCulture, $"{sample.Seconds:F3},{sample.Voltage:F6},{sample.Current:F6},{sample.Power:F6}");
            await writer.WriteLineAsync(line.AsMemory(), cancellationToken);
        }

        return path;
    }

    public string CreateImagePath(int channel) =>
        Path.Combine(paths.ReportDirectory, $"trend-ch{channel:00}-{DateTime.Now:yyyyMMdd-HHmmss}.png");
}
