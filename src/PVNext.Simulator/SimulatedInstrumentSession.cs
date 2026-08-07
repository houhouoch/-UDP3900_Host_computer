using System.Globalization;
using PVNext.Core.Instrumentation;

namespace PVNext.Simulator;

public sealed class SimulatedInstrumentSession : IInstrumentSession
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Random _random;
    private bool _connected;
    private bool _outputEnabled;
    private double _setVoltage;
    private double _setCurrent = 1.0;
    private int _operationCount;

    public SimulatedInstrumentSession(int seed = 2700)
    {
        _random = new Random(seed);
    }

    public bool IsConnected => _connected;

    public string ResourceName { get; private set; } = string.Empty;

    public TimeSpan ResponseDelay { get; set; } = TimeSpan.FromMilliseconds(15);

    public int? DisconnectAfterOperations { get; set; }

    public Task OpenAsync(
        ResourceDescriptor resource,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (resource.Kind != TransportKind.Simulator)
        {
            throw new ArgumentException("Simulator session requires a simulator resource.", nameof(resource));
        }

        _connected = true;
        _operationCount = 0;
        ResourceName = resource.Address;
        return Task.CompletedTask;
    }

    public Task CloseAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _connected = false;
        ResourceName = string.Empty;
        return Task.CompletedTask;
    }

    public async Task WriteAsync(string command, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await BeforeOperationAsync(cancellationToken).ConfigureAwait(false);
            ApplyWrite(command.Trim());
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<string> QueryAsync(string command, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await BeforeOperationAsync(cancellationToken).ConfigureAwait(false);
            return ApplyQuery(command.Trim());
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync().ConfigureAwait(false);
        _gate.Dispose();
    }

    private async Task BeforeOperationAsync(CancellationToken cancellationToken)
    {
        if (!_connected)
        {
            throw new InstrumentCommunicationException("The simulated instrument is not connected.");
        }

        _operationCount++;
        if (DisconnectAfterOperations is not null && _operationCount > DisconnectAfterOperations.Value)
        {
            _connected = false;
            throw new InstrumentCommunicationException("Injected simulator disconnect.");
        }

        if (ResponseDelay > TimeSpan.Zero)
        {
            await Task.Delay(ResponseDelay, cancellationToken).ConfigureAwait(false);
        }
    }

    private void ApplyWrite(string command)
    {
        if (command.Equals("*RST", StringComparison.OrdinalIgnoreCase))
        {
            _setVoltage = 0;
            _setCurrent = 1;
            _outputEnabled = false;
            return;
        }

        if (TryReadValue(command, "SOUR:VOLT", out var voltage))
        {
            _setVoltage = Math.Clamp(voltage, 0, 80);
            return;
        }

        if (TryReadValue(command, "SOUR:CURR", out var current))
        {
            _setCurrent = Math.Clamp(current, 0, 20);
            return;
        }

        if (command.StartsWith("OUTP", StringComparison.OrdinalIgnoreCase))
        {
            var argument = command[4..].Trim();
            _outputEnabled = argument.Equals("ON", StringComparison.OrdinalIgnoreCase) || argument == "1";
            return;
        }

        throw new InstrumentCommunicationException($"Undefined SCPI command: {command}.");
    }

    private string ApplyQuery(string command)
    {
        if (command.Equals("*IDN?", StringComparison.OrdinalIgnoreCase))
        {
            return "ITECH,PVNEXT-SIM,SIM0001,1.0.0";
        }

        if (command.Equals("MEAS:VOLT?", StringComparison.OrdinalIgnoreCase))
        {
            return Measure(_outputEnabled ? _setVoltage : 0, 0.002).ToString("F6", CultureInfo.InvariantCulture);
        }

        if (command.Equals("MEAS:CURR?", StringComparison.OrdinalIgnoreCase))
        {
            var nominal = _outputEnabled ? Math.Min(_setCurrent, _setVoltage / 24.0) : 0;
            return Measure(nominal, 0.001).ToString("F6", CultureInfo.InvariantCulture);
        }

        if (command.Equals("MEAS:POW?", StringComparison.OrdinalIgnoreCase))
        {
            var current = _outputEnabled ? Math.Min(_setCurrent, _setVoltage / 24.0) : 0;
            return Measure(_setVoltage * current, 0.005).ToString("F6", CultureInfo.InvariantCulture);
        }

        if (command.Equals("OUTP?", StringComparison.OrdinalIgnoreCase))
        {
            return _outputEnabled ? "1" : "0";
        }

        if (command.Equals("SOUR:VOLT?", StringComparison.OrdinalIgnoreCase))
        {
            return _setVoltage.ToString("F6", CultureInfo.InvariantCulture);
        }

        if (command.Equals("SOUR:CURR?", StringComparison.OrdinalIgnoreCase))
        {
            return _setCurrent.ToString("F6", CultureInfo.InvariantCulture);
        }

        if (command.Equals("SYST:ERR?", StringComparison.OrdinalIgnoreCase))
        {
            return "0,No error";
        }

        throw new InstrumentCommunicationException($"Undefined SCPI query: {command}.");
    }

    private double Measure(double nominal, double noiseScale) =>
        nominal + ((_random.NextDouble() - 0.5) * noiseScale);

    private static bool TryReadValue(string command, string prefix, out double value)
    {
        value = 0;
        if (!command.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return double.TryParse(
            command[prefix.Length..].Trim(),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value);
    }
}

public sealed class SimulatedResourceScanner : IResourceScanner
{
    public Task<IReadOnlyList<ResourceDescriptor>> ScanAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<ResourceDescriptor>>([ResourceDescriptor.Simulator()]);
    }
}
