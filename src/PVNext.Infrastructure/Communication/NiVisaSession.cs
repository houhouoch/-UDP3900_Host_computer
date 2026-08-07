using NationalInstruments.Visa;
using PVNext.Core.Instrumentation;

namespace PVNext.Infrastructure.Communication;

public sealed class NiVisaSession : IInstrumentSession
{
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    private ResourceManager? _resourceManager;
    private MessageBasedSession? _session;

    public bool IsConnected => _session is not null;

    public string ResourceName { get; private set; } = string.Empty;

    public Task OpenAsync(
        ResourceDescriptor resource,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (resource.Kind != TransportKind.Visa)
        {
            throw new ArgumentException("NI-VISA session requires a VISA resource.", nameof(resource));
        }

        CloseCore();
        try
        {
            _resourceManager = new ResourceManager();
            _session = (MessageBasedSession)_resourceManager.Open(resource.Address);
            _session.TimeoutMilliseconds = resource.TimeoutMilliseconds;
            ResourceName = resource.Address;
            return Task.CompletedTask;
        }
        catch (Exception exception)
        {
            CloseCore();
            throw CreateVisaException("open", resource.Address, exception);
        }
    }

    public Task CloseAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CloseCore();
        return Task.CompletedTask;
    }

    public async Task WriteAsync(string command, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await Task.Run(() => _session!.RawIO.Write(command + "\n"), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            throw CreateVisaException("write", ResourceName, exception);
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
            return await Task.Run(() =>
            {
                _session!.RawIO.Write(command + "\n");
                return _session.RawIO.ReadString().Trim();
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            throw CreateVisaException("query", ResourceName, exception);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public ValueTask DisposeAsync()
    {
        CloseCore();
        _ioLock.Dispose();
        return ValueTask.CompletedTask;
    }

    private void CloseCore()
    {
        _session?.Dispose();
        _resourceManager?.Dispose();
        _session = null;
        _resourceManager = null;
        ResourceName = string.Empty;
    }

    private void EnsureConnected()
    {
        if (_session is null)
        {
            throw new InstrumentCommunicationException("The NI-VISA session is not connected.");
        }
    }

    private static InstrumentCommunicationException CreateVisaException(
        string operation,
        string resource,
        Exception exception) => new(
            $"NI-VISA {operation} failed for '{resource}'. Verify that NI-VISA is installed, licensed, and the resource is visible in NI MAX. {exception.Message}",
            exception);
}

public sealed class NiVisaResourceScanner : IResourceScanner
{
    public Task<IReadOnlyList<ResourceDescriptor>> ScanAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var manager = new ResourceManager();
            var resources = manager.Find("?*INSTR")
                .Select(ResourceDescriptor.Visa)
                .ToArray();
            return Task.FromResult<IReadOnlyList<ResourceDescriptor>>(resources);
        }
        catch (Exception exception)
        {
            throw new InstrumentCommunicationException(
                $"NI-VISA resource scan failed. Verify the NI-VISA installation and license. {exception.Message}",
                exception);
        }
    }
}
