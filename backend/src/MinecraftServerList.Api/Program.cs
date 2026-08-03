using FluentValidation;
using Hangfire;
using Hangfire.PostgreSql;
using MinecraftServerList.Api.Endpoints;
using MinecraftServerList.Application.Servers;
using Microsoft.EntityFrameworkCore;
using MinecraftServerList.Infrastructure.Persistence;
using MinecraftServerList.Infrastructure.Servers;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured.");

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options
        .UseNpgsql(
            connectionString)
        .UseSnakeCaseNamingConvention()
    );
builder.Services.AddHangfire(configuration =>
    configuration
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(options =>
            options.UseNpgsqlConnection(connectionString)));
builder.Services.AddHangfireServer();
builder.Services.AddScoped<IValidator<ServerCreateDto>, ServerCreateValidator>();
builder.Services.AddScoped<IServersService, ServersService>();
builder.Services.AddSingleton<IServerStatusClient, MinecraftServerStatusClient>();
builder.Services.AddTransient<ServerStatusCheckJob>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.MapServersEndpoints();

var recurringJobManager = app.Services
    .GetRequiredService<IRecurringJobManager>();
recurringJobManager.AddOrUpdate<ServerStatusCheckJob>(
    "check-due-servers",
    job => job.ExecuteAsync(CancellationToken.None),
    Cron.Minutely);

app.Run();
