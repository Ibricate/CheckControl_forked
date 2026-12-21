using charlie_bravo_bd.DataBase;
using DataVault.App;
using FileCheck.App;
using FiscalImport.App;
using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace charlie_bravo_bd;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Contains("--self-test", StringComparer.OrdinalIgnoreCase))
        {
            RunSelfTest();
            return;
        }

        try
        {
            CommonDatabase.EnsureSchema();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Ошибка при инициализации общей базы данных:\n{ex.Message}",
                "Критическая ошибка БД",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    /// <summary>
    /// Служебный режим для проверки интеграции без ручного запуска окна:
    /// создаёт схему общей БД и поднимает ViewModel всех модулей.
    /// </summary>
    private static void RunSelfTest()
    {
        var logPath = Path.Combine(Path.GetDirectoryName(CommonDatabase.DatabasePath)!, "self-test.log");

        try
        {
            CommonDatabase.EnsureSchema();

            var samples = Path.Combine(AppContext.BaseDirectory, "Samples");

            _ = FileCheckBootstrapper.CreateViewModel(new FileCheckOptions
            {
                DatabasePath = CommonDatabase.DatabasePath,
                SamplesDirectory = Path.Combine(samples, "FileCheck"),
                EnsureDatabaseCreated = false,
                SeedBuiltInProfiles = false,
                SeedDemoOnFirstRun = false
            });

            _ = FiscalImportBootstrapper.CreateViewModel(new FiscalImportOptions
            {
                DatabasePath = CommonDatabase.DatabasePath,
                SamplesDirectory = samples,
                EnsureDatabaseCreated = false,
                SeedDemoOnFirstRun = false
            });

            _ = DataVaultBootstrapper.CreateViewModel(new DataVaultOptions
            {
                DatabasePath = CommonDatabase.DatabasePath,
                SamplesDirectory = Path.Combine(samples, "DataVault"),
                EnsureDatabaseCreated = false,
                SeedDemoOnFirstRun = false
            });

            File.WriteAllText(logPath, $"SELF-TEST OK{Environment.NewLine}DB: {CommonDatabase.DatabasePath}");
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
                File.WriteAllText(logPath, "SELF-TEST FAILED" + Environment.NewLine + ex);
            }
            catch
            {
                // Если не удалось записать лог, код возврата всё равно сообщит о сбое.
            }

            Environment.Exit(1);
        }
    }
}
