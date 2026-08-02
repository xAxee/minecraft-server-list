using FluentValidation;

namespace MinecraftServerList.Application.Servers;

public sealed class ServerCreateValidator : AbstractValidator<ServerCreateDto>
{
    public ServerCreateValidator()
    {
        RuleFor(server => server.Host)
            .NotEmpty()
            .MaximumLength(255)
            .Must(BeAValidHost)
            .WithMessage("Host must be a valid hostname or IP address.");

        RuleFor(server => server.Port)
            .InclusiveBetween(1, ushort.MaxValue);
    }

    private static bool BeAValidHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var normalizedHost = host.Trim().TrimEnd('.');
        return Uri.CheckHostName(normalizedHost) is not UriHostNameType.Unknown;
    }
}
