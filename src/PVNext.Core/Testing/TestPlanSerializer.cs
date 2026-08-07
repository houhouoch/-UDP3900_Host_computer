using System.Text.Json;
using System.Text.Json.Serialization;

namespace PVNext.Core.Testing;

public static class TestPlanSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(TestPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return JsonSerializer.Serialize(plan, Options);
    }

    public static TestPlan Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var plan = JsonSerializer.Deserialize<TestPlan>(json, Options)
            ?? throw new InvalidDataException("The test plan is empty or invalid.");

        if (plan.FormatVersion <= 0)
        {
            throw new InvalidDataException("The test plan has no format version.");
        }

        if (plan.FormatVersion > TestPlan.CurrentFormatVersion)
        {
            throw new NotSupportedException(
                $"Test plan format {plan.FormatVersion} is newer than supported format {TestPlan.CurrentFormatVersion}.");
        }

        Validate(plan);
        return plan;
    }

    public static async Task SaveAsync(
        string path,
        TestPlan plan,
        CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(path, Serialize(plan), cancellationToken).ConfigureAwait(false);
    }

    public static async Task<TestPlan> LoadAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return Deserialize(json);
    }

    private static void Validate(TestPlan plan)
    {
        if (string.IsNullOrWhiteSpace(plan.Name))
        {
            throw new InvalidDataException("The test plan name is required.");
        }

        if (plan.Steps.Count == 0)
        {
            throw new InvalidDataException("The test plan must contain at least one step.");
        }

        var duplicateId = Flatten(plan.Steps)
            .GroupBy(step => step.Id)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicateId is not null)
        {
            throw new InvalidDataException($"Duplicate step id: {duplicateId.Key}.");
        }
    }

    private static IEnumerable<TestStepDefinition> Flatten(IEnumerable<TestStepDefinition> steps)
    {
        foreach (var step in steps)
        {
            yield return step;
            foreach (var child in Flatten(step.Children))
            {
                yield return child;
            }
        }
    }
}
