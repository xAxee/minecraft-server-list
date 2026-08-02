using FluentResults;
using MinecraftServerList.Application.Common.Errors;

namespace MinecraftServerList.Api.Extensions;

public static class ResultExtensions
{
    public static IResult ToErrorResponse(this IResultBase result)
    {
        var error = result.Errors
            .OfType<AppError>()
            .FirstOrDefault();

        return error?.Code switch
        {
            ErrorCode.ServerAlreadyExists => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Server already exists",
                detail: error.Message),
            ErrorCode.ServerNotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Server not found",
                detail: error.Message),
            _ => Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "An unexpected error occurred",
                detail: error?.Message)
        };
    }
}
