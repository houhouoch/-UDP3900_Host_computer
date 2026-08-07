using System.Net.Sockets;
using System.Text;
using PVNext.Core.Instrumentation;

namespace PVNext.Infrastructure.Communication;

public sealed class TcpScpiSession : IInstrumentSession
{
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public bool IsConnected => _client?.Connected == true;

    public string ResourceName { get; private set; } = string.Empty;

    public async Task OpenAsync(
        ResourceDescriptor resource,
        CancellationToken cancellationToken = default)
    {
        if (resource.Kind != TransportKind.Tcp)
        {
            throw new ArgumentException("TCP session requires a TCP resource.", nameof(resource));
        }

        await CloseAsync(cancellationToken).ConfigureAwait(false);
        var (host, port) = ParseAddress(resource.Address);
        var client = new TcpClient { NoDelay = true };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(resource.TimeoutMilliseconds);

        try
        {
            await client.ConnectAsync(host, port, timeout.Token).ConfigureAwait(false);
            var stream = client.GetStream();
            _client = client;
            _reader = new StreamReader(stream, Encoding.ASCII, false, 4096, leaveOpen: true);
            _writer = new StreamWriter(stream, Encoding.ASCII, 4096, leaveOpen: true)
            {
                AutoFlush = true,
                NewLine = "\n"
            };
            ResourceName = $"TCP::{host}:{port}";
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException)
        {
            client.Dispose();
            throw new InstrumentCommunicationException(
                $"Unable to connect to {host}:{port}. Check the address, cable and instrument LAN settings.",
                exception);
        }
    }

    public Task CloseAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _reader?.Dispose();
        _writer?.Dispose();
        _client?.Dispose();
        _reader = null;
        _writer = null;
        _client = null;
        ResourceName = string.Empty;
        return Task.CompletedTask;
    }

    public async Task WriteAsync(string command, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _writer!.WriteLineAsync(command.AsMemory(), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or SocketException)
        {
            throw new InstrumentCommunicationException($"TCP write failed: {exception.Message}", exception);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async Task<string> QueryAsync(string command, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _writer!.WriteLineAsync(command.AsMemory(), cancellationToken).ConfigureAwait(false);
            var response = await _reader!.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            return response?.Trim()
                ?? throw new InstrumentCommunicationException("The instrument closed the TCP connection.");
        }
        catch (Exception exception) when (exception is IOException or SocketException)
        {
            throw new InstrumentCommunicationException($"TCP query failed: {exception.Message}", exception);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync().ConfigureAwait(false);
        _ioLock.Dispose();
    }

    private void EnsureConnected()
    {
        if (!IsConnected || _reader is null || _writer is null)
        {
            throw new InstrumentCommunicationException("The TCP instrument session is not connected.");
        }
    }

    private static (string Host, int Port) ParseAddress(string address)
    {
        var separator = address.LastIndexOf(':');
        if (separator <= 0
            || !int.TryParse(address[(separator + 1)..], out var port)
            || port is <= 0 or > 65_535)
        {
            throw new FormatException("TCP resource must use the format host:port.");
        }

        return (address[..separator], port);
    }
}
