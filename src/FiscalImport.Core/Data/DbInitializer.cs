using FiscalImport.Core.Import;
using Microsoft.EntityFrameworkCore;

namespace FiscalImport.Core.Data;

/// <summary>Создание схемы БД и первичное наполнение демонстрационными данными.</summary>
public static class DbInitializer
{
    /// <summary>Создаёт файл БД и таблицы, если их ещё нет.</summary>
    public static void EnsureSchema(FiscalDbContext db)
    {
        db.Database.EnsureCreated();
    }

    /// <summary>
    /// Создаёт схему и, если база пуста, импортирует демонстрационные пакеты
    /// (CSV, XML и CSV с ошибочными строками).
    /// </summary>
    public static void Initialize(FiscalDbContext db, IDbContextFactory<FiscalDbContext> factory, bool seedDemo = true)
    {
        EnsureSchema(db);

        if (!seedDemo || db.Packages.Any())
        {
            return;
        }

        var generator = new DemoDataGenerator(factory);
        generator.Generate(seed: 42, packageCount: 3, includeInvalidRows: true);
    }
}
