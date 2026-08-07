using PVNext.Core.Instrumentation;
using PVNext.Core.Testing;
using PVNext.Simulator;

namespace PVNext.Core.Tests;

public sealed class TestEngineTests
{
    [Fact]
    public async Task DemoPlanPassesAndRecordsMeasurements()
    {
        await using var session = new SimulatedInstrumentSession
        {
            ResponseDelay = TimeSpan.Zero
        };
        var engine = new TestEngine();

        var run = await engine.RunAsync(TestPlan.CreateDemo(), session, "engineer");

        Assert.Equal(TestRunStatus.Passed, run.Status);
        Assert.Equal(9, run.StepResults.Count);
        Assert.Equal(2, run.Measurements.Count);
        Assert.All(run.StepResults, result => Assert.True(result.Passed, result.Message));
    }

    [Fact]
    public async Task CommunicationFailureStopsPlanWithoutCrashingEngine()
    {
        await using var session = new SimulatedInstrumentSession
        {
            ResponseDelay = TimeSpan.Zero,
            DisconnectAfterOperations = 2
        };
        var engine = new TestEngine();

        var run = await engine.RunAsync(TestPlan.CreateDemo(), session, "operator");

        Assert.Equal(TestRunStatus.Failed, run.Status);
        Assert.Contains(run.StepResults, result => !result.Passed);
        Assert.Contains(
            run.StepResults,
            result => result.Message.Contains("disconnect", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CancellationProducesCancelledRun()
    {
        var plan = new TestPlan
        {
            Name = "Cancellation",
            Resource = ResourceDescriptor.Simulator(),
            Steps =
            [
                TestStepDefinition.Connect(),
                new TestStepDefinition
                {
                    Name = "Long delay",
                    Kind = TestStepKind.Delay,
                    DelayMilliseconds = 10_000
                }
            ]
        };
        await using var session = new SimulatedInstrumentSession { ResponseDelay = TimeSpan.Zero };
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));

        var run = await new TestEngine().RunAsync(plan, session, "operator", cancellationToken: cancellation.Token);

        Assert.Equal(TestRunStatus.Cancelled, run.Status);
    }
}
