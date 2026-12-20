using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace CheckControl.Core.Data;

/// <summary>Создание и обновление схемы локальной базы данных.</summary>
public static class DbInitializer
{
    private static readonly (string Name, string SqlType)[] RequiredReceiptColumns =
    {
        ("FiscalDocType", "TEXT NULL"),
        ("ShiftNumber", "INTEGER NULL"),
        ("ShopName", "TEXT NULL"),
        ("CashRegisterName", "TEXT NULL"),
        ("SettlementAddress", "TEXT NULL"),
        ("CashierName", "TEXT NULL"),
        ("CashierInn", "TEXT NULL")
    };

    /// <summary>Создаёт файл БД и таблицы, а также добавляет недостающие колонки в существующую БД.</summary>
    public static void EnsureSchema(CheckControlDbContext db)
    {
        db.Database.EnsureCreated();
        EnsureReceiptColumns(db);
    }

    private static void EnsureReceiptColumns(CheckControlDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        var shouldClose = connection.State != System.Data.ConnectionState.Open;
        if (shouldClose)
        {
            connection.Open();
        }

        try
        {
            var existingColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info('Receipts');";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    existingColumns.Add(reader.GetString(1));
                }
            }

            if (existingColumns.Count == 0)
            {
                return;
            }

            foreach (var (name, sqlType) in RequiredReceiptColumns)
            {
                if (!existingColumns.Contains(name))
                {
                    using var alterCmd = connection.CreateCommand();
                    alterCmd.CommandText = $"ALTER TABLE Receipts ADD COLUMN {name} {sqlType};";
                    alterCmd.ExecuteNonQuery();
                }
            }

            using var indexCmd = connection.CreateCommand();
            indexCmd.CommandText = "CREATE INDEX IF NOT EXISTS IX_Receipts_CashierInn ON Receipts (CashierInn);";
            indexCmd.ExecuteNonQuery();
        }
        finally
        {
            if (shouldClose)
            {
                connection.Close();
            }
        }
    }
}
