using MinecraftServerList.Application.Servers;

namespace MinecraftServerList.UnitTests.Servers;

public sealed class ServerCreateValidatorTests
{
    private readonly ServerCreateValidator _validator = new();

    [Theory]
    [InlineData("", 25565)]
    [InlineData("https://play.examplecraft.pl", 25565)]
    [InlineData("play.examplecraft.pl", 0)]
    [InlineData("play.examplecraft.pl", 65536)]
    public async Task ValidateAsync_InvalidRequest_ReturnsErrors(string host, int port)
    {
        var result = await _validator.ValidateAsync(new ServerCreateDto(host, port));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("play.examplecraft.pl", 25565)]
    [InlineData("127.0.0.1", 25565)]
    public async Task ValidateAsync_ValidRequest_ReturnsNoErrors(string host, int port)
    {
        var result = await _validator.ValidateAsync(new ServerCreateDto(host, port));

        Assert.True(result.IsValid);
    }
}
