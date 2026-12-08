# KrapkaNet.EntityFramework.Migrations

Use this package with any relational EF Core `DbContext` in a web API, console tool, or background service. The context supplies the provider, migrations assembly and history table.

With an existing context, call `HasCurrentSchemaAsync` to check connectivity and whether all migrations known to that context have been applied. A migration CLI can apply pending migrations using EF Core's `MigrateAsync`. Both calls use the context supplied by the caller.

```csharp
using KrapkaNet.EntityFramework.Migrations;
using Microsoft.EntityFrameworkCore;

await using var db = new OrdersDbContext(options);
await db.Database.MigrateAsync(cancellationToken);
bool schemaIsCurrent = await db.Database.HasCurrentSchemaAsync(cancellationToken);
```

For an application using dependency injection, `DbContextMigrations<TContext>` creates and disposes a fresh context scope for each call. For example, an API can use the registered runner to check its database during a readiness probe.

```csharp
services.AddDbContext<OrdersDbContext>(options => options.UseNpgsql(connectionString));
services.AddSingleton<DbContextMigrations<OrdersDbContext>>();
```

The application decides when to check the schema and which deployment step runs migrations. A failed migration propagates an exception to the caller.
