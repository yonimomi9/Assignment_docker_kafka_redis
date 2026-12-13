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
