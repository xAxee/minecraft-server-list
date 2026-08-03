using FluentValidation;
using MinecraftServerList.Api.Endpoints;
using MinecraftServerList.Application.Servers;
using Microsoft.EntityFrameworkCore;
using MinecraftServerList.Infrastructure.Persistence;
using MinecraftServerList.Infrastructure.Servers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<AppDbContext>(options =>
    options
        .UseNpgsql(
            builder.Configuration.GetConnectionString("DefaultConnection"))
        .UseSnakeCaseNamingConvention()
    );
builder.Services.AddScoped<IValidator<ServerCreateDto>, ServerCreateValidator>();
builder.Services.AddScoped<IServersService, ServersService>();
builder.Services.AddSingleton<IServerStatusClient, MinecraftServerStatusClient>();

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

app.Run();
