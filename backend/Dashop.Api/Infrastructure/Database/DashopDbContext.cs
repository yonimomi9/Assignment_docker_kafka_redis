using System.Text.Json;
using Dashop.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Dashop.Api.Infrastructure.Database;

/// <summary>The MySQL tables. Short-lived: the repositories create one per operation from a factory.</summary>
public sealed class DashopDbContext(DbContextOptions<DashopDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Station> Stations => Set<Station>();
    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // A list of names is kept as JSON text in one column.
        var listConverter = new ValueConverter<List<string>, string>(
            list => JsonSerializer.Serialize(list, JsonSerializerOptions.Default),
            json => JsonSerializer.Deserialize<List<string>>(json, JsonSerializerOptions.Default)!);

        // Without this EF compares only the list object, so list.Add(...) would not be seen as a change.
        var listComparer = new ValueComparer<List<string>>(
            (a, b) => a!.SequenceEqual(b!),
            list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item)),
            list => list.ToList());

        // Times are stored as UTC. MySQL gives them back without a time zone, so UTC is put back on reading.
        var utcConverter = new ValueConverter<DateTimeOffset, DateTime>(
            time => time.UtcDateTime,
            stored => new DateTimeOffset(DateTime.SpecifyKind(stored, DateTimeKind.Utc)));

        modelBuilder.Entity<Station>(station =>
        {
            station.ToTable("stations");
            station.HasKey(s => s.Id);
            station.Property(s => s.Mac).HasMaxLength(20);
            station.Property(s => s.Ip).HasMaxLength(45);
            station.Property(s => s.SwitchDetails).HasMaxLength(100);
            station.Property(s => s.OperatingSystem).HasMaxLength(50);
            station.Property(s => s.Faculty).HasMaxLength(50);
            station.Property(s => s.BlockType).HasMaxLength(50);
            station.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
            station.Property(s => s.ReleasedUntil).HasConversion(utcConverter).HasColumnType("datetime(6)");

            station.HasIndex(s => s.Mac).IsUnique();
        });

        modelBuilder.Entity<Message>(message =>
        {
            message.ToTable("messages");
            message.HasKey(m => m.Id);
            message.Property(m => m.Type).HasConversion<string>().HasMaxLength(20);
            message.Property(m => m.Text).HasMaxLength(500);
            message.Property(m => m.CreatedAt).HasConversion(utcConverter).HasColumnType("datetime(6)");
        });

        modelBuilder.Entity<User>(user =>
        {
            user.ToTable("users");
            user.HasKey(u => u.Id);
            user.Property(u => u.Id).ValueGeneratedOnAdd(); // AUTO_INCREMENT
            user.Property(u => u.Username).HasMaxLength(30);
            user.Property(u => u.FirstName).HasMaxLength(50);
            user.Property(u => u.LastName).HasMaxLength(50);
            user.Property(u => u.Email).HasMaxLength(100);
            user.Property(u => u.PasswordHash).HasMaxLength(100);
            user.Property(u => u.Roles).HasConversion(listConverter, listComparer).HasColumnType("json");
            user.Property(u => u.Segments).HasConversion(listConverter, listComparer).HasColumnType("json");

            user.HasIndex(u => u.Username).IsUnique();
            user.HasIndex(u => u.Email).IsUnique();
        });
    }
}
