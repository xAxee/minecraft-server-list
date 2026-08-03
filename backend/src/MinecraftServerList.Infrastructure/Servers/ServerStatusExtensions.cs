using MinecraftServerList.Application.Servers;
using MinecraftServerList.Domain.Entities;

namespace MinecraftServerList.Infrastructure.Servers;

internal static class ServerStatusExtensions
{
    public static async Task RefreshStatusAsync(
        this Server server,
        IServerStatusClient statusClient)
    {
        var currentStatus = server.CurrentStatus ?? new ServerCurrentStatus
        {
            ServerId = server.Id
        };

        try
        {
            var status = await statusClient.GetStatusAsync(
                server.Host,
                server.Port);
            var checkedAt = DateTimeOffset.UtcNow;

            currentStatus.IsOnline = true;
            currentStatus.PlayersOnline = status.PlayersOnline;
            currentStatus.PlayersMax = status.PlayersMax;
            currentStatus.LatencyMs = status.LatencyMs;
            currentStatus.VersionName = status.VersionName;
            currentStatus.ProtocolVersion = status.ProtocolVersion;
            currentStatus.Motd = status.Motd;
            currentStatus.Favicon = status.Favicon;
            currentStatus.LastCheckedAt = checkedAt;
            currentStatus.LastSuccessfulCheckAt = checkedAt;
            currentStatus.ConsecutiveFailures = 0;
            server.NextCheckAt = checkedAt.AddMinutes(1);
        }
        catch
        {
            var checkedAt = DateTimeOffset.UtcNow;

            currentStatus.IsOnline = false;
            currentStatus.PlayersOnline = null;
            currentStatus.PlayersMax = null;
            currentStatus.LatencyMs = null;
            currentStatus.VersionName = null;
            currentStatus.ProtocolVersion = null;
            currentStatus.Motd = null;
            currentStatus.Favicon = null;
            currentStatus.LastCheckedAt = checkedAt;
            currentStatus.ConsecutiveFailures++;
            server.NextCheckAt = checkedAt.AddMinutes(
                Random.Shared.Next(3, 6));
        }

        server.CurrentStatus = currentStatus;
    }
}
