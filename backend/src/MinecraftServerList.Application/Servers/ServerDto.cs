using MinecraftServerList.Domain.Entities;

namespace MinecraftServerList.Application.Servers;

public sealed record ServerDto(
    Guid Id,
    string Name,
    string Slug,
    string Host,
    int Port,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset NextCheckAt,
    ServerCurrentStatusDto? CurrentStatus)
{
    public static ServerDto FromEntity(Server server)
    {
        return new ServerDto(
            server.Id,
            server.Name,
            server.Slug,
            server.Host,
            server.Port,
            server.IsActive,
            server.CreatedAt,
            server.NextCheckAt,
            server.CurrentStatus is null
                ? null
                : ServerCurrentStatusDto.FromEntity(server.CurrentStatus));
    }
}

public sealed record ServerCurrentStatusDto(
    bool IsOnline,
    int? PlayersOnline,
    int? PlayersMax,
    int? LatencyMs,
    string? VersionName,
    int? ProtocolVersion,
    string? Motd,
    string? Favicon,
    DateTimeOffset LastCheckedAt,
    DateTimeOffset? LastSuccessfulCheckAt,
    int ConsecutiveFailures)
{
    public static ServerCurrentStatusDto FromEntity(ServerCurrentStatus status)
    {
        return new ServerCurrentStatusDto(
            status.IsOnline,
            status.PlayersOnline,
            status.PlayersMax,
            status.LatencyMs,
            status.VersionName,
            status.ProtocolVersion,
            status.Motd,
            status.Favicon,
            status.LastCheckedAt,
            status.LastSuccessfulCheckAt,
            status.ConsecutiveFailures);
    }
}
