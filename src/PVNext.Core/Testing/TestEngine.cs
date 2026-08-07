using System.Diagnostics;
using System.Globalization;
using PVNext.Core.Instrumentation;

namespace PVNext.Core.Testing;

public sealed class TestExecutionContext
{
    private readonly Action<StepResult> _stepRecorder;
    private readonly Action<MeasurementRecord> _measurementRecorder;

    internal TestExecutionContext(
        IInstrumentSession session,
        ResourceDescriptor resource,
        Action<StepResult> stepRecorder,
        Action<MeasurementRecord> measurementRecorder)
    {
        Session = session;
        Resource = resource;
        _stepRecorder = stepRecorder;
        _measurementRecorder = measurementRecorder;
    }

    public IInstrumentSession Session { get; }

    public ResourceDescriptor Resource { get; }

    public Dictionary<string, string> Variables { get; } = new(StringComparer.OrdinalIgnoreCase);

    public void RecordStep(StepResult result) => _stepRecorder(result);

    public void RecordMeasurement(MeasurementRecord measurement) => _measurementRecorder(measurement);
}

public interface ITestStep
{
    Task<StepResult> ExecuteAsync(
        TestExecutionContext context,
        TestStepDefinition definition,
        CancellationToken cancellationToken = default);
}

public sealed class DefaultTestStep : ITestStep
{
    public async Task<StepResult> ExecuteAsync(
        TestExecutionContext context,
        TestStepDefinition definition,
        CancellationToken cancellationToken = default)
    {
        var startedAt = DateTimeOffset.UtcNow;
        try
        {
            var message = definition.Kind switch
            {
                TestStepKind.Connect => await ConnectAsync(context, cancellationToken).ConfigureAwait(false),
                TestStepKind.Write => await WriteAsync(context, definition, cancellationToken).ConfigureAwait(false),
                TestStepKind.Query => await QueryAsync(context, definition, cancellationToken).ConfigureAwait(false),
                TestStepKind.Delay => await DelayAsync(definition, cancellationToken).ConfigureAwait(false),
                TestStepKind.WaitUntil => await WaitUntilAsync(context, definition, cancellationToken).ConfigureAwait(false),
                TestStepKind.RangeAssert => AssertRange(context, definition),
                TestStepKind.Loop => await LoopAsync(context, definition, cancellationToken).ConfigureAwait(false),
                TestStepKind.Marker => definition.Command,
                _ => throw new NotSupportedException($"Unsupported test step: {definition.Kind}.")
            };

            return new StepResult(
                definition.Id,
                definition.Name,
                definition.Kind,
                true,
                message,
                startedAt,
                DateTimeOffset.UtcNow);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new StepResult(
                definition.Id,
                definition.Name,
                definition.Kind,
                false,
                exception.Message,
                startedAt,
                DateTimeOffset.UtcNow);
        }
    }

    private static async Task<string> ConnectAsync(
        TestExecutionContext context,
        CancellationToken cancellationToken)
    {
        if (!context.Session.IsConnected)
        {
            await context.Session.OpenAsync(context.Resource, cancellationToken).ConfigureAwait(false);
        }

        return $"Connected to {context.Session.ResourceName}";
    }

    private static async Task<string> WriteAsync(
        TestExecutionContext context,
        TestStepDefinition definition,
        CancellationToken cancellationToken)
    {
        EnsureCommand(definition);
        await context.Session.WriteAsync(definition.Command, cancellationToken).ConfigureAwait(false);
        return definition.Command;
    }

    private static async Task<string> QueryAsync(
        TestExecutionContext context,
        TestStepDefinition definition,
        CancellationToken cancellationToken)
    {
        EnsureCommand(definition);
        if (string.IsNullOrWhiteSpace(definition.Variable))
        {
            throw new InvalidOperationException("A query step requires a variable name.");
        }

        var response = await context.Session.QueryAsync(definition.Command, cancellationToken).ConfigureAwait(false);
        context.Variables[definition.Variable] = response;
        if (double.TryParse(response, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            var unit = GuessUnit(definition.Command);
            context.RecordMeasurement(new MeasurementRecord(
                DateTimeOffset.UtcNow,
                definition.Variable,
                value,
                unit));
        }

        return response;
    }

    private static async Task<string> DelayAsync(
        TestStepDefinition definition,
        CancellationToken cancellationToken)
    {
        var delay = Math.Max(0, definition.DelayMilliseconds);
        await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        return $"Waited {delay} ms";
    }

    private static async Task<string> WaitUntilAsync(
        TestExecutionContext context,
        TestStepDefinition definition,
        CancellationToken cancellationToken)
    {
        EnsureCommand(definition);
        var minimum = definition.Minimum ?? double.NegativeInfinity;
        var maximum = definition.Maximum ?? double.PositiveInfinity;
        var timeout = TimeSpan.FromMilliseconds(Math.Max(1, definition.TimeoutMilliseconds));
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await context.Session.QueryAsync(definition.Command, cancellationToken).ConfigureAwait(false);
            if (double.TryParse(response, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                && value >= minimum
                && value <= maximum)
            {
                return $"{value.ToString("G6", CultureInfo.InvariantCulture)} reached target range";
            }

            await Task.Delay(Math.Max(20, definition.DelayMilliseconds), cancellationToken).ConfigureAwait(false);
        }

        throw new TimeoutException($"Value did not enter [{minimum}, {maximum}] within {timeout.TotalMilliseconds:0} ms.");
    }

    private static string AssertRange(TestExecutionContext context, TestStepDefinition definition)
    {
        if (!context.Variables.TryGetValue(definition.Variable, out var raw))
        {
            throw new InvalidOperationException($"Variable '{definition.Variable}' does not exist.");
        }

        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidOperationException($"Variable '{definition.Variable}' is not numeric: {raw}.");
        }

        var minimum = definition.Minimum ?? double.NegativeInfinity;
        var maximum = definition.Maximum ?? double.PositiveInfinity;
        if (value < minimum || value > maximum)
        {
            throw new InvalidOperationException(
                $"{definition.Variable}={value.ToString("G6", CultureInfo.InvariantCulture)} is outside [{minimum}, {maximum}].");
        }

        return $"{definition.Variable}={value.ToString("G6", CultureInfo.InvariantCulture)} passed";
    }

    private async Task<string> LoopAsync(
        TestExecutionContext context,
        TestStepDefinition definition,
        CancellationToken cancellationToken)
    {
        var repeatCount = Math.Clamp(definition.RepeatCount, 1, 100_000);
        for (var index = 0; index < repeatCount; index++)
        {
            foreach (var child in definition.Children)
            {
                var childResult = await ExecuteAsync(context, child, cancellationToken).ConfigureAwait(false);
                context.RecordStep(childResult);
                if (!childResult.Passed && !child.ContinueOnFailure)
                {
                    throw new InvalidOperationException(
                        $"Loop stopped at iteration {index + 1}: {childResult.Message}");
                }
            }
        }

        return $"Completed {repeatCount} iterations";
    }

    private static void EnsureCommand(TestStepDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(definition.Command))
        {
            throw new InvalidOperationException($"Step '{definition.Name}' requires a SCPI command.");
        }
    }

    private static string GuessUnit(string command)
    {
        if (command.Contains("VOLT", StringComparison.OrdinalIgnoreCase))
        {
            return "V";
        }

        if (command.Contains("CURR", StringComparison.OrdinalIgnoreCase))
        {
            return "A";
        }

        if (command.Contains("POW", StringComparison.OrdinalIgnoreCase))
        {
            return "W";
        }

        return string.Empty;
    }
}

public sealed class TestEngine
{
    private readonly ITestStep _stepExecutor;

    public TestEngine(ITestStep? stepExecutor = null)
    {
        _stepExecutor = stepExecutor ?? new DefaultTestStep();
    }

    public async Task<TestRun> RunAsync(
        TestPlan plan,
        IInstrumentSession session,
        string operatorName,
        IProgress<TestExecutionEvent>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(session);

        var run = new TestRun
        {
            PlanId = plan.Id,
            PlanName = plan.Name,
            PlanRevision = plan.Revision,
            OperatorName = operatorName,
            StartedAt = DateTimeOffset.UtcNow
        };

        var completed = 0;
        var context = new TestExecutionContext(
            session,
            plan.Resource,
            result => run.StepResults.Add(result),
            measurement =>
            {
                run.Measurements.Add(measurement);
                progress?.Report(new TestExecutionEvent(
                    completed,
                    plan.Steps.Count,
                    string.Empty,
                    Measurement: measurement));
            });

        try
        {
            foreach (var definition in plan.Steps)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(new TestExecutionEvent(completed, plan.Steps.Count, definition.Name));
                var result = await _stepExecutor
                    .ExecuteAsync(context, definition, cancellationToken)
                    .ConfigureAwait(false);

                run.StepResults.Add(result);
                completed++;
                progress?.Report(new TestExecutionEvent(
                    completed,
                    plan.Steps.Count,
                    definition.Name,
                    Result: result));

                if (!result.Passed && !definition.ContinueOnFailure)
                {
                    run.Status = TestRunStatus.Failed;
                    break;
                }
            }

            if (run.Status == TestRunStatus.Running)
            {
                run.Status = run.StepResults.All(result => result.Passed)
                    ? TestRunStatus.Passed
                    : TestRunStatus.Failed;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            run.Status = TestRunStatus.Cancelled;
        }
        catch (Exception exception)
        {
            run.StepResults.Add(new StepResult(
                Guid.Empty,
                "Engine fault",
                TestStepKind.Marker,
                false,
                exception.Message,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow));
            run.Status = TestRunStatus.Faulted;
        }
        finally
        {
            run.FinishedAt = DateTimeOffset.UtcNow;
        }

        return run;
    }
}
