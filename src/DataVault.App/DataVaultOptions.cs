using System.IO;
using DataVault.App.Services;
using DataVault.Core.Data;
using DataVault.Core.Recognition;
using Microsoft.EntityFrameworkCore;

namespace DataVault.App;

/// <summary>
/// Параметры подключения компонента сохранения распознанных данных. Хост-приложение
/// CheckControl может переопределить путь к БД, каталоги примеров/демо, фабрику контекста,
/// сервис диалогов и политику приёма записей. Значения по умолчанию рассчитаны на автономный запуск.
/// </summary>
public sealed class DataVaultOptions
{
    /// <summary>Путь к файлу SQLite. Используется также для отображения в строке состояния.</summary>
    public string DatabasePath { get; set; } = DefaultDatabasePath;

    /// <summary>Каталог с примерами результатов распознавания для начальной папки диалога.</summary>
    public string SamplesDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "Samples");

    /// <summary>
    /// Каталог для демонстрационных файлов. Если не задан — подкаталог <c>demo</c>
    /// рядом с файлом БД.
    /// </summary>
    public string? DemoDirectory { get; set; }

    /// <summary>
    /// Создавать схему БД (EnsureCreated) и при необходимости наполнять демо-данными при создании ViewModel.
    /// Установите <c>false</c>, если CheckControl сам управляет схемой и миграциями.
    /// </summary>
    public bool EnsureDatabaseCreated { get; set; } = true;

    /// <summary>
    /// Выполнять демонстрационное сохранение в пустой БД. По умолчанию выключено:
    /// демо-режим включает только автономный демонстрационный хост.
    /// </summary>
    public bool SeedDemoOnFirstRun { get; set; }

    /// <summary>
    /// Политика приёма распознанных записей. По умолчанию: уверенность не ниже 0,80,
    /// обязательные ФД, ФПД, ФН, ККТ, ИНН, дата, операция и сумма, дубликаты пропускаются.
    /// </summary>
    public RecordAcceptancePolicy AcceptancePolicy { get; set; } = new();

    /// <summary>
    /// Готовая фабрика контекста БД (например, из DI CheckControl). Если не задана,
    /// компонент создаёт собственный SQLite-контекст по <see cref="DatabasePath"/>.
    /// </summary>
    public IDbContextFactory<DataVaultDbContext>? DbContextFactory { get; set; }

    /// <summary>Реализация диалогов. По умолчанию — стандартные WPF-диалоги.</summary>
    public IDataVaultDialogService? DialogService { get; set; }

    /// <summary>Путь по умолчанию: %LOCALAPPDATA%\DataVault\datavault.db.</summary>
    public static string DefaultDatabasePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DataVault",
        "datavault.db");

    /// <summary>Каталог демонстрационных файлов с учётом настроек.</summary>
    public string ResolveDemoDirectory()
    {
        if (!string.IsNullOrWhiteSpace(DemoDirectory))
        {
            return DemoDirectory;
        }

        var databaseDirectory = Path.GetDirectoryName(Path.GetFullPath(DatabasePath));
        return Path.Combine(
            string.IsNullOrEmpty(databaseDirectory) ? AppContext.BaseDirectory : databaseDirectory,
            "demo");
    }
}
