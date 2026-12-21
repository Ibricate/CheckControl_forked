> **Интеграция в charlie_bravo_bd.** Модуль включён в общее решение и работает в общей БД `%LOCALAPPDATA%\CheckControl\checkcontrol.db`. Таблицы модуля имеют префикс (`Validation*` / `Fiscal*` / `DataVault*`) и не конфликтуют с таблицами остальных модулей. Разделы про отдельный Host и отдельный файл БД ниже относятся к исходному автономному репозиторию.

# FiscalImport — компонент реестра фискальных чеков (WPF, .NET 10)

Функциональный компонент для будущего WPF-приложения **CheckControl**: импорт выгрузок фискальных чеков (CSV и XML), их нормализация и хранение в локальной базе SQLite. Три связанные таблицы образуют иерархию **«пакет импорта → чек → исходные реквизиты»** и позволяют видеть как разобранные поля чека, так и исходные значения «как в файле».

Компонент спроектирован для встраивания в общее приложение:

- `FiscalImport.Core` — библиотека без зависимостей от WPF (модели, EF Core, импорт).
- `FiscalImport.App` — WPF-библиотека компонента: `FiscalImportView` (`UserControl`), `FiscalImportViewModel`, локальные стили и конвертеры. Не содержит собственного `App.xaml`, не изменяет ресурсы, культуру или обработчики исключений приложения-хоста.
- `FiscalImport.Host` — только автономная демонстрационная оболочка для отдельного запуска и проверки. В CheckControl не переносится.

## Возможности

- Импорт CSV (разделитель `;`, `,` или табуляция; кодировки UTF-8, UTF-16, Windows-1251) и XML.
- Сопоставление русских и английских имён полей (ФД, ФПД, ФН, ККТ, ИНН, сумма, дата и т. д.).
- Проверка записей: критичные ошибки отклоняют строку, некритичные дают предупреждение (`Warning`).
- Защита от повторного импорта файла по SHA-256 (`FileHash`).
- Демо-данные: в демо-хосте при первом запуске создаются 3 пакета (CSV, XML и частично битый CSV), кнопка «Демо-данные» добавляет ещё 2 пакета.
- Четыре вкладки: «Пакеты импорта», «Чеки», «Исходные реквизиты», «Схема данных» (строится по метаданным EF Core).
- Фильтрация чеков по тексту, пакету и периоду; переход «чек → его исходные реквизиты» по двойному клику.
- Импорт перетаскиванием файлов в область компонента, горячие клавиши `Ctrl+O` и `F5`.

## Структура решения

```
FiscalImport.slnx
docs/schema.sql                     DDL, сгенерированный EF Core
src/
  FiscalImport.Core/                библиотека: модели, EF Core, импорт
    Models/                         ImportPackage, Receipt, SourceRequisite, перечисления
    Data/                           FiscalDbContext, фабрика контекста, инициализация
    Import/                         CSV/XML-парсер, маппер полей, ImportService, демо-генератор
  FiscalImport.App/                 WPF-библиотека компонента (net10.0-windows)
    FiscalImportOptions.cs          настройки подключения для хоста
    FiscalImportBootstrapper.cs     точка входа: CreateView / CreateViewModel
    Themes/Styles.xaml              палитра и стили (подключаются локально во View)
    Views/FiscalImportView.xaml(.cs)  UserControl компонента, 4 вкладки
    ViewModels/                     FiscalImportViewModel, PackageFilterOption, узлы схемы
    Infrastructure/                 ObservableObject, RelayCommand, конвертеры
    Services/                       IDialogService, WpfDialogService
  FiscalImport.Host/                демо-хост для автономного запуска (не часть CheckControl)
    App.xaml(.cs)                   минимальная оболочка: окно + FiscalImportView
    Samples/                        примеры CSV и XML для импорта
```

## Запуск демо-хоста

Требования: Windows, .NET SDK 10.0, доступ к NuGet (пакет `Microsoft.EntityFrameworkCore.Sqlite` 10.0.16 — зафиксирован для воспроизводимости; при объединении с CheckControl версии пакетов можно унифицировать).

```powershell
dotnet build FiscalImport.slnx
dotnet run --project src/FiscalImport.Host
```

Собранный демо-хост: `src/FiscalImport.Host/bin/Debug/net10.0-windows/FiscalImport.exe`.

Служебный режим для дымового теста — открыть окно, дождаться инициализации и закрыться с кодом 0:

```powershell
FiscalImport.exe --self-test
```

## Интеграция в CheckControl

Компонент подключается как ссылка на проект `src/FiscalImport.App/FiscalImport.App.csproj` (Core подтянется транзитивно). Проект `FiscalImport.Host` в решение CheckControl добавлять не нужно.

Минимальное встраивание:

```csharp
using FiscalImport.App;

var options = new FiscalImportOptions
{
    DatabasePath = Path.Combine(dataDirectory, "FiscalImport", "fiscal.db"),
    SamplesDirectory = samplesDirectory,       // необязательно
    EnsureDatabaseCreated = true,              // false — если CheckControl уже создал схему БД
    SeedDemoOnFirstRun = false                 // демо-данные в продукте не нужны
};

FiscalImportView view = FiscalImportBootstrapper.CreateView(options);
// view можно поместить в TabItem.Content, ContentControl.Content, Grid.Children и т. п.
```

Для DI-сценария (свой контекст, свои диалоги, собственный владелец окон):

```csharp
var viewModel = new FiscalImportViewModel(
    dbContextFactory,       // IDbContextFactory<FiscalDbContext>
    dialogService,          // IDialogService (например, new WpfDialogService(() => hostWindow))
    dbPath,
    samplesDirectory);
var view = new FiscalImportView(viewModel);
```

Если компонент размещён не в `Application.Current.MainWindow`, владельца диалогов можно задать явно: `new WpfDialogService(() => Window.GetWindow(hostElement))`. При `EnsureDatabaseCreated = false` бутстраппер не создаёт схему и не наполняет демо-данные: CheckControl должен подготовить таблицы до создания ViewModel.

Либо через `FiscalImportOptions.DbContextFactory` и `FiscalImportOptions.DialogService` в `FiscalImportBootstrapper.CreateViewModel/CreateView`.

### Правила совместимости

- **Нет своего `Application`.** В `FiscalImport.App` отсутствуют `App.xaml` и класс `App`; компонент не перехватывает `DispatcherUnhandledException` и не управляет `ShutdownMode`.
- **Нет глобальных ресурсов.** `Themes/Styles.xaml` и конвертеры подключаются в `FiscalImportView.Resources`, поэтому не конфликтуют с ключами ресурсов CheckControl и других модулей.
- **Нет изменения культуры.** Компонент не меняет `CultureInfo.DefaultThreadCurrentCulture` и `FrameworkElement.LanguageProperty`. Представление использует `Language="ru-RU"`, а модели форматируют суммы через `DisplayText.Culture` (ru-RU), поэтому вид не зависит от культуры хоста.
- **Уникальные имена типов.** Публичные типы компонента имеют префикс `FiscalImport` (`FiscalImportView`, `FiscalImportViewModel`, `FiscalImportOptions`, `FiscalImportBootstrapper`), исключая коллизии с типами других модулей.
- **Изолированная БД.** По умолчанию компонент использует отдельный файл `%LOCALAPPDATA%\FiscalImport\fiscal.db`; таблицы `ImportPackages`, `Receipts`, `SourceRequisites` не пересекаются с таблицами CheckControl. При передаче собственной `IDbContextFactory<FiscalDbContext>` хост отвечает за отсутствие конфликтов имён таблиц в общей БД.
- **Собственный `UserControl`.** `FiscalImportView` не ссылается на `Application.Current.MainWindow` (кроме определения владельца стандартных диалогов в `WpfDialogService`) и принимает `FiscalImportViewModel` через конструктор; `DataContext` задаётся самим представлением.
- **Настройки по умолчанию безопасны для продукта.** `SeedDemoOnFirstRun` по умолчанию `false`; демо-режим включает только `FiscalImport.Host`.


## База данных

Файл БД: `%LocalAppData%\FiscalImport\fiscal.db` (SQLite). Схема создаётся через `Database.EnsureCreated()` при запуске; актуальный DDL лежит в [`docs/schema.sql`](docs/schema.sql).

```mermaid
erDiagram
    ImportPackages ||--o{ Receipts : "1 : N  ImportPackageId (CASCADE)"
    Receipts ||--o{ SourceRequisites : "1 : N  ReceiptId (CASCADE)"

    ImportPackages {
        int Id PK
        string FileName
        string Format "Csv | Xml"
        int FileSizeBytes
        string FileHash "UNIQUE (SHA-256)"
        datetime ImportedAt
        string SourceName
        datetime PeriodFrom "nullable"
        datetime PeriodTo "nullable"
        int TotalRecords
        int ImportedRecords
        int RejectedRecords
        string Status "Processed | PartiallyProcessed | Failed"
        string ErrorMessage "nullable"
        string Comment "nullable"
    }

    Receipts {
        int Id PK
        int ImportPackageId FK
        int FiscalDocumentNumber "ФД"
        string FiscalSign "ФПД"
        string FiscalDriveNumber "ФН"
        string RegistrationNumber "рег. № ККТ"
        string TaxpayerInn "ИНН"
        string TaxpayerName "nullable"
        string OperationType "Income | IncomeRefund | Expense | ..."
        datetime SettlementDate
        decimal TotalSum
        decimal CashSum
        decimal ElectronicSum
        decimal VatSum
        string TaxationSystem "nullable"
        string ValidationStatus "Valid | Warning"
        string ValidationMessage "nullable"
        int SourceRowNumber
        string RowHash
    }

    SourceRequisites {
        int Id PK
        int ReceiptId FK
        int OrdinalPosition
        string FieldName "имя поля в источнике"
        string FieldValue "nullable"
        string DataType "string | integer | decimal | date"
        string SourceFile "nullable"
        int SourceLine
        bool IsKey
        string Comment "nullable"
    }
```

### Назначение таблиц

| Таблица | Назначение | Ключевые особенности |
|---|---|---|
| `ImportPackages` | Один загруженный файл = один пакет | SHA-256 в `FileHash` с уникальным индексом не даёт импортировать файл повторно; счётчики записей и статус обработки |
| `Receipts` | Нормализованные фискальные чеки | Ссылка `ImportPackageId → ImportPackages.Id` с `ON DELETE CASCADE`; индексы по пакету, дате, ИНН, `(ФН, ФД)`, `RowHash` |
| `SourceRequisites` | Поля чека в исходном виде | Ссылка `ReceiptId → Receipts.Id` с `ON DELETE CASCADE`; хранит имя поля, значение, тип, строку файла, признак ключевого поля и комментарий об отображении |

Перечисления (`Format`, `Status`, `OperationType`, `ValidationStatus`) хранятся в БД строками. Денежные значения (`decimal`) в SQLite сохраняются как `TEXT`, поэтому агрегаты (общая сумма) считаются на стороне приложения.

## Форматы импорта

### CSV

- Первая непустая строка — заголовки; каждая следующая непустая строка — чек.
- Разделитель определяется автоматически: `;`, `,` или табуляция.
- Поддерживаются кавычки и удвоенные кавычки внутри значений.
- Кодировка: BOM UTF-8 / UTF-16, иначе UTF-8, при ошибке — Windows-1251.
- Пример: [`src/FiscalImport.Host/Samples/receipts_sample.csv`](src/FiscalImport.Host/Samples/receipts_sample.csv).

### XML

- Записи чеков — элементы `Receipt`, `Чек`, `Document`, `Документ`, `Check`, `FiscalDocument`, `ФискальныйДокумент` (без учёта регистра).
- Вложенные элементы превращаются в поля через точку (`Requisites.Total`), атрибуты — в поля с `@` (`@Fd`, `Requisites.Total@currency`).
- Корневой элемент может задать метаданные пакета: `source` (или `operator`, `источник`, `оператор`), `periodFrom` / `dateFrom`, `periodTo` / `dateTo`.
- Поддерживается одиночный чек без обёртки.
- Пример: [`src/FiscalImport.Host/Samples/ofd_export_sample.xml`](src/FiscalImport.Host/Samples/ofd_export_sample.xml).

### Сопоставление полей

Имена полей нормализуются: нижний регистр, удаляются пробелы и знаки, `ё → е`. Распознаются русские и английские варианты:

| Поле чека | Примеры имён в файле |
|---|---|
| `FiscalDocumentNumber` | `ФД`, `НомерФД`, `Номер документа`, `FD`, `FiscalDocumentNumber` |
| `FiscalSign` | `ФПД`, `Фискальный признак`, `FPD`, `FiscalSign` |
| `FiscalDriveNumber` | `ФН`, `НомерФН`, `FN`, `FiscalDriveNumber` |
| `RegistrationNumber` | `ККТ`, `РегНомер`, `Рег. номер ККТ`, `KktRegNumber`, `RegistrationNumber` |
| `TaxpayerInn` | `ИНН`, `ИНН пользователя`, `INN`, `TaxpayerInn` |
| `TaxpayerName` | `Наименование`, `Покупатель`, `Buyer`, `Name` |
| `SettlementDate` | `Дата`, `Дата расчёта`, `Дата расчета`, `DateTime`, `SettlementDate` |
| `OperationType` | `Тип`, `Тип операции`, `Признак расчёта`, `Operation`, `OperationType` |
| `TotalSum` | `Сумма`, `Сумма расчёта`, `Итог`, `Total`, `Sum` |
| `CashSum` | `Наличными`, `Наличные`, `Cash`, `CashSum` |
| `ElectronicSum` | `Безналичными`, `Безнал`, `Электронными`, `Electronic`, `ElectronicSum` |
| `VatSum` | `НДС`, `Сумма НДС`, `НДС итог`, `VAT`, `VatSum` |
| `TaxationSystem` | `СНО`, `Система налогообложения`, `TaxSystem`, `TaxationSystem` |

Суммы принимаются в формате `1234.56`, `1 234,56`, `1,234.56`, с `₽` / `руб.` и без них. Даты — `dd.MM.yyyy[ HH:mm[:ss]]`, `yyyy-MM-dd[T HH:mm[:ss]]`, `dd/MM/yyyy`, `MM/dd/yyyy` и близкие варианты.

### Проверки

Запись отклоняется (пакет получает статус `PartiallyProcessed` или `Failed`), если:

- не указан или некорректен номер ФД;
- не удалось прочитать дату расчёта;
- не удалось прочитать сумму или она ≤ 0.

Запись сохраняется со статусом `Warning` и текстом замечаний, если:

- ФПД не из 10 цифр, ФН не из 10–16 цифр, рег. № ККТ не из 14–16 цифр;
- ИНН не из 10 или 12 цифр;
- не указаны ФПД, ФН, рег. № ККТ или ИНН;
- наличные + безналичные не совпадают с итогом (при наличии обоих видов оплаты);
- дата расчёта в будущем или раньше 2000 года;
- необязательная сумма (наличные, безналичные, НДС) не читается как число;
- тип операции не распознан или не указан (принимается «Приход»; распознаются приход, возврат прихода, расход, возврат расхода, а также коды 1–4).

Все поля строки сохраняются в `SourceRequisites` независимо от того, отобразились ли они в колонках чека; в комментарии указывается `→ ИмяПоля` или «не отображён в поля чека».

## Демо-данные

При первом запуске демо-хоста (пустая БД) `DbInitializer` создаёт 3 пакета (в `FiscalImportBootstrapper` это включается опцией `SeedDemoOnFirstRun = true`):

- `receipts_2026_09.csv` — 28 чеков;
- `ofd_export_2026_10.xml` — 31 чек;
- `receipts_2026_11_partial.csv` — 25 записей, из них 22 импортировано и 3 отклонено (ошибки видны в карточке пакета).

Кнопка «Демо-данные» генерирует ещё 2 пакета (CSV и XML) с новой случайной выборкой. Демонстрационные файлы создаются как настоящие временные CSV/XML и проходят через штатный `ImportService`.

## Архитектурные заметки

- MVVM без сторонних библиотек: `ObservableObject`, `RelayCommand`, `IDialogService`/`WpfDialogService`.
- Логика импорта не зависит от WPF и находится в `FiscalImport.Core`.
- Вкладка «Схема данных» не содержит ручного описания таблиц: дерево строится из `FiscalDbContext.Model` (таблицы, колонки, индексы, внешние ключи), поэтому всегда соответствует текущей модели EF Core.
- Удаление пакета каскадно удаляет его чеки и исходные реквизиты; кнопка «Очистить базу» очищает все три таблицы.
- Служебный режим `--self-test` реализован в демо-хосте и используется для автоматической проверки запуска WPF-окна в CI/скриптах.
