using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MinecraftServerList.Application.Servers;
using MinecraftServerList.Domain.Entities;
using MinecraftServerList.Infrastructure.Persistence;
using MinecraftServerList.Infrastructure.Servers;

namespace MinecraftServerList.UnitTests.Servers;

public sealed class ServerStatusCheckJobTests
{
    [Fact]
    public async Task ExecuteAsync_ChecksOnlyActiveDueServers()
    {
        var factory = CreateDbContextFactory();
        var dueServer = CreateServer(
            "due.examplecraft.pl",
            DateTimeOffset.UtcNow.AddMinutes(-1));
        var futureServer = CreateServer(
            "future.examplecraft.pl",
            DateTimeOffset.UtcNow.AddMinutes(1));
        var inactiveServer = CreateServer(
            "inactive.examplecraft.pl",
            DateTimeOffset.UtcNow.AddMinutes(-1),
            isActive: false);

        await using (var dbContext = factory.CreateDbContext())
        {
            dbContext.Servers.AddRange(
                dueServer,
                futureServer,
                inactiveServer);
            await dbContext.SaveChangesAsync();
        }

        var statusClient = new TrackingStatusClient();
        var job = CreateJob(factory, statusClient);

        await job.ExecuteAsync(CancellationToken.None);

        Assert.Equal(1, statusClient.CallCount);
        Assert.Contains(dueServer.Host, statusClient.CheckedHosts);

        await using var assertionContext = factory.CreateDbContext();
        var servers = await assertionContext.Servers
            .Include(server => server.CurrentStatus)
            .ToDictionaryAsync(server => server.Id);

        Assert.True(servers[dueServer.Id].CurrentStatus?.IsOnline);
        Assert.Null(servers[futureServer.Id].CurrentStatus);
        Assert.Null(servers[inactiveServer.Id].CurrentStatus);
    }

    [Fact]
    public async Task ExecuteAsync_LimitsConcurrentStatusChecksToTen()
    {
        var factory = CreateDbContextFactory();

        await using (var dbContext = factory.CreateDbContext())
        {
            dbContext.Servers.AddRange(
                Enumerable.Range(1, 25)
                    .Select(index => CreateServer(
                        $"server-{index}.examplecraft.pl",
                        DateTimeOffset.UtcNow.AddMinutes(-1))));
            await dbContext.SaveChangesAsync();
        }

        var statusClient = new TrackingStatusClient(
            delay: TimeSpan.FromMilliseconds(50));
        var job = CreateJob(factory, statusClient);

        await job.ExecuteAsync(CancellationToken.None);

        Assert.Equal(25, statusClient.CallCount);
        Assert.InRange(statusClient.MaximumConcurrency, 2, 10);
    }

    private static ServerStatusCheckJob CreateJob(
        IDbContextFactory<AppDbContext> factory,
        IServerStatusClient statusClient)
    {
        return new ServerStatusCheckJob(
            factory,
            statusClient,
            NullLogger<ServerStatusCheckJob>.Instance);
    }

    private static TestDbContextFactory CreateDbContextFactory()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestDbContextFactory(options);
    }

    private static Server CreateServer(
        string host,
        DateTimeOffset nextCheckAt,
        bool isActive = true)
    {
        return new Server
        {
            Name = host,
            Slug = host.ToUpperInvariant(),
            Host = host,
            Port = 25565,
            IsActive = isActive,
            NextCheckAt = nextCheckAt
        };
    }

    private sealed class TestDbContextFactory(
        DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext()
        {
            return new AppDbContext(options);
        }
    }

    private sealed class TrackingStatusClient(
        TimeSpan? delay = null)
        : IServerStatusClient
    {
        private int _callCount;
        private int _currentConcurrency;
        private int _maximumConcurrency;

        public int CallCount => _callCount;
        public int MaximumConcurrency => _maximumConcurrency;
        public ConcurrentBag<string> CheckedHosts { get; } = [];

        public async Task<ServerStatusSnapshot> GetStatusAsync(
            string host,
            int port)
        {
            Interlocked.Increment(ref _callCount);
            CheckedHosts.Add(host);

            var concurrency = Interlocked.Increment(
                ref _currentConcurrency);
            UpdateMaximumConcurrency(concurrency);

            try
            {
                if (delay is not null)
                {
                    await Task.Delay(delay.Value);
                }

                return new ServerStatusSnapshot(
                    10,
                    100,
                    20,
                    "Paper 1.21",
                    772,
                    "Welcome",
                    null);
            }
            finally
            {
                Interlocked.Decrement(ref _currentConcurrency);
            }
        }

        private void UpdateMaximumConcurrency(int concurrency)
        {
            var observedMaximum = Volatile.Read(
                ref _maximumConcurrency);

            while (concurrency > observedMaximum)
            {
                var original = Interlocked.CompareExchange(
                    ref _maximumConcurrency,
                    concurrency,
                    observedMaximum);

                if (original == observedMaximum)
                {
                    return;
                }

                observedMaximum = original;
            }
        }
    }
}
