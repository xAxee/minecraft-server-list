namespace MinecraftServerList.Domain.Entities;

public sealed class ServerCurrentStatus
{
    public Guid ServerId { get; set; }

    public bool IsOnline { get; set; }

    public int? PlayersOnline { get; set; }

    public int? PlayersMax { get; set; }

    public int? LatencyMs { get; set; }

    public string? VersionName { get; set; }

    public int? ProtocolVersion { get; set; }

    public string? Motd { get; set; }

    public string? Favicon { get; set; }

    public DateTimeOffset LastCheckedAt { get; set; }

    public DateTimeOffset? LastSuccessfulCheckAt { get; set; }

    public int ConsecutiveFailures { get; set; }

    public Server Server { get; set; } = null!;
}
