using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace KrapkaNet.EntityFramework.Migrations;

public static class DatabaseFacadeExtensions
{
    /// <summary>Checks that the database is reachable and all migrations known to the context have been applied.</summary>
    public static async Task<bool> HasCurrentSchemaAsync(this DatabaseFacade database, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        return await database.CanConnectAsync(cancellationToken)
            && !(await database.GetPendingMigrationsAsync(cancellationToken)).Any();
    }
}
