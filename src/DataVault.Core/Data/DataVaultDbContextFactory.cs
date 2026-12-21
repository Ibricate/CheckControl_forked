using Microsoft.EntityFrameworkCore;

namespace DataVault.Core.Data;

/// <summary>Фабрика контекстов: каждая операция работает со своим короткоживущим DbContext.</summary>
public sealed class DataVaultDbContextFactory : IDbContextFactory<DataVaultDbContext>
{
    private readonly DbContextOptions<DataVaultDbContext> _options;

    public DataVaultDbContextFactory(DbContextOptions<DataVaultDbContext> options)
    {
        _options = options;
    }

    public DataVaultDbContext CreateDbContext() => new(_options);
}
