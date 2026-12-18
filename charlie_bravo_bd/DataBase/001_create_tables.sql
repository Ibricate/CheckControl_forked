IF OBJECT_ID(N'dbo.TaxSystems', N'U') IS NULL
CREATE TABLE dbo.TaxSystems (
    Code INT NOT NULL PRIMARY KEY,
    CsvName NVARCHAR(50) NOT NULL,      -- Значение в CSV (например, N'ПАТЕНТ')
    ShortName NVARCHAR(50) NOT NULL,
    FullName NVARCHAR(150) NOT NULL
);

IF OBJECT_ID(N'dbo.PaymentTypes', N'U') IS NULL
CREATE TABLE dbo.PaymentTypes (
    Id INT NOT NULL PRIMARY KEY,
    Code NVARCHAR(30) NOT NULL,
    CsvColumnName NVARCHAR(100) NOT NULL,
    Name NVARCHAR(100) NOT NULL
);

IF OBJECT_ID(N'dbo.VatRates', N'U') IS NULL
CREATE TABLE dbo.VatRates (
    Id INT NOT NULL PRIMARY KEY,
    Code NVARCHAR(20) NOT NULL,
    CsvColumnName NVARCHAR(50) NOT NULL,
    Name NVARCHAR(100) NOT NULL
);

IF OBJECT_ID(N'dbo.Receipts', N'U') IS NULL
CREATE TABLE dbo.Receipts (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,

    -- Фискальные реквизиты
    FiscalDocNumber BIGINT NOT NULL,               -- Номер документа (ФД)
    FiscalDocType NVARCHAR(50) NOT NULL,           -- Тип ФД (например, 'Кассовый чек')
    ShiftNumber INT NOT NULL,                      -- Номер смены
    ReceiptNumberInShift INT NOT NULL,             -- Номер чека за смену
    KktRegNumber NVARCHAR(20) NOT NULL,            -- РНМ
    FnNumber NVARCHAR(20) NOT NULL,                -- Номер ФН
    Fpd NVARCHAR(20) NOT NULL,                     -- ФП

    -- Точка продаж и кассир
    SellerName NVARCHAR(256) NOT NULL,             -- Магазин
    SellerInn NVARCHAR(12) NULL,                   -- ИНН продавца (если известен)
    CashboxName NVARCHAR(150) NOT NULL,            -- Имя кассы
    CashboxComment NVARCHAR(256) NULL,             -- Доп. комментарий по кассе
    SettlementAddress NVARCHAR(256) NOT NULL,      -- Адрес расчетов (тег 1009)
    CashierName NVARCHAR(150) NULL,                -- Кассир
    CashierInn NVARCHAR(12) NULL,                  -- ИНН кассира

    -- Дата, тип и способ расчёта
    IssuedAt DATETIMEOFFSET NOT NULL,              -- Дата/время
    OperationType INT NOT NULL,                    -- Признак расчета (1=Приход, 2=Возврат прихода, 3=Расход, 4=Возврат расхода)
    CalculationMethod NVARCHAR(100) NULL,          -- Способ расчёта (например, 'ПОЛНЫЙ РАСЧЕТ')
    SubjectIdTag1191 NVARCHAR(256) NULL,           -- Доп. идентификатор предмета расчета (тег 1191)
    TaxSystemCode INT NOT NULL,                    -- Тип налогообложения

    -- Покупатель и статус
    CustomerInn NVARCHAR(12) NULL,                 -- ИНН покупателя
    CustomerName NVARCHAR(256) NULL,               -- Покупатель
    FnsStatus NVARCHAR(50) NOT NULL,               -- Статус чека в ФНС ('Принят' и т.д.)

    -- Итог чека в копейках
    TotalAmountKopecks BIGINT NOT NULL,            -- Итого

    CONSTRAINT FK_Receipts_TaxSystems
        FOREIGN KEY (TaxSystemCode) REFERENCES dbo.TaxSystems (Code)
);

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Receipts_FnNumber_FiscalDocNumber' AND object_id = OBJECT_ID(N'dbo.Receipts')
)
CREATE UNIQUE INDEX IX_Receipts_FnNumber_FiscalDocNumber
    ON dbo.Receipts (FnNumber, FiscalDocNumber);

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Receipts_IssuedAt' AND object_id = OBJECT_ID(N'dbo.Receipts')
)
CREATE INDEX IX_Receipts_IssuedAt
    ON dbo.Receipts (IssuedAt);

-- Разбивка суммы чека по формам оплаты (6 колонок CSV)
IF OBJECT_ID(N'dbo.ReceiptPayments', N'U') IS NULL
CREATE TABLE dbo.ReceiptPayments (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ReceiptId INT NOT NULL,
    PaymentTypeId INT NOT NULL,
    AmountKopecks BIGINT NOT NULL,
    CONSTRAINT FK_ReceiptPayments_Receipts
        FOREIGN KEY (ReceiptId) REFERENCES dbo.Receipts (Id) ON DELETE CASCADE,
    CONSTRAINT FK_ReceiptPayments_PaymentTypes
        FOREIGN KEY (PaymentTypeId) REFERENCES dbo.PaymentTypes (Id),
    CONSTRAINT UQ_ReceiptPayments_Receipt_Type
        UNIQUE (ReceiptId, PaymentTypeId)
);

-- Разбивка суммы чека по ставкам НДС (12 колонок CSV)
IF OBJECT_ID(N'dbo.ReceiptVatAmounts', N'U') IS NULL
CREATE TABLE dbo.ReceiptVatAmounts (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ReceiptId INT NOT NULL,
    VatRateId INT NOT NULL,
    AmountKopecks BIGINT NOT NULL,
    CONSTRAINT FK_ReceiptVatAmounts_Receipts
        FOREIGN KEY (ReceiptId) REFERENCES dbo.Receipts (Id) ON DELETE CASCADE,
    CONSTRAINT FK_ReceiptVatAmounts_VatRates
        FOREIGN KEY (VatRateId) REFERENCES dbo.VatRates (Id),
    CONSTRAINT UQ_ReceiptVatAmounts_Receipt_Rate
        UNIQUE (ReceiptId, VatRateId)
);
