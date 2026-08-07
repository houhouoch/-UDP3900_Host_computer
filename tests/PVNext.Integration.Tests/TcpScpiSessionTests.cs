using System.Net;
using System.Net.Sockets;
using System.Text;
using PVNext.Core.Instrumentation;
using PVNext.Infrastructure.Communication;

namespace PVNext.Integration.Tests;

public sealed class TcpScpiSessionTests
{
    [Fact]
    public async Task QueryUsesLineTerminatedScpiOverTcp()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var server = ServeOneQueryAsync(listener);
        await using var session = new TcpScpiSession();

        await session.OpenAsync(ResourceDescriptor.Tcp("127.0.0.1", port));
        var response = await session.QueryAsync("*IDN?");

        Assert.Equal("ITECH,PVNEXT-NET,NET0001,1.0.0", response);
        Assert.Equal("*IDN?", await server);
    }

    private static async Task<string> ServeOneQueryAsync(TcpListener listener)
    {
        using var client = await listener.AcceptTcpClientAsync();
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, leaveOpen: true);
        await using var writer = new StreamWriter(stream, Encoding.ASCII, 1024, leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n"
        };
        var command = await reader.ReadLineAsync() ?? string.Empty;
        await writer.WriteLineAsync("ITECH,PVNEXT-NET,NET0001,1.0.0");
        return command;
    }
}
