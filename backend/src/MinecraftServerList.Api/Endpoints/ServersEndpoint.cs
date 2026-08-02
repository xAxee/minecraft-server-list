using FluentValidation;
using MinecraftServerList.Api.Extensions;
using MinecraftServerList.Application.Servers;

namespace MinecraftServerList.Api.Endpoints;

public static class ServersEndpoint
{
    public static IEndpointRouteBuilder MapServersEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/servers");

        group.MapPost("", CreateServerAsync);
        group.MapGet("", GetAllServersAsync);
        group.MapGet("/{ip}", GetServerByIpAsync);
        group.MapPost("/{id}/refresh", RefreshServerAsync);

        return endpoints;
    }

    private static async Task<IResult> CreateServerAsync(
        ServerCreateDto request,
        IValidator<ServerCreateDto> validator,
        IServersService serversService)
    {
        var validationResult = await validator.ValidateAsync(request);

        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        var result = await serversService.CreateServerAsync(request);

        if (result.IsFailed)
        {
            return result.ToErrorResponse();
        }

        var server = result.Value;
        var location = $"/api/servers/{server.Host}";

        return Results.Created(location, server);
    }

    private static async Task<IResult> GetAllServersAsync(IServersService serversService)
    {
        var servers = await serversService.GetAllServersAsync();
        return Results.Ok(servers);
    }

    private static async Task<IResult> GetServerByIpAsync(string ip, IServersService serversService)
    {
        var result = await serversService.GetServerByIpAsync(ip);
        return result.IsFailed
            ? result.ToErrorResponse()
            : Results.Ok(result.Value);
    }

    private static async Task<IResult> RefreshServerAsync(
        Guid id,
        IServersService serversService)
    {
        var result = await serversService.RefreshServerAsync(id);
        return result.IsFailed
            ? result.ToErrorResponse()
            : Results.Ok(result.Value);
    }
}
