using System.Text.Json.Serialization;
using PVNext.Core.Instrumentation;

namespace PVNext.Core.Testing;

public enum TestStepKind
{
    Connect,
    Write,
    Query,
    Delay,
    WaitUntil,
    RangeAssert,
    Loop,
    Marker
}

public sealed class TestStepDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "New step";

    [JsonConverter(typeof(JsonStringEnumConverter<TestStepKind>))]
    public TestStepKind Kind { get; set; }

    public string Command { get; set; } = string.Empty;

    public string Variable { get; set; } = string.Empty;

    public double? Minimum { get; set; }

    public double? Maximum { get; set; }

    public int DelayMilliseconds { get; set; }

    public int RepeatCount { get; set; } = 1;

    public int TimeoutMilliseconds { get; set; } = 3_000;

    public bool ContinueOnFailure { get; set; }

    public List<TestStepDefinition> Children { get; set; } = [];

    [JsonIgnore]
    public string Summary => Kind switch
    {
        TestStepKind.Connect => "Open instrument session",
        TestStepKind.Write => Command,
        TestStepKind.Query => $"{Command} -> {Variable}",
        TestStepKind.Delay => $"{DelayMilliseconds} ms",
        TestStepKind.WaitUntil => $"{Command} in [{Minimum}, {Maximum}]",
        TestStepKind.RangeAssert => $"{Variable} in [{Minimum}, {Maximum}]",
        TestStepKind.Loop => $"Repeat {RepeatCount} times",
        TestStepKind.Marker => Command,
        _ => string.Empty
    };

    public static TestStepDefinition Connect(string name = "Connect") =>
        new() { Name = name, Kind = TestStepKind.Connect };

    public static TestStepDefinition Write(string name, string command) =>
        new() { Name = name, Kind = TestStepKind.Write, Command = command };

    public static TestStepDefinition Query(string name, string command, string variable) =>
        new() { Name = name, Kind = TestStepKind.Query, Command = command, Variable = variable };

    public static TestStepDefinition AssertRange(string name, string variable, double minimum, double maximum) =>
        new()
        {
            Name = name,
            Kind = TestStepKind.RangeAssert,
            Variable = variable,
            Minimum = minimum,
            Maximum = maximum
        };
}

public sealed class TestPlan
{
    public const int CurrentFormatVersion = 1;

    public int FormatVersion { get; set; } = CurrentFormatVersion;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "Untitled plan";

    public string ProductFamily { get; set; } = "PVNext";

    public string Revision { get; set; } = "1.0";

    public ResourceDescriptor Resource { get; set; } = ResourceDescriptor.Simulator();

    public List<TestStepDefinition> Steps { get; set; } = [];

    public static TestPlan CreateDemo() => new()
    {
        Name = "PVNext simulator acceptance",
        Steps =
        [
            TestStepDefinition.Connect(),
            TestStepDefinition.Write("Set voltage", "SOUR:VOLT 12.000"),
            TestStepDefinition.Write("Enable output", "OUTP ON"),
            TestStepDefinition.Query("Measure voltage", "MEAS:VOLT?", "voltage"),
            TestStepDefinition.AssertRange("Voltage within tolerance", "voltage", 11.8, 12.2),
            TestStepDefinition.Query("Measure current", "MEAS:CURR?", "current"),
            TestStepDefinition.AssertRange("Current within tolerance", "current", 0.0, 2.0),
            new()
            {
                Name = "Settle",
                Kind = TestStepKind.Delay,
                DelayMilliseconds = 250
            },
            new()
            {
                Name = "Complete",
                Kind = TestStepKind.Marker,
                Command = "Automatic acceptance sequence completed"
            }
        ]
    };
}

public enum TestRunStatus
{
    Running,
    Passed,
    Failed,
    Cancelled,
    Faulted
}

public sealed record MeasurementRecord(
    DateTimeOffset Timestamp,
    string Channel,
    double Value,
    string Unit);

public sealed record StepResult(
    Guid StepId,
    string StepName,
    TestStepKind Kind,
    bool Passed,
    string Message,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt);

public sealed class TestRun
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid PlanId { get; init; }

    public string PlanName { get; init; } = string.Empty;

    public string PlanRevision { get; init; } = string.Empty;

    public string OperatorName { get; init; } = string.Empty;

    public string DeviceIdentity { get; set; } = string.Empty;

    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? FinishedAt { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter<TestRunStatus>))]
    public TestRunStatus Status { get; set; } = TestRunStatus.Running;

    public List<StepResult> StepResults { get; } = [];

    public List<MeasurementRecord> Measurements { get; } = [];

    [JsonIgnore]
    public bool Passed => Status == TestRunStatus.Passed;
}

public sealed record TestExecutionEvent(
    int CompletedSteps,
    int TotalSteps,
    string CurrentStep,
    StepResult? Result = null,
    MeasurementRecord? Measurement = null);
