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
            return Result.Fail<ServerDto>(
                new AppError(
                    ErrorCode.ServerAlreadyExists,
                    $"Server '{host}:{request.Port}' already exists."));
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

        server.CurrentStatus = await GetInitialStatusAsync(server);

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
            ? Result.Fail<ServerDto>(
                new AppError(
                    ErrorCode.ServerNotFound,
                    $"Server '{ip}' was not found."))
            : Result.Ok(ServerDto.FromEntity(server));
    }

    private async Task<ServerCurrentStatus> GetInitialStatusAsync(Server server)
    {
        try
        {
            var status = await statusClient.GetStatusAsync(
                server.Host,
                server.Port);
            var checkedAt = DateTimeOffset.UtcNow;

            return new ServerCurrentStatus
            {
                ServerId = server.Id,
                IsOnline = true,
                PlayersOnline = status.PlayersOnline,
                PlayersMax = status.PlayersMax,
                LatencyMs = status.LatencyMs,
                VersionName = status.VersionName,
                ProtocolVersion = status.ProtocolVersion,
                Motd = status.Motd,
                Favicon = status.Favicon,
                LastCheckedAt = checkedAt,
                LastSuccessfulCheckAt = checkedAt,
                ConsecutiveFailures = 0
            };
        }
        catch
        {
            var checkedAt = DateTimeOffset.UtcNow;

            return new ServerCurrentStatus
            {
                ServerId = server.Id,
                IsOnline = false,
                LastCheckedAt = checkedAt,
                ConsecutiveFailures = 1
            };
        }
    }

    private static string NormalizeHost(string host)
    {
        return host.Trim().TrimEnd('.').ToLowerInvariant();
    }
}
