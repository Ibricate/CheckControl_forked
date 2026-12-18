using Microsoft.EntityFrameworkCore;

namespace CheckControl.Core.Data;

/// <summary>Создание схемы локальной базы данных.</summary>
public static class DbInitializer
{
    /// <summary>Создаёт файл БД и таблицы, если их ещё нет.</summary>
    public static void EnsureSchema(CheckControlDbContext db)
    {
        db.Database.EnsureCreated();
    }
}
