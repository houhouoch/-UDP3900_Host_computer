using System.Globalization;
using PVNext.Core.Instrumentation;

namespace PVNext.Product;

public sealed class PVNextDeviceDriver : IDeviceDriver
{
    public string ProductFamily => "PVNext";

    public async Task<DeviceIdentity> IdentifyAsync(
        IInstrumentSession session,
        CancellationToken cancellationToken = default)
    {
        var response = await session.QueryAsync("*IDN?", cancellationToken).ConfigureAwait(false);
        var fields = response.Split(',', StringSplitOptions.TrimEntries);
        if (fields.Length < 4)
        {
            throw new InstrumentCommunicationException($"Invalid *IDN? response: '{response}'.");
        }

        return new DeviceIdentity(fields[0], fields[1], fields[2], fields[3]);
    }

    public async Task<DeviceSnapshot> ReadStateAsync(
        IInstrumentSession session,
        CancellationToken cancellationToken = default)
    {
        var voltage = await QueryDoubleAsync(session, "MEAS:VOLT?", cancellationToken).ConfigureAwait(false);
        var current = await QueryDoubleAsync(session, "MEAS:CURR?", cancellationToken).ConfigureAwait(false);
        var output = await session.QueryAsync("OUTP?", cancellationToken).ConfigureAwait(false);
        return new DeviceSnapshot(DateTimeOffset.UtcNow, voltage, current, output.Trim() == "1");
    }

    public Task ExecuteAsync(
        IInstrumentSession session,
        string operation,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken = default) => operation.ToUpperInvariant() switch
        {
            "SET_VOLTAGE" => session.WriteAsync(
                $"SOUR:VOLT {RequireDouble(arguments, "value").ToString("G17", CultureInfo.InvariantCulture)}",
                cancellationToken),
            "SET_CURRENT" => session.WriteAsync(
                $"SOUR:CURR {RequireDouble(arguments, "value").ToString("G17", CultureInfo.InvariantCulture)}",
                cancellationToken),
            "OUTPUT_ON" => session.WriteAsync("OUTP ON", cancellationToken),
            "OUTPUT_OFF" => session.WriteAsync("OUTP OFF", cancellationToken),
            _ => throw new NotSupportedException($"Unsupported product operation: {operation}.")
        };

    private static async Task<double> QueryDoubleAsync(
        IInstrumentSession session,
        string command,
        CancellationToken cancellationToken)
    {
        var raw = await session.QueryAsync(command, cancellationToken).ConfigureAwait(false);
        return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InstrumentCommunicationException($"Invalid numeric response to {command}: '{raw}'.");
    }

    private static double RequireDouble(IReadOnlyDictionary<string, string> arguments, string name)
    {
        if (!arguments.TryGetValue(name, out var raw)
            || !double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new ArgumentException($"Operation argument '{name}' must be numeric.", nameof(arguments));
        }

        return value;
    }
}
