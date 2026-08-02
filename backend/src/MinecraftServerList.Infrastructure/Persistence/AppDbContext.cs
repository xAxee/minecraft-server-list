using Microsoft.EntityFrameworkCore;
using MinecraftServerList.Domain.Entities;

namespace MinecraftServerList.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Server> Servers => Set<Server>();
    public DbSet<ServerCurrentStatus> ServerCurrentStatuses => Set<ServerCurrentStatus>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Server>(entity =>
        {
            entity.HasKey(server => server.Id);

            entity.Property(server => server.Id)
                .ValueGeneratedNever();

            entity.Property(server => server.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(server => server.Slug)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasIndex(server => server.Slug)
                .IsUnique();

            entity.Property(server => server.Host)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(server => server.IsActive)
                .HasDefaultValue(true);

            entity.Property(server => server.CreatedAt)
                .HasDefaultValueSql("now()");

            entity.Property(server => server.NextCheckAt)
                .HasDefaultValueSql("now()");

            entity.HasIndex(server => new { server.IsActive, server.NextCheckAt });
        });

        modelBuilder.Entity<ServerCurrentStatus>(entity =>
        {
            entity.HasKey(status => status.ServerId);

            entity.Property(status => status.ServerId)
                .ValueGeneratedNever();

            entity.Property(status => status.VersionName)
                .HasMaxLength(100);

            entity.Property(status => status.ConsecutiveFailures)
                .HasDefaultValue(0);

            entity.HasOne(status => status.Server)
                .WithOne(server => server.CurrentStatus)
                .HasForeignKey<ServerCurrentStatus>(status => status.ServerId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
