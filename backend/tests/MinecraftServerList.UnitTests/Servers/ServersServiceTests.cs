using Microsoft.EntityFrameworkCore;
using MinecraftServerList.Application.Common.Errors;
using MinecraftServerList.Application.Servers;
using MinecraftServerList.Domain.Entities;
using MinecraftServerList.Infrastructure.Persistence;
using MinecraftServerList.Infrastructure.Servers;

namespace MinecraftServerList.UnitTests.Servers;

public sealed class ServersServiceTests
{
    [Fact]
    public async Task CreateAsync_OnlineServer_SavesNormalizedServerAndStatus()
    {
        await using var dbContext = CreateDbContext();
        var statusClient = new StubStatusClient(
            new ServerStatusSnapshot(
                12,
                100,
                25,
                "Paper 1.21",
                772,
                "Welcome",
                "data:image/png;base64,abc"));
        var service = CreateService(dbContext, statusClient);
        var beforeCreate = DateTimeOffset.UtcNow;

        var result = await service.CreateServerAsync(
            new ServerCreateDto(" Play.ExampleCraft.PL. ", 25565));
        var afterCreate = DateTimeOffset.UtcNow;
        var server = result.Value;

        Assert.Equal("play.examplecraft.pl", server.Host);
        Assert.Equal("PLAY.EXAMPLECRAFT.PL", server.Slug);
        Assert.Equal(server.Host, server.Name);
        Assert.True(server.CurrentStatus?.IsOnline);
        Assert.Equal(12, server.CurrentStatus?.PlayersOnline);
        Assert.InRange(
            server.CurrentStatus!.LastSuccessfulCheckAt!.Value,
            beforeCreate,
            afterCreate);
        Assert.InRange(
            server.NextCheckAt,
            beforeCreate.AddMinutes(1),
            afterCreate.AddMinutes(1));
        Assert.Equal(1, await dbContext.Servers.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_StatusCheckFails_SavesOfflineStatus()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(
            dbContext,
            new StubStatusClient(new InvalidOperationException("Server unavailable")));
        var beforeCreate = DateTimeOffset.UtcNow;

        var result = await service.CreateServerAsync(
            new ServerCreateDto("offline.examplecraft.pl", 25565));
        var afterCreate = DateTimeOffset.UtcNow;
        var server = result.Value;

        Assert.False(server.CurrentStatus?.IsOnline);
        Assert.Equal(1, server.CurrentStatus?.ConsecutiveFailures);
        Assert.Null(server.CurrentStatus?.LastSuccessfulCheckAt);
        Assert.InRange(
            server.NextCheckAt,
            beforeCreate.AddMinutes(3),
            afterCreate.AddMinutes(5));
    }

    [Fact]
    public async Task CreateAsync_DuplicateAddress_ThrowsBeforeSecondStatusCheck()
    {
        await using var dbContext = CreateDbContext();
        var statusClient = new StubStatusClient(
            new ServerStatusSnapshot(0, 20, 10, "Vanilla", 772, string.Empty, null));
        var service = CreateService(dbContext, statusClient);
        var request = new ServerCreateDto("play.examplecraft.pl", 25565);

        await service.CreateServerAsync(request);

        var result = await service.CreateServerAsync(request);

        Assert.True(result.IsFailed);
        Assert.Equal(
            ErrorCode.ServerAlreadyExists,
            Assert.IsType<AppError>(Assert.Single(result.Errors)).Code);
        Assert.Equal(1, statusClient.CallCount);
    }

    [Fact]
    public async Task GetByIpAsync_IgnoresHostCaseAndTrailingDot()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(
            dbContext,
            new StubStatusClient(
                new ServerStatusSnapshot(0, 20, 10, "Vanilla", 772, string.Empty, null)));

        await service.CreateServerAsync(
            new ServerCreateDto("play.examplecraft.pl", 25565));

        var result = await service.GetServerByIpAsync("PLAY.EXAMPLECRAFT.PL.");

        Assert.True(result.IsSuccess);
        Assert.Equal("play.examplecraft.pl", result.Value.Host);
    }

    [Fact]
    public async Task GetByIpAsync_UnknownServer_ReturnsNotFoundError()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(
            dbContext,
            new StubStatusClient(
                new ServerStatusSnapshot(0, 20, 10, "Vanilla", 772, string.Empty, null)));

        var result = await service.GetServerByIpAsync("missing.examplecraft.pl");

        Assert.True(result.IsFailed);
        Assert.Equal(
            ErrorCode.ServerNotFound,
            Assert.IsType<AppError>(Assert.Single(result.Errors)).Code);
    }

    [Fact]
    public async Task RefreshAsync_OnlineServer_UsesPersistedAddressAndUpdatesStatus()
    {
        await using var dbContext = CreateDbContext();
        var server = CreatePersistedServer(
            "stored.examplecraft.pl",
            25570);
        dbContext.Servers.Add(server);
        await dbContext.SaveChangesAsync();
        var statusClient = new StubStatusClient(
            new ServerStatusSnapshot(
                42,
                200,
                18,
                "Paper 1.21.8",
                772,
                "Refreshed",
                "data:image/png;base64,new"));
        var service = CreateService(dbContext, statusClient);

        var result = await service.RefreshServerAsync(server.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal("stored.examplecraft.pl", statusClient.LastHost);
        Assert.Equal(25570, statusClient.LastPort);
        Assert.True(result.Value.CurrentStatus?.IsOnline);
        Assert.Equal(42, result.Value.CurrentStatus?.PlayersOnline);
        Assert.Equal("Refreshed", result.Value.CurrentStatus?.Motd);
        Assert.Equal(0, result.Value.CurrentStatus?.ConsecutiveFailures);
    }

    [Fact]
    public async Task RefreshAsync_StatusCheckFails_MarksServerOffline()
    {
        await using var dbContext = CreateDbContext();
        var lastSuccessfulCheckAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        var server = CreatePersistedServer(
            "offline.examplecraft.pl",
            25565);
        server.CurrentStatus = new ServerCurrentStatus
        {
            ServerId = server.Id,
            IsOnline = true,
            PlayersOnline = 10,
            PlayersMax = 100,
            LastCheckedAt = lastSuccessfulCheckAt,
            LastSuccessfulCheckAt = lastSuccessfulCheckAt,
            ConsecutiveFailures = 2
        };
        dbContext.Servers.Add(server);
        await dbContext.SaveChangesAsync();
        var service = CreateService(
            dbContext,
            new StubStatusClient(new InvalidOperationException("Server unavailable")));

        var result = await service.RefreshServerAsync(server.Id);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.CurrentStatus?.IsOnline);
        Assert.Null(result.Value.CurrentStatus?.PlayersOnline);
        Assert.Equal(lastSuccessfulCheckAt, result.Value.CurrentStatus?.LastSuccessfulCheckAt);
        Assert.Equal(3, result.Value.CurrentStatus?.ConsecutiveFailures);
    }

    [Fact]
    public async Task RefreshAsync_UnknownServer_ReturnsNotFoundWithoutStatusCheck()
    {
        await using var dbContext = CreateDbContext();
        var statusClient = new StubStatusClient(
            new ServerStatusSnapshot(0, 20, 10, "Vanilla", 772, string.Empty, null));
        var service = CreateService(dbContext, statusClient);

        var result = await service.RefreshServerAsync(Guid.NewGuid());

        Assert.True(result.IsFailed);
        Assert.Equal(
            ErrorCode.ServerNotFound,
            Assert.IsType<AppError>(Assert.Single(result.Errors)).Code);
        Assert.Equal(0, statusClient.CallCount);
    }

    private static Server CreatePersistedServer(string host, int port)
    {
        return new Server
        {
            Name = host,
            Slug = host.ToUpperInvariant(),
            Host = host,
            Port = port
        };
    }

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static ServersService CreateService(
        AppDbContext dbContext,
        IServerStatusClient statusClient)
    {
        return new ServersService(
            dbContext,
            statusClient);
    }

    private sealed class StubStatusClient : IServerStatusClient
    {
        private readonly ServerStatusSnapshot? _status;
        private readonly Exception? _exception;

        public StubStatusClient(ServerStatusSnapshot status)
        {
            _status = status;
        }

        public StubStatusClient(Exception exception)
        {
            _exception = exception;
        }

        public int CallCount { get; private set; }
        public string? LastHost { get; private set; }
        public int? LastPort { get; private set; }

        public Task<ServerStatusSnapshot> GetStatusAsync(
            string host,
            int port)
        {
            CallCount++;
            LastHost = host;
            LastPort = port;

            return _exception is null
                ? Task.FromResult(_status!)
                : Task.FromException<ServerStatusSnapshot>(_exception);
        }
    }
}
