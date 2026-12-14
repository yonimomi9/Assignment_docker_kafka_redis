using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Dashop.Api.Infrastructure.Database;

public static class SaveExtensions
{
    private const int DuplicateKeyError = 1062;

    /// <summary>
    /// Saves. Two requests can pass the service's "is it taken?" check at the same moment; the unique index stops
    /// the second one, and that becomes a <see cref="DuplicateValueException"/> with the given message.
    /// </summary>
    public static async Task SaveUniqueAsync(this DbContext db, string duplicateMessage, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: DuplicateKeyError })
        {
            throw new DuplicateValueException(duplicateMessage, ex);
        }
    }
}
