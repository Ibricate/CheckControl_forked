# charlie_bravo_bd

Командный проект по **CheckControl** — локальному приложению анализа кассовых чеков.
В репозиторий сведены модули команд и общая локальная база данных.

## Состав репозитория

- `charlie_bravo_bd/` — **основное приложение** (WPF, .NET 10). Вкладки:
  - «Импорт и обработка (Bravo)» — выбор и импорт файлов XLSX/XML, пакеты импорта, чеки, журнал обработки строк;
  - «Проверка файлов (FileCheck)» — проверка CSV/XML по профилям и правилам;
  - «Импорт чеков (FiscalImport)» — импорт чеков из CSV/XML и работа с реквизитами;
  - «Хранилище (DataVault)» — сохранение распознанных записей, пакеты и замечания.

  В `charlie_bravo_bd/DataBase/` — SQL-скрипты команды Charlie и `CommonDatabase.cs` (инициализация общей БД).

- `src/CheckControl.Core/` — модуль команды Bravo: модели, EF Core (SQLite), импорт XLSX/XML/CSV.
- `src/CheckControl.App/` — отдельный WPF-интерфейс модуля Bravo (net10.0-windows).
- `src/FileCheck.Core/`, `src/FileCheck.App/` — модуль проверки файлов: профили, правила, запуски проверок, замечания.
- `src/FiscalImport.Core/`, `src/FiscalImport.App/` — модуль импорта чеков: пакеты, чеки, исходные реквизиты.
- `src/DataVault.Core/`, `src/DataVault.App/` — хранилище распознанных записей: пакеты, записи, замечания.
- `docs/modules/` — документация модулей из исходных репозиториев.
- `charlie_bravo_bd.slnx` — общее решение со всеми проектами.

## Общая база данных

Все модули работают с одним файлом SQLite:

```
%LOCALAPPDATA%\CheckControl\checkcontrol.db
```

Чтобы таблицы и индексы модулей не конфликтовали, они разведены по префиксам:

| Модуль | Контекст EF Core | Таблицы |
|---|---|---|
| Bravo | `CheckControlDbContext` | `ImportPackages`, `Receipts`, `SourceRequisites`, `RowLogs` |
| Charlie | `AppDbContext` | `CharlieTaxSystems`, `CharliePaymentTypes`, `CharlieVatRates`, `CharlieReceipts`, `CharlieReceiptPayments`, `CharlieReceiptVatAmounts`, `CharlieLimitParameterTypes`, `CharlieControlLimits`, `CharlieSavedReports`, представление `vw_DailyAnalytics` |
| FileCheck | `FileCheckDbContext` | `ValidationProfiles`, `ValidationRules`, `ValidationRuns`, `ValidationIssues` |
| FiscalImport | `FiscalDbContext` | `FiscalImportPackages`, `FiscalReceipts`, `FiscalSourceRequisites` |
| DataVault | `DataVaultDbContext` | `DataVaultBatches`, `DataVaultRecords`, `DataVaultIssues` |

Схему создаёт `charlie_bravo_bd/DataBase/CommonDatabase.cs` (`EnsureSchema()`). Создание идемпотентно:
недостающие таблицы/индексы добавляются через `CREATE ... IF NOT EXISTS`, справочники и встроенные профили — через `INSERT OR IGNORE`/проверку наличия. Повторный запуск не дублирует данные и не затрагивает уже сохранённые записи.

Модули подключаются к общей БД через собственные `DbContextFactory` с одинаковой строкой подключения; каждый модуль сохраняет свою модель и API.

## Как работает основное приложение

1. Запустите `charlie_bravo_bd`.
2. Вкладка **«Импорт и обработка (Bravo)»**:
   - **«Выбрать файлы XLSX/XML…»** — импорт одного или нескольких файлов;
   - в таблицах появляются пакет импорта, чеки, исходные реквизиты и журнал обработки строк;
   - повторный импорт того же файла или чека с тем же `CheckUid` не создаёт дублей;
   - **«Демо-данные»** импортирует примеры из `charlie_bravo_bd/Samples`.
3. Вкладки **FileCheck**, **FiscalImport** и **DataVault** открывают соответствующие модули поверх той же БД.
   Примеры файлов для них лежат в `charlie_bravo_bd/Samples/FileCheck` и `charlie_bravo_bd/Samples/DataVault`
   (для FiscalImport используется общая папка `Samples`).

## Модуль Bravo — импорт XLSX/XML и первичная обработка (ТЗ 5.1)

| Требование ТЗ | Реализация |
|---|---|
| Таблицы импортированных файлов/пакетов | `ImportPackages` (`ImportPackage`) |
| Таблица чеков | `Receipts` (`Receipt`) |
| Таблица исходных реквизитов | `SourceRequisites` (`SourceRequisite`) |
| Уникальный идентификатор чека | `Receipt.CheckUid` — SHA-256 по ФН+ФД+ФПД+ИНН+дата+сумма+тип операции, уникальный индекс `UX_Receipts_CheckUid` |
| Механизм выявления повторного импорта | SHA-256 файла (`UX_ImportPackages_FileHash`) + отсев чеков по `CheckUid` |
| Дата/время, сумма, тип оплаты, СНО, НДС и реквизиты | поля `Receipt` (`SettlementDate`, `TotalSum`, `CashSum`, `ElectronicSum`, `TaxationSystem`, `VatSum`, ФД/ФПД/ФН/ККТ/ИНН, `OperationType`) |
| Источник импорта | `ImportPackage.FileName` / `SourceName` / `FileHash`, `RowLog.SourceFile` |
| Результат обработки строки: успешно / предупреждение / ошибка | `RowLogs` (`RowStatus`), счётчики `SuccessRecords` / `WarningRecords` / `ErrorRecords` |
| Импорт XLSX/XML | `XlsxFileParser` + `ReceiptFileParser` (XML/CSV) |

Схема Bravo также описана в `src/CheckControl.Core/Database/schema.sql`, схема Charlie — в `charlie_bravo_bd/DataBase/`.

## Сборка и запуск

Требуется .NET SDK 10.

```powershell
dotnet build .\charlie_bravo_bd.slnx
dotnet run --project .\charlie_bravo_bd\charlie_bravo_bd.csproj
```

Модуль Bravo отдельным приложением:

```powershell
dotnet run --project .\src\CheckControl.App\CheckControl.App.csproj
```

Служебная проверка интеграции (создаёт схему общей БД и поднимает ViewModel всех модулей без открытия окна):

```powershell
.\charlie_bravo_bd\bin\Debug\net10.0-windows\charlie_bravo_bd.exe --self-test
```

Результат пишется в `%LOCALAPPDATA%\CheckControl\self-test.log`, код возврата `0` — успех.

## Документация модулей

- [FileCheck](docs/modules/FileCheck.md)
- [FiscalImport](docs/modules/FiscalImport.md)
- [DataVault](docs/modules/DataVault.md)

## Дисклеймер

Приложение помогает выявлять ошибки в исходных данных и контролировать
финансовые показатели. Расчёты не позиционируются как способ обхода контроля ФНС
и не гарантируют отсутствие налоговых рисков.
