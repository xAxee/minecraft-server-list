using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MinecraftServerList.Application.Servers;
using MinecraftServerList.Infrastructure.Persistence;

namespace MinecraftServerList.Infrastructure.Servers;

[DisableConcurrentExecution(timeoutInSeconds: 60)]
public sealed class ServerStatusCheckJob(
    IDbContextFactory<AppDbContext> dbContextFactory,
    IServerStatusClient statusClient,
    ILogger<ServerStatusCheckJob> logger)
{
    private const int MaximumConcurrentChecks = 10;

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var dueServerIds = await dbContext.Servers
            .AsNoTracking()
            .Where(server =>
                server.IsActive &&
                server.NextCheckAt <= now)
            .Select(server => server.Id)
            .ToArrayAsync(cancellationToken);

        logger.LogInformation(
            "Checking status of {ServerCount} due Minecraft servers.",
            dueServerIds.Length);

        await Parallel.ForEachAsync(
            dueServerIds,
            new ParallelOptions
            {
                CancellationToken = cancellationToken,
                MaxDegreeOfParallelism = MaximumConcurrentChecks
            },
            async (serverId, token) =>
                await CheckServerAsync(serverId, now, token));
    }

    private async ValueTask CheckServerAsync(
        Guid serverId,
        DateTimeOffset dueAt,
        CancellationToken cancellationToken)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var server = await dbContext.Servers
            .Include(candidate => candidate.CurrentStatus)
            .SingleOrDefaultAsync(
                candidate =>
                    candidate.Id == serverId &&
                    candidate.IsActive &&
                    candidate.NextCheckAt <= dueAt,
                cancellationToken);

        if (server is null)
        {
            return;
        }

        await server.RefreshStatusAsync(statusClient);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
