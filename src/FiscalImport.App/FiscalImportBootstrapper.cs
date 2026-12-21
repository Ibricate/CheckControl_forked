using System.IO;
using FiscalImport.App.Services;
using FiscalImport.App.ViewModels;
using FiscalImport.App.Views;
using FiscalImport.Core.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FiscalImport.App;

/// <summary>
/// Точка входа компонента для встраивания в CheckControl или другое WPF-приложение.
/// Не использует <see cref="System.Windows.Application"/>, глобальные ресурсы и культуру.
/// </summary>
public static class FiscalImportBootstrapper
{
    /// <summary>
    /// Создаёт ViewModel компонента, при необходимости инициализируя схему БД.
    /// </summary>
    public static FiscalImportViewModel CreateViewModel(FiscalImportOptions? options = null)
    {
        options ??= new FiscalImportOptions();

        var factory = options.DbContextFactory ?? CreateSqliteFactory(options.DatabasePath);

        if (options.EnsureDatabaseCreated)
        {
            if (options.DbContextFactory is null)
            {
                EnsureDatabaseDirectory(options.DatabasePath);
            }

            using var db = factory.CreateDbContext();
            DbInitializer.Initialize(db, factory, options.SeedDemoOnFirstRun);
        }

        var dialogs = options.DialogService ?? new WpfDialogService();
        return new FiscalImportViewModel(factory, dialogs, options.DatabasePath, options.SamplesDirectory);
    }

    /// <summary>
    /// Создаёт готовое представление компонента для вставки в контейнер CheckControl
    /// (например, <c>TabItem.Content</c>, <c>ContentControl.Content</c> или <c>Grid.Children</c>).
    /// </summary>
    public static FiscalImportView CreateView(FiscalImportOptions? options = null)
    {
        return new FiscalImportView(CreateViewModel(options));
    }

    private static IDbContextFactory<FiscalDbContext> CreateSqliteFactory(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException(
                "Не задан путь к базе данных FiscalImport (FiscalImportOptions.DatabasePath).",
                nameof(databasePath));
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();

        var dbOptions = new DbContextOptionsBuilder<FiscalDbContext>()
            .UseSqlite(connectionString)
            .Options;
        return new FiscalDbContextFactory(dbOptions);
    }

    private static void EnsureDatabaseDirectory(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
