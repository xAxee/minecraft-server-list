namespace MinecraftServerList.Application.Servers;

public interface IServerStatusClient
{
    Task<ServerStatusSnapshot> GetStatusAsync(
        string host,
        int port);
}

public sealed record ServerStatusSnapshot(
    int PlayersOnline,
    int PlayersMax,
    int LatencyMs,
    string VersionName,
    int ProtocolVersion,
    string Motd,
    string? Favicon);
