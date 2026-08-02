using Microsoft.EntityFrameworkCore;
using MinecraftServerList.Application.Common.Errors;
using MinecraftServerList.Application.Servers;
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
        Assert.Equal(1, await dbContext.Servers.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_StatusCheckFails_SavesOfflineStatus()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(
            dbContext,
            new StubStatusClient(new InvalidOperationException("Server unavailable")));

        var result = await service.CreateServerAsync(
            new ServerCreateDto("offline.examplecraft.pl", 25565));
        var server = result.Value;

        Assert.False(server.CurrentStatus?.IsOnline);
        Assert.Equal(1, server.CurrentStatus?.ConsecutiveFailures);
        Assert.Null(server.CurrentStatus?.LastSuccessfulCheckAt);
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

        public Task<ServerStatusSnapshot> GetStatusAsync(
            string host,
            int port)
        {
            CallCount++;

            return _exception is null
                ? Task.FromResult(_status!)
                : Task.FromException<ServerStatusSnapshot>(_exception);
        }
    }
}
