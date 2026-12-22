> **Интеграция в charlie_bravo_bd.** Модуль включён в общее решение и работает в общей БД `%LOCALAPPDATA%\CheckControl\checkcontrol.db`. Таблицы модуля имеют префикс (`Validation*` / `Fiscal*` / `DataVault*`) и не конфликтуют с таблицами остальных модулей. Разделы про отдельный Host и отдельный файл БД ниже относятся к исходному автономному репозиторию.

# DataVault — компонент сохранения корректно распознанных данных (WPF, .NET 10)

Функциональный компонент для будущего WPF-приложения **CheckControl**: приём результатов распознавания фискальных чеков (JSON, CSV, программная передача из модуля распознавания), проверка записей по политике приёма, сохранение **только корректно распознанных** записей в локальную базу SQLite и хранение истории пакетов с замечаниями по отклонённым записям и дубликатам.

Компонент спроектирован для встраивания в общее приложение:

- `DataVault.Core` — библиотека без зависимостей от WPF: модели, EF Core (SQLite), чтение JSON/CSV, проверка записей, сервис сохранения, генератор демо-данных.
- `DataVault.App` — WPF-библиотека компонента: `DataVaultView` (`UserControl`), `DataVaultViewModel`, локальные стили, конвертеры и диалоги. Не содержит собственного `App.xaml`, не изменяет ресурсы, культуру или обработчики исключений приложения-хоста.
- `DataVault.Host` — только автономная демонстрационная оболочка для отдельного запуска и проверки. В CheckControl не переносится.

## Возможности

- Импорт результатов распознавания из **JSON** (объект с массивом `records`/`items`/`documents`/`results`, корневой массив или одиночный объект) и **CSV** (разделитель `;`, табуляция или `,`; кавычки; кодировки UTF-8, UTF-16, UTF-32, Windows-1251). XML не поддерживается.
- Сопоставление русских и английских имён полей (ФД, ФПД, ФН, ККТ, ИНН, наименование, дата расчёта, тип операции, суммы, СНО, уверенность) по основному имени и синонимам.
- Политика приёма записей: обязательные поля, форматы ФД/ФПД/ФН/ККТ/ИНН, разбор дат и сумм, допустимые типы операций, порог уверенности распознавания (по умолчанию 80 %). Необязательные поля сохраняются, если указаны.
- **Сохраняются только корректно распознанные записи.** Отклонённые записи в БД не попадают, причины фиксируются в замечаниях пакета. Повторные фискальные документы (тот же ФН + номер ФД + ФПД) пропускаются как дубликаты с предупреждением.
- Дополнительные (нераспознанные) поля записи сохраняются как JSON, исходный фрагмент распознавания — с ограничением длины.
- Три вкладки: «Записи» (таблица сохранённых записей с поиском и карточкой реквизитов), «Пакеты» (история импорта, карточка пакета и таблица замечаний), «Схема данных» (дерево по метаданным EF Core).
- Сводные карточки: «Пакетов», «Сохранено записей», «Отклонено», «Дубликатов», «Сумма сохранённого».
- Демо-данные: первичный набор из 4 пакетов в пустой БД (JSON, CSV, дубликаты, полностью некорректный); кнопка «Демо-данные» добавляет ещё один пакет из 5 записей (3 корректные, 1 с низкой уверенностью, 1 с ошибкой суммы).
- Перетаскивание файлов JSON/CSV в область компонента, горячие клавиши `Ctrl+O` и `F5`.

## Структура решения

```
DataVault.slnx
docs/schema.sql                          DDL, сгенерированный EF Core
src/
  DataVault.Core/                        библиотека без WPF: модели, EF Core, проверка и сохранение
    Models/                              RecognitionBatch, RecognizedRecord, RecognitionIssue, RecognitionDraft,
                                         RecognitionBatchInput, перечисления, RecognitionDisplay
    Data/                                DataVaultDbContext, фабрика контекста, DbInitializer
    Recognition/                         FieldAliases, RecordAcceptancePolicy, RecognizedRecordValidator,
                                         RecognitionImportReader, TextFileDecoder, CsvFileReader,
                                         RecognitionValueParser
    Storage/                             DataVaultService, RecognitionBatchResult, DataVaultStats
    Demo/                                DemoRecognitionGenerator: демо-файлы и их сохранение
  DataVault.App/                         WPF-библиотека компонента (net10.0-windows)
    DataVaultOptions.cs                  настройки подключения для хоста
    DataVaultBootstrapper.cs             точка входа: CreateView / CreateViewModel
    Themes/Styles.xaml                   палитра и стили (подключаются локально во View)
    Views/DataVaultView.xaml(.cs)        UserControl компонента, 3 вкладки
    ViewModels/                          DataVaultViewModel, DataVaultSchemaNodes
    Infrastructure/                      DataVaultObservableObject, DataVaultRelayCommand, DataVaultAsyncRelayCommand,
                                         DataVaultConverters
    Services/                            IDataVaultDialogService, WpfDataVaultDialogService
  DataVault.Host/                        демо-хост для автономного запуска (не часть CheckControl)
    App.xaml(.cs)                        минимальная оболочка: окно + DataVaultView, режим --self-test
    Samples/                             3 примера результатов распознавания (JSON, CSV)
```

## Запуск демо-хоста

Требования: Windows, .NET SDK 10.0, доступ к NuGet (пакет `Microsoft.EntityFrameworkCore.Sqlite` 10.0.16).

```powershell
dotnet build DataVault.slnx
dotnet run --project src/DataVault.Host
```

Собранный демо-хост: `src/DataVault.Host/bin/Debug/net10.0-windows/DataVault.exe`.

При первом запуске демо-хост создаёт БД `%LOCALAPPDATA%\DataVault\datavault.db` и сохраняет в неё 4 демонстрационных пакета (файлы результатов распознавания записываются в `%LOCALAPPDATA%\DataVault\demo`).

Служебный режим для дымового теста — открыть окно, дождаться загрузки данных (есть сохранённые записи, не менее 4 пакетов, 3 таблицы схемы) и закрыться с кодом 0 (код 2 — данные не загружены, 1 — ошибка запуска):

```powershell
src\DataVault.Host\bin\Debug\net10.0-windows\DataVault.exe --self-test
```

## Интеграция в CheckControl

Компонент подключается ссылкой на проект `src/DataVault.App/DataVault.App.csproj` (Core подтянется транзитивно). Проект `DataVault.Host` в решение CheckControl добавлять не нужно.

Минимальное встраивание:

```csharp
using DataVault.App;

var options = new DataVaultOptions
{
    DatabasePath = Path.Combine(dataDirectory, "DataVault", "datavault.db"),
    SamplesDirectory = samplesDirectory,       // необязательно
    DemoDirectory = null,                      // по умолчанию <папка БД>\demo
    EnsureDatabaseCreated = true,              // false — если CheckControl уже создал схему БД
    SeedDemoOnFirstRun = false                 // демо-данные в продукте не нужны (значение по умолчанию)
};

DataVaultView view = DataVaultBootstrapper.CreateView(options);
// view можно поместить в TabItem.Content, ContentControl.Content, Grid.Children и т. п.
```

Для DI-сценария (свой контекст, свои диалоги, собственный владелец окон):

```csharp
using DataVault.App.Services;
using DataVault.App.ViewModels;
using DataVault.App.Views;
using DataVault.Core.Data;

var viewModel = new DataVaultViewModel(
    dbContextFactory,       // IDbContextFactory<DataVaultDbContext>
    dialogService,          // IDataVaultDialogService (например, new WpfDataVaultDialogService(() => hostWindow))
    dbPath,
    samplesDirectory,
    demoDirectory,          // каталог демо-файлов
    acceptancePolicy);      // RecordAcceptancePolicy (null — политика по умолчанию)
var view = new DataVaultView(viewModel);
```

Если компонент размещён не в `Application.Current.MainWindow`, владельца диалогов можно задать явно: `new WpfDataVaultDialogService(() => Window.GetWindow(hostElement))`. При `EnsureDatabaseCreated = false` бутстраппер не создаёт схему и не наполняет демо-данные: CheckControl должен подготовить таблицы до создания ViewModel. Готовые `DataVaultOptions.DbContextFactory` и `DataVaultOptions.DialogService` также можно передать в `DataVaultBootstrapper.CreateViewModel/CreateView`.

Серверную логику можно использовать без WPF и без ViewModel — например, напрямую из модуля распознавания CheckControl:

```csharp
using DataVault.Core.Models;
using DataVault.Core.Recognition;
using DataVault.Core.Storage;

var service = new DataVaultService(factory);          // factory: IDbContextFactory<DataVaultDbContext>

var input = new RecognitionBatchInput
{
    SourceName = "Распознавание CheckControl",
    Format = RecognitionSourceFormat.Manual,
    RecognizerName = "CheckControl OCR",
    RecognizerVersion = "1.0",
    Records =
    {
        new RecognitionDraft
        {
            RecordNumber = 1,
            Confidence = 0.96,
            DocumentNumber = "52001",
            FiscalSign = "1234567890",
            FiscalDriveNumber = "9960440301234567",
            KktRegNumber = "0001234567890123",
            Inn = "7701234567",
            BuyerName = "ООО «Ромашка»",
            ReceiptDate = "18.12.2026 10:25",
            OperationType = "Приход",
            Total = "1250,50",
            Cash = "1250,50",
            Electronic = "0",
            Vat = "208,42",
            TaxSystem = "УСН"
        }
    }
};

var preview = service.PreviewBatch(input);            // проверка без записи в БД
var result = service.SaveBatch(input);                // сохраняются только корректные записи
// result.BatchId, result.AcceptedRecords, result.RejectedRecords, result.DuplicateRecords, result.Issues

var records = service.GetRecords("Ромашка");          // сохранённые записи с поиском
```

При создании `DataVaultService` можно передать собственную `RecordAcceptancePolicy` (порог уверенности, обязательность полей, допустимые суммы, ограничения длины JSON).

### Правила совместимости

- **Нет своего `Application`.** В `DataVault.App` отсутствуют `App.xaml` и класс `App`; компонент не перехватывает `DispatcherUnhandledException` и не управляет `ShutdownMode`.
- **Нет глобальных ресурсов.** `Themes/Styles.xaml` и конвертеры подключаются в `DataVaultView.Resources`, поэтому не конфликтуют с ключами ресурсов CheckControl и других модулей.
- **Нет изменения культуры.** Компонент не меняет `CultureInfo.DefaultThreadCurrentCulture` и `FrameworkElement.LanguageProperty`. Представление использует `Language="ru-RU"`, а модели форматируют даты, суммы и уверенность через `RecognitionDisplay.Culture` (ru-RU), поэтому вид не зависит от культуры хоста.
- **Уникальные имена типов.** Публичные типы ядра (`DataVaultService`, `DataVaultDbContext`, `RecognitionBatch`, `RecognizedRecord` и др.) и инфраструктуры приложения (`DataVaultViewModel`, `DataVaultObservableObject`, `DataVaultRelayCommand`, `WpfDataVaultDialogService`, конвертеры `DataVault*Converter`) не пересекаются с типами других модулей CheckControl, включая FileCheck.
- **Изолированная БД.** По умолчанию компонент использует отдельный файл `%LOCALAPPDATA%\DataVault\datavault.db`; таблицы `DataVaultBatches`, `DataVaultRecords`, `DataVaultIssues` не пересекаются с таблицами CheckControl. При передаче собственной `IDbContextFactory<DataVaultDbContext>` хост отвечает за отсутствие конфликтов имён таблиц в общей БД.
- **Собственный `UserControl`.** `DataVaultView` не ссылается на `Application.Current.MainWindow` (кроме определения владельца стандартных диалогов в `WpfDataVaultDialogService`) и принимает `DataVaultViewModel` через конструктор; `DataContext` задаётся самим представлением.
- **Настройки по умолчанию безопасны для продукта.** `SeedDemoOnFirstRun` по умолчанию `false`; демо-режим включает только `DataVault.Host`.

## База данных

Файл БД: `%LocalAppData%\DataVault\datavault.db` (SQLite). Схема создаётся через `Database.EnsureCreated()` при запуске; актуальный DDL лежит в [`docs/schema.sql`](docs/schema.sql).

```mermaid
erDiagram
    DataVaultBatches ||--o{ DataVaultRecords : "1 : N  BatchId (CASCADE)"
    DataVaultBatches ||--o{ DataVaultIssues : "1 : N  BatchId (CASCADE)"

    DataVaultBatches {
        int Id PK
        string SourceName
        string SourcePath "nullable"
        string Format "Json | Csv | Manual | Demo"
        datetime RecognizedAt
        datetime ImportedAt
        string RecognizerName "nullable"
        string RecognizerVersion "nullable"
        string Comment "nullable"
        string SourceHash "nullable, SHA-256"
        int TotalRecords
        int AcceptedRecords
        int RejectedRecords
        int DuplicateRecords
        string Status "Saved | PartiallySaved | Rejected"
    }

    DataVaultRecords {
        int Id PK
        int BatchId FK
        int RecordNumber "номер в исходном результате"
        long DocumentNumber "номер ФД"
        string FiscalSign "ФПД, ровно 10 цифр"
        string FiscalDriveNumber "ФН, 10–16 цифр"
        string KktRegNumber "рег. номер ККТ, 14–16 цифр"
        string Inn "ИНН, 10 или 12 цифр"
        string BuyerName "nullable"
        datetime ReceiptDate
        string OperationType
        decimal Total
        decimal Cash "nullable"
        decimal Electronic "nullable"
        decimal Vat "nullable"
        string TaxSystem "nullable"
        double Confidence "0–1"
        string SourceFileName "nullable"
        string RawPayload "nullable, до 4000 символов"
        string ExtraJson "nullable, JSON до 8000 символов"
        datetime SavedAt
    }

    DataVaultIssues {
        int Id PK
        int BatchId FK
        string Severity "Error | Warning"
        string Scope "Batch | Record"
        string Code
        int RecordNumber "nullable"
        string FieldName "nullable"
        string Value "nullable"
        string Message
        int SortOrder
    }
```

### Назначение таблиц

| Таблица | Назначение | Ключевые особенности |
|---|---|---|
| `DataVaultBatches` | Пакет распознавания: один импортированный файл или один вызов API | Источник, путь, формат, даты распознавания и импорта, распознаватель, комментарий, SHA-256 файла, счётчики «всего / сохранено / отклонено / дубликатов», статус; индексы по датам, статусу и формату |
| `DataVaultRecords` | Только корректно распознанные записи | `BatchId → DataVaultBatches.Id` с `ON DELETE CASCADE`; уникальный индекс `UX_DataVaultRecords_FiscalIdentity` по `(FiscalDriveNumber, DocumentNumber, FiscalSign)`; индексы по пакету, дате расчёта, дате сохранения, ИНН и ККТ |
| `DataVaultIssues` | Причины отклонения записей и предупреждения | `BatchId → DataVaultBatches.Id` с `ON DELETE CASCADE`; важность, область (`Batch`/`Record`), код, номер записи, поле, значение, текст, порядок вывода; индексы по пакету, важности и коду |

Перечисления (`Format`, `Status`, `Severity`, `Scope`) хранятся в БД строками. Денежные значения (`decimal`) в SQLite сохраняются как `TEXT`, даты — как `TEXT`. Записи и замечания принадлежат пакету и удаляются каскадно при удалении пакета (в интерфейсе — кнопка «Удалить пакет»). Кнопка «Очистить базу» удаляет все пакеты, записи и замечания.

## Форматы результатов распознавания

Формат файла определяется по расширению: `.json` — JSON; `.csv`, `.txt`, `.tsv` — CSV; для прочих расширений — по первому значимому символу (`{` или `[` — JSON; `<` — ошибка «XML не поддерживается»; иначе CSV). Если файл не найден, не удалось разобрать JSON/CSV или формат не поддерживается, импорт этого файла завершается ошибкой чтения, пакет в БД не создаётся.

### JSON

- Корень — объект с массивом записей в поле `records` (также принимаются `items`, `documents`, `results`), корневой массив записей или одиночный объект записи.
- Необязательные метаданные пакета в корневом объекте: `sourceName` (также `source`, `name`), `recognizerName` (`recognizer`, `engine`), `recognizerVersion` (`version`), `recognizedAt` (`dateTime`), `comment` (`description`).
- Допускаются комментарии `//` и висячие запятые. Некорректный JSON — ошибка чтения файла.
- Поля записи сопоставляются по именам и синонимам (см. таблицу ниже). Нераспознанные поля сохраняются в `DataVaultRecords.ExtraJson` как JSON-объект (не более 50 полей, значение каждого — до 1000 символов, итоговый JSON — до 8000 символов; при превышении сохраняется маркер `_truncated`).
- Исходный JSON-объект записи сохраняется в `RawPayload` (до 4000 символов).
- Если `recordNumber`/`Номер` не указан или не положителен, номер записи присваивается по порядку (1, 2, …).

### CSV

- Первая непустая строка — заголовки; каждая следующая непустая строка — запись. Пустые строки пропускаются.
- Разделитель определяется автоматически по первой непустой строке: `;`, табуляция или `,`.
- Поддерживаются кавычки, удвоенные кавычки внутри значений и многострочные значения в кавычках. Незакрытая кавычка — ошибка чтения.
- Кодировка: BOM UTF-8 / UTF-16 / UTF-32, иначе строгий UTF-8, при ошибке — Windows-1251. Нулевые символы в тексте — ошибка чтения (двоичный файл).
- Заголовок сопоставляется с полями по имени и синонимам (без учёта регистра, пробелов, знаков и `ё/е`). Несколько колонок с одним и тем же полем перезаписывают друг друга (используется последняя).
- Неизвестные колонки с непустым значением сохраняются в `ExtraJson` (как строки).
- Метаданные пакета (распознаватель, комментарий, SHA-256) в CSV отсутствуют; дата распознавания — время импорта, путь к файлу и SHA-256 вычисляются при чтении.
- Исходный фрагмент записи (`RawPayload`) для CSV не формируется.

### Сопоставление полей

Имена нормализуются: нижний регистр, удаляются пробелы и знаки, `ё → е`. Распознаются русские и английские варианты:

| Поле | Примеры имён и синонимов |
|---|---|
| `DocumentNumber` (номер ФД) | `НомерФД`, `ФД`, `Номер документа`, `Номер документа ФД`, `FD`, `Fd`, `DocumentNumber`, `FiscalDocumentNumber`, `DocNumber` |
| `FiscalSign` (ФПД) | `ФПД`, `ФискальныйПризнак`, `Фискальный признак`, `Фискальный признак документа`, `FPD`, `FiscalSign` |
| `FiscalDriveNumber` (ФН) | `ФН`, `НомерФН`, `Номер фискального накопителя`, `FN`, `FiscalDriveNumber` |
| `KktRegNumber` (рег. номер ККТ) | `ККТ`, `РегНомер`, `РегНомерККТ`, `Рег. номер ККТ`, `Регистрационный номер ККТ`, `KKT`, `KktRegNumber`, `RegistrationNumber` |
| `Inn` (ИНН) | `ИНН`, `ИНН пользователя`, `INN`, `Inn`, `TaxpayerInn` |
| `BuyerName` (наименование) | `Наименование`, `Покупатель`, `Наименование пользователя`, `Name`, `Buyer`, `BuyerName`, `TaxpayerName` |
| `ReceiptDate` (дата расчёта) | `Дата`, `ДатаРасчета`, `Дата расчета`, `Дата и время расчета`, `DateTime`, `ReceiptDate`, `Date` |
| `OperationType` (тип операции) | `Тип`, `ТипОперации`, `Тип операции`, `ПризнакРасчета`, `Признак расчета`, `Operation`, `OperationType` |
| `Total` (итог) | `Сумма`, `СуммаРасчета`, `Сумма расчета`, `Итог`, `Sum`, `Total` |
| `Cash` (наличными) | `Наличными`, `Наличные`, `Cash`, `CashSum` |
| `Electronic` (безналичными) | `Безналичными`, `Безнал`, `Электронными`, `Electronic`, `ElectronicSum` |
| `Vat` (НДС) | `НДС`, `СуммаНДС`, `Сумма НДС`, `VAT`, `Vat`, `VatSum` |
| `TaxSystem` (СНО) | `СНО`, `СистемаНалогообложения`, `Система налогообложения`, `TaxSystem`, `TaxationSystem` |
| `Confidence` (уверенность) | `Уверенность`, `Достоверность`, `Confidence`, `Score`, `Probability` |
| `RecordNumber` (номер записи) | `Номер`, `№`, `RecordNumber`, `Row`, `Index` |
| `SourceFileName` | `Файл`, `ИмяФайла`, `SourceFile`, `FileName` |
| `RawPayload` | `ИсходныйТекст`, `Исходный текст`, `Raw`, `RawPayload`, `RawText`, `Original` |

### Разбор значений

- **Номер ФД** — целое число от 1 до 999 999 999 (только ASCII-цифры).
- **ФПД** — ровно 10 ASCII-цифр.
- **ФН** — 10–16 ASCII-цифр.
- **Рег. номер ККТ** — 14–16 ASCII-цифр.
- **ИНН** — ровно 10 или 12 ASCII-цифр.
- **Дата расчёта** — `dd.MM.yyyy[ HH:mm[:ss]]`, `d.M.yyyy[ H:mm[:ss]]`, `dd.MM.yyyyTHH:mm[:ss]`, `yyyy-MM-dd[THH:mm[:ss[.fff]]]`, `yyyy-MM-dd HH:mm[:ss]`, `dd/MM/yyyy`, `MM/dd/yyyy` (с временем и без), а также дополнительные варианты через `ru-RU` и инвариантную культуру.
- **Денежные суммы** — `1234.56`, `1234,56`, `1 234,56`, `1,234.56`, `1 234.56`, с символами `₽`, `руб.`, `руб`, `RUB` и без них; неразрывные и обычные пробелы удаляются. Если указаны и точка, и запятая, разделителем дробной части считается последний из них.
- **Уверенность** — `0.97`, `0,97`, `97 %`, `97%`. Если поле не задано вовсе, уверенность считается равной `1.0` (запись не отклоняется по порогу). Неразборчивое значение приводит к `-1` и ошибке `FIELD_RANGE`.
- **Тип операции** — без учёта регистра: `Приход`, `Возврат прихода` (и краткий вариант `Возврат приход`), `Расход`, `Возврат расхода`, `Income`, `Expense`, `Income refund`, `Expense refund`, а также коды `1`–`4` (1 — приход, 2 — возврат прихода, 3 — расход, 4 — возврат расхода; в интерфейсе отображаются понятным названием).
- В CSV и JSON значения могут быть строками или числами (числа приводятся к строке и разбираются по тем же правилам).

### Политика приёма записей

Политика `RecordAcceptancePolicy` задаётся в `DataVaultOptions.AcceptancePolicy` или передаётся в `DataVaultService`/`DataVaultViewModel`. Значения по умолчанию:

| Параметр | По умолчанию | Назначение |
|---|---|---|
| `MinimumConfidence` | `0.80` | Минимальная уверенность распознавания (0–1) |
| `RejectLowConfidence` | `true` | Отклонять записи ниже порога; `false` — сохранять с предупреждением `LOW_CONFIDENCE` |
| `RequireInn` | `true` | Требовать ИНН пользователя |
| `RequireKkt` | `true` | Требовать рег. номер ККТ |
| `RequireBuyerName` | `false` | Требовать наименование покупателя |
| `MinimumTotal` | `0.01` | Минимальная итоговая сумма |
| `MaximumTotal` | `999 999 999 999` | Максимальная итоговая сумма (для итога и сумм наличных/безналичных/НДС) |
| `MaxRawPayloadLength` | `4000` | Максимальная длина сохраняемого исходного фрагмента |
| `MaxExtraJsonLength` | `8000` | Максимальная длина JSON дополнительных полей |

Итоговая сумма, тип операции, дата расчёта, ФД, ФПД и ФН обязательны всегда. Наименование покупателя (до 300 символов) и СНО (до 100 символов) — необязательны, если указаны. Суммы наличных, безналичных и НДС необязательны; если указаны — проверяются на диапазон `0 … MaximumTotal`. Если одновременно указаны итог, наличные и безналичные и их сумма расходится с итогом более чем на `0,02`, запись сохраняется с предупреждением `SUM_MISMATCH`.

Дубликаты определяются по тройке **ФН + номер ФД + ФПД** (уникальный индекс в БД и проверка в `DataVaultService`). Документ, уже сохранённый ранее, и повтор внутри одного пакета пропускаются и учитываются в счётчике `DuplicateRecords`; в замечаниях появляются предупреждения `DUPLICATE_RECORD` или `DUPLICATE_IN_BATCH`.

Пакет сохраняется всегда, даже если все записи отклонены или оказались дубликатами: это позволяет видеть историю импорта и причины отказа. Запись не попадает в `DataVaultRecords`, если у неё есть хотя бы одна ошибка (`Error`); предупреждения (`Warning`) сохранению не мешают.

## Статусы и коды замечаний

Итоговый статус пакета (`RecognitionBatch.Status`):

- `Saved` («Сохранён») — все записи корректны и сохранены, отклонённых и дубликатов нет;
- `PartiallySaved` («Сохранён частично») — часть записей сохранена, есть отклонённые и/или дубликаты;
- `Rejected` («Отклонён») — не сохранено ни одной записи (пустой пакет, все записи отклонены или оказались дубликатами).

| Код | Важность | Область | Когда возникает |
|---|---|---|---|
| `BATCH_EMPTY` | Ошибка | Пакет | В результате распознавания нет ни одной записи |
| `FIELD_EMPTY` | Ошибка | Запись | Не заполнено обязательное поле: ФД, ФПД, ФН, ККТ, ИНН, дата расчёта, тип операции или итоговая сумма |
| `FIELD_TYPE` | Ошибка | Запись | Неверный формат или тип: номер ФД, ФПД, ФН, ККТ, ИНН, дата расчёта, сумма (итог, наличные, безналичные, НДС) |
| `FIELD_RANGE` | Ошибка | Запись | Число вне диапазона: итог меньше `MinimumTotal` или больше `MaximumTotal`; суммы наличных/безналичных/НДС отрицательны или больше максимума; уверенность не в диапазоне 0–1 |
| `FIELD_PATTERN` | Ошибка | Запись | Недопустимый тип операции |
| `FIELD_LENGTH` | Ошибка | Запись | Наименование покупателя длиннее 300 символов или СНО длиннее 100 символов |
| `LOW_CONFIDENCE` | Ошибка (или предупреждение при `RejectLowConfidence = false`) | Запись | Уверенность распознавания ниже `MinimumConfidence` |
| `SUM_MISMATCH` | Предупреждение | Запись | Сумма наличных и безналичных не совпадает с итогом расчёта более чем на `0,02` |
| `DUPLICATE_IN_BATCH` | Предупреждение | Запись | В пакете повторяется тот же фискальный документ (ФН + ФД + ФПД); сохранена только первая запись |
| `DUPLICATE_RECORD` | Предупреждение | Запись | Документ с таким ФН, номером ФД и ФПД уже сохранён в локальной БД; запись пропущена |

Для одной записи может быть несколько замечаний (например, пустой ФПД и неразборчивая дата). Счётчики пакета: `TotalRecords = AcceptedRecords + RejectedRecords + DuplicateRecords`; запись с ошибками учитывается в `RejectedRecords`, дубликат — в `DuplicateRecords`.

## Вкладки и элементы компонента

Шапка содержит заголовок, кнопки «Импорт результатов» (`Ctrl+O`), «Демо-данные», «Обновить» (`F5`). Ниже — пять сводных карточек: «Пакетов», «Сохранено записей», «Отклонено», «Дубликатов», «Сумма сохранённого».

- **Записи** — таблица сохранённых корректных записей (№, дата расчёта, операция, ФД, ФН, ККТ, ИНН, сумма, уверенность, источник) с поиском по ФД, ФПД, ФН, ККТ, ИНН, покупателю, операции, СНО, дате, суммам, уверенности и источнику. Справа — карточка выбранной записи: фискальные реквизиты, суммы и налогообложение, пакет, дата сохранения, дополнительные поля (JSON) и исходный фрагмент распознавания.
- **Пакеты** — история импорта (№, дата распознавания, источник, формат, всего/сохранено/отклонено/дубликатов, статус). Справа — карточка выбранного пакета: формат, распознавание, импорт, распознаватель, счётчики, комментарий, путь к исходному файлу, SHA-256 и кнопка «Удалить пакет». Снизу — таблица замечаний выбранного пакета: важность, код, запись, поле, значение, текст замечания.
- **Схема данных** — дерево таблиц, полей, индексов и связей, построенное по метаданным EF Core (`DataVaultDbContext.Model`), и пояснение с диаграммой связей.

Строка состояния показывает последнее сообщение, путь к БД, кнопки «Открыть папку» и «Очистить базу».

## Демо-данные и примеры

При первом запуске демо-хоста (пустая БД, `SeedDemoOnFirstRun = true`) `DbInitializer` создаёт 4 пакета; демонстрационные файлы записываются в `<папка БД>\demo` (по умолчанию `%LocalAppData%\DataVault\demo`) и сохраняются штатным `DataVaultService` после чтения `RecognitionImportReader`:

| Файл | Формат | Записей | Сохранено | Отклонено | Дубликатов | Статус и замечания |
|---|---|---|---|---|---|---|
| `scan_2026_12_ok.json` | JSON | 4 | 4 | 0 | 0 | `Сохранён` |
| `scan_2026_12_mixed.csv` | CSV | 5 | 2 | 3 | 0 | `Сохранён частично`: `LOW_CONFIDENCE` (запись 3, 42 %), `FIELD_TYPE` (запись 4, номер ФД `52O08`), `FIELD_EMPTY` (запись 5, пустой ИНН) |
| `scan_2026_12_duplicates.json` | JSON | 3 | 1 | 0 | 2 | `Сохранён частично`: `DUPLICATE_RECORD` ×2 (документы из `scan_2026_12_ok.json`) |
| `scan_2026_12_bad.json` | JSON | 3 | 0 | 3 | 0 | `Отклонён`: 10 ошибок — записи 1–3 (пустой ФД, неверный ФПД, неразборчивая дата, недопустимая операция, отрицательная сумма, низкая уверенность 31 %, неверный ИНН, неразборчивая сумма, уверенность 1,5, неверный ИНН 11 цифр) |

Итого после первичного наполнения: 4 пакета, 7 сохранённых записей, 6 отклонённых записей, 2 дубликата.

Кнопка «Демо-данные» генерирует ещё один пакет (`scan_demo_<дата_время>.json`, формат `Demo`, 5 записей): 3 корректные записи, запись с уверенностью 0,45 (`LOW_CONFIDENCE`) и запись с неразборчивой суммой `n/a` (`FIELD_TYPE`); результат — 3 сохранено, 2 отклонено. Имена, ФН, ФД и ФПД генерируются уникальными, поэтому повторные нажатия не создают дубликатов.

Примеры в `src/DataVault.Host/Samples` (открываются из диалога выбора файла; ожидаемые результаты проверены):

| Файл | Ожидаемый результат |
|---|---|
| `recognized_ok.json` | 3 записи, все сохранены (`Сохранён`). Демонстрирует уверенность строкой `"88 %"`, дату в ISO-формате и код операции `"1"` |
| `recognized_mixed.csv` | 5 записей: 3 сохранено, 2 отклонено (`Сохранён частично`). Запись 4 — `LOW_CONFIDENCE` (0,35), запись 5 — `FIELD_TYPE` (номер ФД `62OO5` содержит буквы) |
| `recognized_errors.json` | 3 записи, ни одна не сохранена (`Отклонён`), 8 ошибок: запись 1 — `FIELD_EMPTY` (ФПД) и `FIELD_TYPE` (дата); запись 2 — `FIELD_TYPE` (ФН, ИНН, сумма) и `LOW_CONFIDENCE` (55 %); запись 3 — `FIELD_PATTERN` (тип операции) и `FIELD_RANGE` (сумма `-5,00`) |

## Архитектурные заметки

- MVVM без сторонних библиотек: `DataVaultObservableObject`, `DataVaultRelayCommand`/`DataVaultAsyncRelayCommand`, `IDataVaultDialogService`/`WpfDataVaultDialogService`, конвертеры в `Infrastructure/DataVaultConverters.cs`.
- Вся логика проверки и сохранения не зависит от WPF и находится в `DataVault.Core`; `DataVault.App` только отображает данные и вызывает `DataVaultService`.
- Вкладка «Схема данных» не содержит ручного описания таблиц: дерево строится из `DataVaultDbContext.Model` (таблицы, колонки, индексы, внешние ключи), поэтому всегда соответствует текущей модели EF Core.
- `DataVaultService.SaveBatch` выполняет проверку и сохранение в одном контексте: пакет, его корректные записи и замечания сохраняются одной операцией `SaveChanges`. `PreviewBatch` выполняет ту же проверку без записи в БД.
- `DataVaultService.GetRecords(search)` и поиск во вкладке «Записи» не зависят от регистра и работают с кириллицей; поиск в интерфейсе выполняется по уже загруженным записям через `ICollectionView`.
- Удаление пакета каскадно удаляет его записи и замечания (в сервисе — в одной транзакции); кнопка «Очистить базу» очищает все три таблицы.
- `DataVaultBootstrapper.CreateViewModel` по умолчанию использует `%LOCALAPPDATA%\DataVault\datavault.db`; каталог демо-файлов по умолчанию — `demo` рядом с файлом БД.
- Служебный режим `--self-test` реализован в демо-хосте и используется для автоматической проверки запуска WPF-окна в CI/скриптах.
