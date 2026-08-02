namespace MinecraftServerList.Domain.Entities;

public sealed class Server
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset NextCheckAt { get; set; } = DateTimeOffset.UtcNow;

    public ServerCurrentStatus? CurrentStatus { get; set; }
}
