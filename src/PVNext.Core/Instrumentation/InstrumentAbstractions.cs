namespace PVNext.Core.Instrumentation;

public enum TransportKind
{
    Simulator,
    Tcp,
    Visa
}

public sealed record ResourceDescriptor(
    TransportKind Kind,
    string Address,
    int TimeoutMilliseconds = 3_000)
{
    public static ResourceDescriptor Simulator() => new(TransportKind.Simulator, "SIM::PVNEXT");

    public static ResourceDescriptor Tcp(string host, int port = 5025) =>
        new(TransportKind.Tcp, $"{host}:{port}");

    public static ResourceDescriptor Visa(string resourceName) =>
        new(TransportKind.Visa, resourceName);
}

public sealed record DeviceIdentity(
    string Manufacturer,
    string Model,
    string SerialNumber,
    string FirmwareVersion)
{
    public override string ToString() =>
        $"{Manufacturer},{Model},{SerialNumber},{FirmwareVersion}";
}

public sealed record DeviceSnapshot(
    DateTimeOffset Timestamp,
    double Voltage,
    double Current,
    bool OutputEnabled);

public interface IInstrumentSession : IAsyncDisposable
{
    bool IsConnected { get; }

    string ResourceName { get; }

    Task OpenAsync(ResourceDescriptor resource, CancellationToken cancellationToken = default);

    Task CloseAsync(CancellationToken cancellationToken = default);

    Task WriteAsync(string command, CancellationToken cancellationToken = default);

    Task<string> QueryAsync(string command, CancellationToken cancellationToken = default);
}

public interface IDeviceDriver
{
    string ProductFamily { get; }

    Task<DeviceIdentity> IdentifyAsync(
        IInstrumentSession session,
        CancellationToken cancellationToken = default);

    Task<DeviceSnapshot> ReadStateAsync(
        IInstrumentSession session,
        CancellationToken cancellationToken = default);

    Task ExecuteAsync(
        IInstrumentSession session,
        string operation,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken = default);
}

public interface IResourceScanner
{
    Task<IReadOnlyList<ResourceDescriptor>> ScanAsync(
        CancellationToken cancellationToken = default);
}

public sealed class InstrumentCommunicationException : Exception
{
    public InstrumentCommunicationException(string message)
        : base(message)
    {
    }

    public InstrumentCommunicationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
