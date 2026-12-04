using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KrapkaNet.EntityFramework.Migrations;

/// <summary>Applies or probes the migrations owned by a registered relational database context.</summary>
public sealed class DbContextMigrations<TContext>(IServiceScopeFactory scopes)
    where TContext : DbContext
{
    /// <summary>Runs pending migrations using the context's configured provider and migration history.</summary>
    public async Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>Checks connectivity and whether all migrations known to this context have been applied.</summary>
    public async Task<bool> HasCurrentSchemaAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        return await db.Database.HasCurrentSchemaAsync(cancellationToken);
    }
}
