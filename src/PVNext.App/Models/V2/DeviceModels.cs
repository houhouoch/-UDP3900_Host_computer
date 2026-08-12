namespace PVNext.App.Models.V2;

public enum DeviceTransportKind
{
    Mock,
    Tcp,
    Visa
}

public sealed record DeviceConnectionOptions(
    DeviceTransportKind Transport,
    string ResourceAddress,
    int TimeoutMilliseconds = 3_000);

public sealed record ChannelDescriptor(int Number, string DeviceType, string Model, bool IsOnline = true)
{
    public string DisplayName => $"CH {Number:00}";
}

public sealed record ChannelTelemetry(
    int Channel,
    DateTimeOffset Timestamp,
    double Voltage,
    double Current,
    double Power,
    double Energy,
    bool OutputEnabled,
    bool IsWarning = false);

public sealed record TrendSample(double Seconds, double Voltage, double Current, double Power);

public sealed record OperatingModeItem(string Id, string ChineseName, string EnglishName, string Glyph)
{
    public string DisplayName(bool english) => english ? EnglishName : ChineseName;
}

public sealed record LogEntry(DateTimeOffset Timestamp, string Level, string Message);
