using System.IO;
using System.Windows;
using System.Windows.Controls;
using CheckControl.Core.Data;
using CheckControl.Core.Import;
using CheckControl.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace CheckControl.App;

public partial class MainWindow : Window
{
    private readonly CheckControlDbContextFactory _factory;
    private readonly ImportService _importService;

    public MainWindow()
    {
        InitializeComponent();

        var dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CheckControl",
            "checkcontrol.db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        var options = new DbContextOptionsBuilder<CheckControlDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        _factory = new CheckControlDbContextFactory(options);
        _importService = new ImportService(_factory);

        using (var db = _factory.CreateDbContext())
        {
            DbInitializer.EnsureSchema(db);
        }

        TxtDbPath.Text = "БД: " + dbPath;
        RefreshAll();
    }

    private void RefreshAll()
    {
        using var db = _factory.CreateDbContext();

        var packages = db.Packages.AsNoTracking()
            .OrderByDescending(p => p.ImportedAt)
            .ToList();

        var checks = db.Receipts.AsNoTracking()
            .Include(r => r.ImportPackage)
            .OrderByDescending(r => r.SettlementDate)
            .ToList();

        var logs = db.RowLogs.AsNoTracking()
            .Include(l => l.ImportPackage)
            .OrderByDescending(l => l.Id)
            .Take(1000)
            .ToList();

        var selectedId = (GridPackages.SelectedItem as ImportPackage)?.Id;

        GridPackages.ItemsSource = packages;
        GridChecks.ItemsSource = checks;
        GridLogs.ItemsSource = logs;

        if (selectedId is not null)
        {
            GridPackages.SelectedItem = packages.FirstOrDefault(p => p.Id == selectedId);
        }
    }

    private void BtnImport_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите файл с чеками",
            Filter = "Все поддерживаемые (*.xlsx;*.xml;*.csv)|*.xlsx;*.xml;*.csv|" +
                     "Excel (*.xlsx)|*.xlsx|XML (*.xml)|*.xml|CSV (*.csv)|*.csv|Все файлы (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        ImportPath(dialog.FileName);
    }

    private void ImportPath(string path)
    {
        try
        {
            var result = _importService.ImportFile(path);

            if (result.IsDuplicate)
            {
                MessageBox.Show(result.Message, "Повторный импорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else if (!result.Success && result.Errors.Count == 0)
            {
                MessageBox.Show(result.Message, "Импорт", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            TxtStatus.Text = $"{result.FileName}: {result.Message}";
            RefreshAll();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка импорта: " + ex.Message, "CheckControl", MessageBoxButton.OK, MessageBoxImage.Error);
            TxtStatus.Text = "Ошибка импорта: " + ex.Message;
        }
    }

    private void BtnDemo_Click(object sender, RoutedEventArgs e)
    {
        var samples = Path.Combine(AppContext.BaseDirectory, "Samples");
        if (!Directory.Exists(samples))
        {
            MessageBox.Show("Папка Samples не найдена рядом с программой.", "Демо-данные",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var files = Directory.GetFiles(samples)
            .Where(f => f.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
                        || f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                        || f.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (files.Count == 0)
        {
            MessageBox.Show("В папке Samples нет файлов XLSX/XML/CSV.", "Демо-данные",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        foreach (var file in files)
        {
            ImportPath(file);
        }
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e) => RefreshAll();

    private void GridPackages_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridPackages.SelectedItem is not ImportPackage package)
        {
            return;
        }

        using var db = _factory.CreateDbContext();
        GridChecks.ItemsSource = db.Receipts.AsNoTracking()
            .Include(r => r.ImportPackage)
            .Where(r => r.ImportPackageId == package.Id)
            .OrderByDescending(r => r.SettlementDate)
            .ToList();

        TxtStatus.Text =
            $"Пакет «{package.FileName}»: строк {package.TotalRecords}, успешно {package.SuccessRecords}, " +
            $"с замечаниями {package.WarningRecords}, ошибок {package.ErrorRecords}, повторов {package.DuplicateRecords}.";
    }
}
