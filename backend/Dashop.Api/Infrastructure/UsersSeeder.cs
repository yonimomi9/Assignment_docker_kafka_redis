using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Infrastructure.Options;
using Dashop.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dashop.Api.Infrastructure;

/// <summary>Fills an empty users table with sample users. Does nothing when the table has users.</summary>
public sealed class UsersSeeder
{
    private readonly IDbContextFactory<DashopDbContext> _contexts;
    private readonly IPasswordHasher _hasher;
    private readonly SeedOptions _options;

    public UsersSeeder(IDbContextFactory<DashopDbContext> contexts, IPasswordHasher hasher, IOptions<SeedOptions> options)
    {
        _contexts = contexts;
        _hasher = hasher;
        _options = options.Value;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        if (await db.Users.AnyAsync(ct))
        {
            return;
        }

        db.Users.AddRange(SampleUsers());
        await db.SaveChangesAsync(ct);
    }

    private List<User> SampleUsers()
    {
        var hash = _hasher.Hash(_options.InitialPassword);

        User Make(int id, string username, string first, string last, string email, string role, params string[] segments) =>
            new(id, username, first, last, email, hash, [role], [.. segments]);

        return
        [
            Make(1, "israel", "Israel", "Israeli", "israelisrael@gmail.com", Roles.Admin, "Campus", "Labs"),
            Make(2, "operator", "Oren", "Operator", "operator@dashop.local", Roles.Operator, "Campus"),
            Make(3, "dana", "Dana", "Levi", "dana.levi@dashop.local", Roles.Operator, "Labs"),
            Make(4, "eli", "Eli", "Cohen", "eli.cohen@dashop.local", Roles.Operator, "Library"),
            Make(5, "maya", "Maya", "Barak", "maya.barak@dashop.local", Roles.Operator, "Campus", "Library"),
            Make(6, "noam", "Noam", "Shani", "noam.shani@dashop.local", Roles.Operator, "Dorms"),
            Make(7, "tamar", "Tamar", "Golan", "tamar.golan@dashop.local", Roles.Operator, "Labs", "Dorms"),
            Make(8, "yossi", "Yossi", "Mizrahi", "yossi.mizrahi@dashop.local", Roles.Operator, "Campus")
        ];
    }
}
