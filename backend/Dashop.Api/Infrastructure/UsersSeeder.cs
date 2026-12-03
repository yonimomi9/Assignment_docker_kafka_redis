using Dashop.Api.Infrastructure.Options;
using Dashop.Api.Models;
using Microsoft.Extensions.Options;

namespace Dashop.Api.Infrastructure;

/// <summary>Creates users.json with sample users on first run. Does nothing if the file exists.</summary>
public sealed class UsersSeeder
{
    private readonly JsonFileStore<User> _store;
    private readonly IPasswordHasher _hasher;
    private readonly SeedOptions _options;

    public UsersSeeder(JsonFileStore<User> store, IPasswordHasher hasher, IOptions<SeedOptions> options)
    {
        _store = store;
        _hasher = hasher;
        _options = options.Value;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (_store.Exists())
        {
            return;
        }

        var hash = _hasher.Hash(_options.InitialPassword);

        User Make(int id, string username, string first, string last, string email, string role, params string[] segments) =>
            new(id, username, first, last, email, hash, [role], [.. segments]);

        var users = new List<User>
        {
            Make(1, "israel", "Israel", "Israeli", "israelisrael@gmail.com", Roles.Admin, "Campus", "Labs"),
            Make(2, "operator", "Oren", "Operator", "operator@dashop.local", Roles.Operator, "Campus"),
            Make(3, "dana", "Dana", "Levi", "dana.levi@dashop.local", Roles.Operator, "Labs"),
            Make(4, "eli", "Eli", "Cohen", "eli.cohen@dashop.local", Roles.Operator, "Library"),
            Make(5, "maya", "Maya", "Barak", "maya.barak@dashop.local", Roles.Operator, "Campus", "Library"),
            Make(6, "noam", "Noam", "Shani", "noam.shani@dashop.local", Roles.Operator, "Dorms"),
            Make(7, "tamar", "Tamar", "Golan", "tamar.golan@dashop.local", Roles.Operator, "Labs", "Dorms"),
            Make(8, "yossi", "Yossi", "Mizrahi", "yossi.mizrahi@dashop.local", Roles.Operator, "Campus")
        };

        await _store.WriteAllAsync(users, ct);
    }
}
