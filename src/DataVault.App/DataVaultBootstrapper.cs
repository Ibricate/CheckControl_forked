using System.IO;
using DataVault.App.Services;
using DataVault.App.ViewModels;
using DataVault.App.Views;
using DataVault.Core.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DataVault.App;

/// <summary>
/// Точка входа компонента для встраивания в CheckControl или другое WPF-приложение.
/// Не использует <see cref="System.Windows.Application"/>, глобальные ресурсы и культуру.
/// </summary>
public static class DataVaultBootstrapper
{
    /// <summary>
    /// Создаёт ViewModel компонента, при необходимости инициализируя схему БД
    /// и демонстрационные пакеты распознавания.
    /// </summary>
    public static DataVaultViewModel CreateViewModel(DataVaultOptions? options = null)
    {
        options ??= new DataVaultOptions();

        var factory = options.DbContextFactory ?? CreateSqliteFactory(options.DatabasePath);
        var demoDirectory = options.ResolveDemoDirectory();

        if (options.EnsureDatabaseCreated)
        {
            if (options.DbContextFactory is null)
            {
                EnsureDatabaseDirectory(options.DatabasePath);
            }

            using var db = factory.CreateDbContext();
            DbInitializer.Initialize(
                db,
                factory,
                demoDirectory,
                seedDemo: options.SeedDemoOnFirstRun);
        }

        var dialogs = options.DialogService ?? new WpfDataVaultDialogService();
        return new DataVaultViewModel(
            factory,
            dialogs,
            options.DatabasePath,
            options.SamplesDirectory,
            demoDirectory,
            options.AcceptancePolicy);
    }

    /// <summary>
    /// Создаёт готовое представление компонента для вставки в контейнер CheckControl
    /// (например, <c>TabItem.Content</c>, <c>ContentControl.Content</c> или <c>Grid.Children</c>).
    /// </summary>
    public static DataVaultView CreateView(DataVaultOptions? options = null)
    {
        return new DataVaultView(CreateViewModel(options));
    }

    private static IDbContextFactory<DataVaultDbContext> CreateSqliteFactory(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException(
                "Не задан путь к базе данных DataVault (DataVaultOptions.DatabasePath).",
                nameof(databasePath));
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();

        var dbOptions = new DbContextOptionsBuilder<DataVaultDbContext>()
            .UseSqlite(connectionString)
            .Options;
        return new DataVaultDbContextFactory(dbOptions);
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
