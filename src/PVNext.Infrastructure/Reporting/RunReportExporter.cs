using System.Globalization;
using System.Text;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;
using PVNext.Core.Reporting;
using PVNext.Core.Testing;

namespace PVNext.Infrastructure.Reporting;

public sealed class RunReportExporter : IRunReportExporter
{
    private static int _fontConfigurationApplied;

    public async Task<ReportArtifacts> ExportAsync(
        TestRun run,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        Directory.CreateDirectory(outputDirectory);

        var stem = $"{Sanitize(run.PlanName)}_{run.StartedAt:yyyyMMdd_HHmmss}_{run.Id:N}";
        var csvPath = Path.Combine(outputDirectory, stem + ".csv");
        var pdfPath = Path.Combine(outputDirectory, stem + ".pdf");

        await WriteCsvAsync(csvPath, run, cancellationToken).ConfigureAwait(false);
        await Task.Run(() => WritePdf(pdfPath, run), cancellationToken).ConfigureAwait(false);
        return new ReportArtifacts(csvPath, pdfPath);
    }

    private static async Task WriteCsvAsync(
        string path,
        TestRun run,
        CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        builder.AppendLine("timestamp,channel,value,unit,run_status,plan_revision");
        foreach (var measurement in run.Measurements)
        {
            builder
                .Append(Escape(measurement.Timestamp.ToString("O"))).Append(',')
                .Append(Escape(measurement.Channel)).Append(',')
                .Append(measurement.Value.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                .Append(Escape(measurement.Unit)).Append(',')
                .Append(run.Status).Append(',')
                .Append(Escape(run.PlanRevision)).AppendLine();
        }

        await File.WriteAllTextAsync(path, builder.ToString(), new UTF8Encoding(true), cancellationToken)
            .ConfigureAwait(false);
    }

    private static void WritePdf(string path, TestRun run)
    {
        if (Interlocked.Exchange(ref _fontConfigurationApplied, 1) == 0)
        {
            if (OperatingSystem.IsWindows())
            {
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;
            }
            else
            {
                GlobalFontSettings.FontResolver = PlatformFallbackFontResolver.Instance;
            }
        }

        var document = new Document();
        document.Info.Title = $"PVNext Test Report - {run.PlanName}";
        var normal = document.Styles["Normal"]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 9;

        var section = document.AddSection();
        section.PageSetup.TopMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.5);
        var title = section.AddParagraph("PVNext AUTOMATED TEST REPORT");
        title.Format.Font.Size = 18;
        title.Format.Font.Bold = true;
        title.Format.SpaceAfter = Unit.FromCentimeter(0.5);

        AddLine(section, "Plan", $"{run.PlanName} / Rev {run.PlanRevision}");
        AddLine(section, "Run ID", run.Id.ToString("D"));
        AddLine(section, "Operator", run.OperatorName);
        AddLine(section, "Device", run.DeviceIdentity);
        AddLine(section, "Started", run.StartedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        AddLine(section, "Finished", run.FinishedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) ?? "-");

        var result = section.AddParagraph(run.Status.ToString().ToUpperInvariant());
        result.Format.Font.Size = 24;
        result.Format.Font.Bold = true;
        result.Format.Font.Color = run.Passed ? Colors.DarkGreen : Colors.DarkRed;
        result.Format.SpaceBefore = Unit.FromCentimeter(0.4);
        result.Format.SpaceAfter = Unit.FromCentimeter(0.4);

        var table = section.AddTable();
        table.Borders.Width = 0.5;
        table.AddColumn(Unit.FromCentimeter(1.2));
        table.AddColumn(Unit.FromCentimeter(5.0));
        table.AddColumn(Unit.FromCentimeter(2.0));
        table.AddColumn(Unit.FromCentimeter(8.0));
        var header = table.AddRow();
        header.Shading.Color = Colors.LightGray;
        header.Cells[0].AddParagraph("#");
        header.Cells[1].AddParagraph("Step");
        header.Cells[2].AddParagraph("Result");
        header.Cells[3].AddParagraph("Details");

        for (var index = 0; index < run.StepResults.Count; index++)
        {
            var step = run.StepResults[index];
            var row = table.AddRow();
            row.Cells[0].AddParagraph((index + 1).ToString(CultureInfo.InvariantCulture));
            row.Cells[1].AddParagraph(step.StepName);
            row.Cells[2].AddParagraph(step.Passed ? "PASS" : "FAIL");
            row.Cells[3].AddParagraph(step.Message);
        }

        section.AddParagraph($"Measurements recorded: {run.Measurements.Count}");
        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        renderer.PdfDocument.Save(path);
    }

    private static void AddLine(Section section, string label, string value)
    {
        var paragraph = section.AddParagraph();
        paragraph.AddFormattedText(label + ": ", TextFormat.Bold);
        paragraph.AddText(value);
    }

    private static string Escape(string value) =>
        '"' + value.Replace("\"", "\"\"", StringComparison.Ordinal) + '"';

    private static string Sanitize(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(value.Select(character => invalid.Contains(character) ? '_' : character).ToArray());
    }
}
