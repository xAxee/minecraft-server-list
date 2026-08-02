using System.Diagnostics;
using MCStatus;
using MinecraftServerList.Application.Servers;

namespace MinecraftServerList.Infrastructure.Servers;

public sealed class MinecraftServerStatusClient : IServerStatusClient
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task<ServerStatusSnapshot> GetStatusAsync(
        string host,
        int port)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var response = await ServerListClient
            .GetStatusAsync(host, checked((ushort)port))
            .AsTask()
            .WaitAsync(Timeout);

        var latencyMs = (int)Math.Min(
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
            int.MaxValue);

        return new ServerStatusSnapshot(
            response.Players.Online,
            response.Players.Max,
            latencyMs,
            response.Version.Name,
            response.Version.Protocol,
            response.Description,
            response.FavIconBase64);
    }
}
