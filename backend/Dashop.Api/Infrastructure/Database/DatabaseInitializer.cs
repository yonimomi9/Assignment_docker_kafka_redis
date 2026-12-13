using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Infrastructure.Database;

/// <summary>
/// Prepares the database at startup: migrations, then the seeders. All of it happens while holding one MySQL
/// named lock, so of two replicas that start together only one works at a time. The second one waits, then finds
/// the tables created and filled.
/// </summary>
public sealed class DatabaseInitializer
{
    private const string LockName = "dashop_startup";
    private const int LockWaitSeconds = 120;

    private readonly IDbContextFactory<DashopDbContext> _contexts;
    private readonly UsersSeeder _users;
    private readonly StationsSeeder _stations;
    private readonly MessagesSeeder _messages;

    public DatabaseInitializer(IDbContextFactory<DashopDbContext> contexts, UsersSeeder users, StationsSeeder stations,
        MessagesSeeder messages)
    {
        _contexts = contexts;
        _users = users;
        _stations = stations;
        _messages = messages;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);

        // The lock belongs to this connection, so it stays open until the work is done.
        // If the process dies, MySQL closes the connection and frees the lock.
        await db.Database.OpenConnectionAsync(ct);
        if (await RunLockCommandAsync(db, $"SELECT GET_LOCK('{LockName}', {LockWaitSeconds})", ct) != 1)
        {
            throw new InvalidOperationException($"Could not get the database startup lock in {LockWaitSeconds} seconds.");
        }

        try
        {
            await db.Database.MigrateAsync(ct);
            await _users.SeedAsync(ct);
            await _stations.SeedAsync(ct);
            await _messages.SeedAsync(ct);
        }
        finally
        {
            await RunLockCommandAsync(db, $"SELECT RELEASE_LOCK('{LockName}')", CancellationToken.None);
        }
    }

    private static async Task<long> RunLockCommandAsync(DashopDbContext db, string sql, CancellationToken ct)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = LockWaitSeconds + 10; // longer than the wait inside GET_LOCK
        return Convert.ToInt64(await command.ExecuteScalarAsync(ct));
    }
}
