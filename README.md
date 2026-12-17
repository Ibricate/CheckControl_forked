# charlie_bravo_bd

Командный проект по **CheckControl** — локальному приложению анализа кассовых чеков.

## Состав репозитория

- `charlie_bravo_bd/` — приложение и SQL-скрипты команды Charlie (WPF .NET Framework 4.7.2, SQL Server LocalDB).
- `src/CheckControl.Core/` — модуль команды Bravo: модели, локальная БД SQLite (EF Core), импорт XLSX/XML/CSV.
- `src/CheckControl.App/` — WPF-интерфейс модуля Bravo (net10.0-windows): пакеты импорта, чеки, лог обработки строк.
- `charlie_bravo_bd.slnx` — общее решение.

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

Схема БД также описана в `src/CheckControl.Core/Database/schema.sql`.

## Сборка и запуск модуля Bravo

Требуется .NET SDK 10.

```powershell
dotnet build .\src\CheckControl.App\CheckControl.App.csproj
dotnet run --project .\src\CheckControl.App\CheckControl.App.csproj
```

Локальная база данных создаётся автоматически:
`%LOCALAPPDATA%\CheckControl\checkcontrol.db`.

Кнопка «Демо-данные» импортирует файлы из `src/CheckControl.App/Samples`
(`receipts_sample.csv`, `ofd_export_sample.xml`).

Общее решение `charlie_bravo_bd.slnx` открывается в Visual Studio (проект Charlie — .NET Framework 4.7.2).

## Дисклеймер

Приложение помогает выявлять ошибки в исходных данных и контролировать
финансовые показатели. Расчёты не позиционируются как способ обхода контроля ФНС
и не гарантируют отсутствие налоговых рисков.
