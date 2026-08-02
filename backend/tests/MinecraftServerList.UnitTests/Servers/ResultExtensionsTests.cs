using FluentResults;
using Microsoft.AspNetCore.Http;
using MinecraftServerList.Api.Extensions;
using MinecraftServerList.Application.Common.Errors;
using MinecraftServerList.Application.Servers;

namespace MinecraftServerList.UnitTests.Servers;

public sealed class ResultExtensionsTests
{
    [Fact]
    public void ToErrorResponse_ServerAlreadyExists_ReturnsConflict()
    {
        var result = Result.Fail<ServerDto>(
            new AppError(
                ErrorCode.ServerAlreadyExists,
                "Server already exists"));

        var response = result.ToErrorResponse();

        Assert.Equal(
            StatusCodes.Status409Conflict,
            Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
    }

    [Fact]
    public void ToErrorResponse_ServerNotFound_ReturnsNotFound()
    {
        var result = Result.Fail<ServerDto>(
            new AppError(
                ErrorCode.ServerNotFound,
                "Server not found"));

        var response = result.ToErrorResponse();

        Assert.Equal(
            StatusCodes.Status404NotFound,
            Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
    }

    [Fact]
    public void ToErrorResponse_UnknownError_ReturnsInternalServerError()
    {
        var result = Result.Fail<ServerDto>("Unexpected error");

        var response = result.ToErrorResponse();

        Assert.Equal(
            StatusCodes.Status500InternalServerError,
            Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
    }
}
