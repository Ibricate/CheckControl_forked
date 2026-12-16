using Microsoft.EntityFrameworkCore;

namespace CheckControl.Core.Data;

/// <summary>Фабрика контекстов: каждый запрос/импорт работает со своим короткоживущим DbContext.</summary>
public sealed class CheckControlDbContextFactory : IDbContextFactory<CheckControlDbContext>
{
    private readonly DbContextOptions<CheckControlDbContext> _options;

    public CheckControlDbContextFactory(DbContextOptions<CheckControlDbContext> options)
    {
        _options = options;
    }

    public CheckControlDbContext CreateDbContext() => new(_options);
}
