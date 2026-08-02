using System.Diagnostics;
using System.Net;
using DnsClient;
using DnsClient.Protocol;
using MCStatus;
using MinecraftServerList.Application.Servers;
using Microsoft.Extensions.Logging;

namespace MinecraftServerList.Infrastructure.Servers;

public sealed class MinecraftServerStatusClient(
    ILogger<MinecraftServerStatusClient> logger) : IServerStatusClient
{
    private const int DefaultMinecraftPort = 25565;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly LookupClient DnsClient = new();

    public async Task<ServerStatusSnapshot> GetStatusAsync(
        string host,
        int port)
    {
        var endpoint = await ResolveEndpointAsync(host, port);

        try
        {
            var startedAt = Stopwatch.GetTimestamp();
            var response = await ServerListClient
                .GetStatusAsync(endpoint.Host, checked((ushort)endpoint.Port))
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
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Failed to fetch Minecraft status for {Host}:{Port} using {ResolvedHost}:{ResolvedPort}.",
                host,
                port,
                endpoint.Host,
                endpoint.Port);
            throw;
        }
    }

    private async Task<(string Host, int Port)> ResolveEndpointAsync(
        string host,
        int port)
    {
        var normalizedHost = host.Trim().TrimEnd('.');

        if (port != DefaultMinecraftPort ||
            IPAddress.TryParse(normalizedHost, out _))
        {
            return (normalizedHost, port);
        }

        try
        {
            var response = await DnsClient.QueryAsync(
                $"_minecraft._tcp.{normalizedHost}",
                QueryType.SRV);
            var record = response.Answers
                .OfType<SrvRecord>()
                .OrderBy(candidate => candidate.Priority)
                .ThenByDescending(candidate => candidate.Weight)
                .FirstOrDefault();

            return record is null
                ? (normalizedHost, port)
                : (record.Target.Value.TrimEnd('.'), record.Port);
        }
        catch (Exception exception)
        {
            logger.LogDebug(
                exception,
                "Minecraft SRV lookup failed for {Host}; using port {Port} without SRV.",
                normalizedHost,
                port);
            return (normalizedHost, port);
        }
    }
}
