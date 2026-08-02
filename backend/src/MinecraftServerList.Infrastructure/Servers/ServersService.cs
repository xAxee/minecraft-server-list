using FluentResults;
using Microsoft.EntityFrameworkCore;
using MinecraftServerList.Application.Common.Errors;
using MinecraftServerList.Application.Servers;
using MinecraftServerList.Domain.Entities;
using MinecraftServerList.Infrastructure.Persistence;

namespace MinecraftServerList.Infrastructure.Servers;

public sealed class ServersService(
    AppDbContext dbContext,
    IServerStatusClient statusClient) : IServersService
{
    public async Task<Result<ServerDto>> CreateServerAsync(ServerCreateDto request)
    {
        var host = NormalizeHost(request.Host);

        var alreadyExists = await dbContext.Servers.AnyAsync(
            server => server.Host == host && server.Port == request.Port);

        if (alreadyExists)
        {
            return Result.Fail<ServerDto>(new AppError(ErrorCode.ServerAlreadyExists, $"Server '{host}:{request.Port}' already exists."));
        }

        var now = DateTimeOffset.UtcNow;
        var server = new Server
        {
            Name = host,
            Slug = host.ToUpperInvariant(),
            Host = host,
            Port = request.Port,
            CreatedAt = now,
            NextCheckAt = now
        };

        await server.RefreshStatusAsync(statusClient);

        dbContext.Servers.Add(server);
        await dbContext.SaveChangesAsync();

        return Result.Ok(ServerDto.FromEntity(server));
    }

    public async Task<IReadOnlyList<ServerDto>> GetAllServersAsync()
    {
        var servers = await dbContext.Servers
            .AsNoTracking()
            .Include(server => server.CurrentStatus)
            .OrderBy(server => server.Name)
            .ThenBy(server => server.Port)
            .ToListAsync();

        return servers.Select(ServerDto.FromEntity).ToArray();
    }

    public async Task<Result<ServerDto>> GetServerByIpAsync(string ip)
    {
        var host = NormalizeHost(ip);

        var server = await dbContext.Servers
            .AsNoTracking()
            .Include(candidate => candidate.CurrentStatus)
            .OrderBy(candidate => candidate.Port)
            .FirstOrDefaultAsync(candidate => candidate.Host == host);

        return server is null
            ? Result.Fail<ServerDto>(new AppError(ErrorCode.ServerNotFound, $"Server '{ip}' was not found."))
            : Result.Ok(ServerDto.FromEntity(server));
    }

    public async Task<Result<ServerDto>> RefreshServerAsync(Guid id)
    {
        var server = await dbContext.Servers
            .Include(candidate => candidate.CurrentStatus)
            .SingleOrDefaultAsync(candidate => candidate.Id == id);

        if (server is null)
        {
            return Result.Fail<ServerDto>(new AppError(ErrorCode.ServerNotFound, $"Server '{id}' was not found."));
        }

        await server.RefreshStatusAsync(statusClient);
        await dbContext.SaveChangesAsync();

        return Result.Ok(ServerDto.FromEntity(server));
    }

    private static string NormalizeHost(string host)
    {
        return host.Trim().TrimEnd('.').ToLowerInvariant();
    }
}
