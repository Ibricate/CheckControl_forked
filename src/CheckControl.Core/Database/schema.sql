-- CheckControl: схема локальной базы данных (SQLite).
-- Таблицы соответствуют ТЗ: импортированные файлы/пакеты, чеки,
-- исходные реквизиты и журнал результатов обработки строк.
-- Приложение создаёт эту схему автоматически (EF Core, EnsureCreated);
-- файл служит документацией структуры БД.

CREATE TABLE ImportPackages (
    Id                INTEGER PRIMARY KEY AUTOINCREMENT,
    FileName          TEXT    NOT NULL,
    Format            TEXT    NOT NULL,          -- Csv | Xml | Xlsx
    FileSizeBytes     INTEGER NOT NULL,
    FileHash          TEXT    NOT NULL,          -- SHA-256 содержимого файла
    ImportedAt        TEXT    NOT NULL,
    SourceName        TEXT    NOT NULL,          -- источник импорта
    PeriodFrom        TEXT    NULL,
    PeriodTo          TEXT    NULL,
    TotalRecords      INTEGER NOT NULL DEFAULT 0,
    ImportedRecords   INTEGER NOT NULL DEFAULT 0,
    RejectedRecords   INTEGER NOT NULL DEFAULT 0,
    SuccessRecords    INTEGER NOT NULL DEFAULT 0,
    WarningRecords    INTEGER NOT NULL DEFAULT 0,
    ErrorRecords      INTEGER NOT NULL DEFAULT 0,
    DuplicateRecords  INTEGER NOT NULL DEFAULT 0,
    Status            TEXT    NOT NULL,          -- Processing | Processed | PartiallyProcessed | Failed
    ErrorMessage      TEXT    NULL,
    Comment           TEXT    NULL
);

CREATE UNIQUE INDEX UX_ImportPackages_FileHash ON ImportPackages (FileHash);
CREATE INDEX IX_ImportPackages_ImportedAt ON ImportPackages (ImportedAt);

CREATE TABLE Receipts (
    Id                    INTEGER PRIMARY KEY AUTOINCREMENT,
    ImportPackageId       INTEGER NOT NULL REFERENCES ImportPackages (Id) ON DELETE CASCADE,
    CheckUid              TEXT    NOT NULL,      -- SHA-256 уникальный идентификатор чека
    FiscalDocumentNumber  INTEGER NOT NULL,      -- ФД
    FiscalDocType         TEXT    NULL,          -- Тип ФД
    ShiftNumber           INTEGER NULL,          -- Номер смены
    FiscalSign            TEXT    NOT NULL,      -- ФП / ФПД
    FiscalDriveNumber     TEXT    NOT NULL,      -- Номер ФН
    RegistrationNumber    TEXT    NOT NULL,      -- РНМ (рег. номер ККТ)
    ShopName              TEXT    NULL,          -- Имя магазина
    CashRegisterName      TEXT    NULL,          -- Имя кассы
    SettlementAddress     TEXT    NULL,          -- Место / адрес расчётов (тег 1009)
    CashierName           TEXT    NULL,          -- Кассир
    CashierInn            TEXT    NULL,          -- ИНН кассира
    TaxpayerInn           TEXT    NOT NULL,      -- ИНН налогоплательщика
    TaxpayerName          TEXT    NULL,          -- Наименование организации (ИП / ООО)
    OperationType         TEXT    NOT NULL,      -- Income | Expense | IncomeRefund | ExpenseRefund
    SettlementDate        TEXT    NOT NULL,      -- Дата и время расчёта
    TotalSum              TEXT    NOT NULL,      -- Итого
    CashSum               TEXT    NOT NULL,      -- Наличными
    ElectronicSum         TEXT    NOT NULL,      -- Электронными (безнал)
    VatSum                TEXT    NOT NULL,      -- Сумма НДС
    TaxationSystem        TEXT    NULL,          -- Тип налогообложения (СНО)
    ValidationStatus      TEXT    NOT NULL,      -- Valid | Warning | Error
    ValidationMessage     TEXT    NULL,
    SourceRowNumber       INTEGER NOT NULL,
    RowHash               TEXT    NOT NULL
);

CREATE UNIQUE INDEX UX_Receipts_CheckUid ON Receipts (CheckUid);
CREATE INDEX IX_Receipts_ImportPackageId ON Receipts (ImportPackageId);
CREATE INDEX IX_Receipts_SettlementDate ON Receipts (SettlementDate);
CREATE INDEX IX_Receipts_FN_FD ON Receipts (FiscalDriveNumber, FiscalDocumentNumber);
CREATE INDEX IX_Receipts_TaxpayerInn ON Receipts (TaxpayerInn);
CREATE INDEX IX_Receipts_CashierInn ON Receipts (CashierInn);
CREATE INDEX IX_Receipts_RowHash ON Receipts (RowHash);

CREATE TABLE SourceRequisites (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    ReceiptId       INTEGER NOT NULL REFERENCES Receipts (Id) ON DELETE CASCADE,
    OrdinalPosition INTEGER NOT NULL,
    FieldName       TEXT    NOT NULL,
    FieldValue      TEXT    NULL,
    DataType        TEXT    NOT NULL,            -- string | decimal | integer | date
    SourceFile      TEXT    NULL,
    SourceLine      INTEGER NOT NULL,
    IsKey           INTEGER NOT NULL DEFAULT 0,  -- входит ли в ключ чека
    Comment         TEXT    NULL
);

CREATE INDEX IX_SourceRequisites_ReceiptId ON SourceRequisites (ReceiptId);
CREATE INDEX IX_SourceRequisites_FieldName ON SourceRequisites (FieldName);

CREATE TABLE RowLogs (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    ImportPackageId INTEGER NOT NULL REFERENCES ImportPackages (Id) ON DELETE CASCADE,
    SourceLine      INTEGER NOT NULL,
    Status          TEXT    NOT NULL,            -- Success | Warning | Error
    Message         TEXT    NULL,
    CheckUid        TEXT    NULL,
    SourceFile      TEXT    NOT NULL
);

CREATE INDEX IX_RowLogs_ImportPackageId ON RowLogs (ImportPackageId);
CREATE INDEX IX_RowLogs_Status ON RowLogs (Status);
