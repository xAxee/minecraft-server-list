using FluentResults;

namespace MinecraftServerList.Application.Servers;

public interface IServersService
{
    Task<Result<ServerDto>> CreateServerAsync(ServerCreateDto request);
    Task<IReadOnlyList<ServerDto>> GetAllServersAsync();
    Task<Result<ServerDto>> GetServerByIpAsync(string ip);
    Task<Result<ServerDto>> RefreshServerAsync(Guid id);
}
