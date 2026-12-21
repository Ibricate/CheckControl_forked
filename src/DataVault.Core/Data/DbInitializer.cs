using DataVault.Core.Demo;
using Microsoft.EntityFrameworkCore;

namespace DataVault.Core.Data;

/// <summary>Создание схемы БД и демонстрационных пакетов распознавания.</summary>
public static class DbInitializer
{
    /// <summary>Создаёт файл БД и таблицы, если их ещё нет.</summary>
    public static void EnsureSchema(DataVaultDbContext db)
    {
        db.Database.EnsureCreated();
    }

    /// <summary>
    /// Создаёт схему и, если пакетов ещё нет и <paramref name="seedDemo"/> = true,
    /// сохраняет демонстрационные пакеты распознавания.
    /// </summary>
    public static void Initialize(
        DataVaultDbContext db,
        IDbContextFactory<DataVaultDbContext> factory,
        string demoDirectory,
        bool seedDemo = true)
    {
        EnsureSchema(db);

        if (!seedDemo || db.Batches.Any())
        {
            return;
        }

        var generator = new DemoRecognitionGenerator(factory, demoDirectory);
        generator.GenerateInitial();
    }
}
