using FluentResults;

namespace MinecraftServerList.Application.Common.Errors;

public sealed class AppError(ErrorCode code, string message) : Error(message)
{
    public ErrorCode Code { get; } = code;
}
