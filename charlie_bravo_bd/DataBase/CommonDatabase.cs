using charlie_bravo_bd.DataBase.SQLite;
using CheckControl.Core.Data;
using DataVault.Core.Data;
using FileCheck.Core.Data;
using FiscalImport.Core.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;

namespace charlie_bravo_bd.DataBase;

/// <summary>
/// Общая локальная база CheckControl: один файл SQLite для основного приложения
/// и всех подключённых модулей — Bravo (CheckControl.Core), FileCheck,
/// FiscalImport и DataVault.
/// </summary>
/// <remarks>
/// У каждого модуля остаётся свой <c>DbContext</c>, но все они смотрят в один файл.
/// Чтобы таблицы и индексы не конфликтовали, у модулей есть префиксы:
/// <list type="bullet">
/// <item>Bravo — <c>ImportPackages</c>, <c>Receipts</c>, <c>SourceRequisites</c>, <c>RowLogs</c>;</item>
/// <item>Charlie — <c>Charlie*</c>;</item>
/// <item>FiscalImport — <c>Fiscal*</c>;</item>
/// <item>FileCheck — <c>Validation*</c>;</item>
/// <item>DataVault — <c>DataVault*</c>.</item>
/// </list>
/// Схема создаётся идемпотентно: <c>CREATE ... IF NOT EXISTS</c> и
/// <c>INSERT OR IGNORE</c>, поэтому файл можно открывать повторно и обновлять
/// с предыдущих версий приложения.
/// </remarks>
public static class CommonDatabase
{
    /// <summary>Путь к общей БД: %LOCALAPPDATA%\CheckControl\checkcontrol.db.</summary>
    public static string DatabasePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CheckControl",
        "checkcontrol.db");

    /// <summary>Создаёт параметры подключения к общей БД для контекста модуля.</summary>
    public static DbContextOptions<TContext> CreateOptions<TContext>()
        where TContext : DbContext
    {
        return new DbContextOptionsBuilder<TContext>()
            .UseSqlite($"Data Source={DatabasePath}")
            .Options;
    }

    /// <summary>
    /// Создаёт недостающие таблицы всех модулей и наполняет справочники.
    /// Безопасно вызывать при каждом запуске приложения.
    /// </summary>
    public static void EnsureSchema()
    {
        var directory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using (var bravo = new CheckControlDbContext(CreateOptions<CheckControlDbContext>()))
        {
            EnsureContextSchema(bravo);
            CheckControl.Core.Data.DbInitializer.EnsureSchema(bravo);
        }

        using (var fileCheck = new FileCheckDbContext(CreateOptions<FileCheckDbContext>()))
        {
            EnsureContextSchema(fileCheck);
        }

        using (var fiscal = new FiscalDbContext(CreateOptions<FiscalDbContext>()))
        {
            EnsureContextSchema(fiscal);
        }

        using (var vault = new DataVaultDbContext(CreateOptions<DataVaultDbContext>()))
        {
            EnsureContextSchema(vault);
        }

        using (var charlie = new AppDbContext(CreateOptions<AppDbContext>()))
        {
            EnsureContextSchema(charlie);
        }

        var fileCheckFactory = new FileCheckDbContextFactory(CreateOptions<FileCheckDbContext>());
        FileCheck.Core.Data.DbInitializer.EnsureBuiltInProfiles(fileCheckFactory);

        EnsureCharlieView();
    }

    private static void EnsureContextSchema(DbContext context)
    {
        var script = context.Database.GenerateCreateScript();
        context.Database.ExecuteSqlRaw(MakeIdempotent(script));
    }

    private static string MakeIdempotent(string script)
    {
        return script
            .Replace("CREATE TABLE \"", "CREATE TABLE IF NOT EXISTS \"", StringComparison.Ordinal)
            .Replace("CREATE UNIQUE INDEX \"", "CREATE UNIQUE INDEX IF NOT EXISTS \"", StringComparison.Ordinal)
            .Replace("CREATE INDEX \"", "CREATE INDEX IF NOT EXISTS \"", StringComparison.Ordinal)
            .Replace("INSERT INTO \"", "INSERT OR IGNORE INTO \"", StringComparison.Ordinal);
    }

    /// <summary>Аналитическое представление команды Charlie поверх общих таблиц.</summary>
    private static void EnsureCharlieView()
    {
        using var db = new AppDbContext(CreateOptions<AppDbContext>());
        db.Database.ExecuteSqlRaw(@"
    CREATE VIEW IF NOT EXISTS vw_DailyAnalytics AS
    WITH VatPerReceipt AS (
        SELECT
            ReceiptId,
            COALESCE(SUM(CASE WHEN VatRateId NOT IN (1, 2) THEN AmountKopecks ELSE 0 END), 0) AS VatKopecks
        FROM CharlieReceiptVatAmounts
        GROUP BY ReceiptId
    )
    SELECT
        date(r.IssuedAt) AS ReportDate,
        r.SellerName,
        r.CashboxName,
        r.TaxSystemCode,
        ts.ShortName AS TaxSystemName,
        COUNT(CASE WHEN r.OperationType = 1 THEN 1 END) AS IncomeReceiptsCount,
        COUNT(CASE WHEN r.OperationType = 2 THEN 1 END) AS ReturnReceiptsCount,
        COALESCE(SUM(CASE WHEN r.OperationType = 1 THEN r.TotalAmountKopecks ELSE 0 END), 0) AS GrossIncomeKopecks,
        COALESCE(SUM(CASE WHEN r.OperationType = 2 THEN r.TotalAmountKopecks ELSE 0 END), 0) AS IncomeReturnKopecks,
        COALESCE(SUM(
            CASE
                WHEN r.OperationType = 1 THEN r.TotalAmountKopecks
                WHEN r.OperationType = 2 THEN -r.TotalAmountKopecks
                ELSE 0
            END
        ), 0) AS NetRevenueKopecks,
        COALESCE(SUM(
            CASE
                WHEN r.OperationType = 1 THEN COALESCE(v.VatKopecks, 0)
                WHEN r.OperationType = 2 THEN -COALESCE(v.VatKopecks, 0)
                ELSE 0
            END
        ), 0) AS NetVatKopecks
    FROM CharlieReceipts r
    JOIN CharlieTaxSystems ts ON ts.Code = r.TaxSystemCode
    LEFT JOIN VatPerReceipt v ON v.ReceiptId = r.Id
    GROUP BY date(r.IssuedAt), r.SellerName, r.CashboxName, r.TaxSystemCode, ts.ShortName;
");
    }
}
