IF OBJECT_ID(N'dbo.CharlieTaxSystems', N'U') IS NULL
CREATE TABLE dbo.CharlieTaxSystems (
    Code INT NOT NULL PRIMARY KEY,
    CsvName NVARCHAR(50) NOT NULL,      -- Значение в CSV (например, N'ПАТЕНТ')
    ShortName NVARCHAR(50) NOT NULL,
    FullName NVARCHAR(150) NOT NULL
);

IF OBJECT_ID(N'dbo.CharliePaymentTypes', N'U') IS NULL
CREATE TABLE dbo.CharliePaymentTypes (
    Id INT NOT NULL PRIMARY KEY,
    Code NVARCHAR(30) NOT NULL,
    CsvColumnName NVARCHAR(100) NOT NULL,
    Name NVARCHAR(100) NOT NULL
);

IF OBJECT_ID(N'dbo.CharlieVatRates', N'U') IS NULL
CREATE TABLE dbo.CharlieVatRates (
    Id INT NOT NULL PRIMARY KEY,
    Code NVARCHAR(20) NOT NULL,
    CsvColumnName NVARCHAR(50) NOT NULL,
    Name NVARCHAR(100) NOT NULL
);

IF OBJECT_ID(N'dbo.CharlieReceipts', N'U') IS NULL
CREATE TABLE dbo.CharlieReceipts (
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

    CONSTRAINT FK_CharlieReceipts_TaxSystems
        FOREIGN KEY (TaxSystemCode) REFERENCES dbo.CharlieTaxSystems (Code)
);

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_CharlieReceipts_FnNumber_FiscalDocNumber' AND object_id = OBJECT_ID(N'dbo.CharlieReceipts')
)
CREATE UNIQUE INDEX IX_CharlieReceipts_FnNumber_FiscalDocNumber
    ON dbo.CharlieReceipts (FnNumber, FiscalDocNumber);

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_CharlieReceipts_IssuedAt' AND object_id = OBJECT_ID(N'dbo.CharlieReceipts')
)
CREATE INDEX IX_CharlieReceipts_IssuedAt
    ON dbo.CharlieReceipts (IssuedAt);

-- Разбивка суммы чека по формам оплаты (6 колонок CSV)
IF OBJECT_ID(N'dbo.CharlieReceiptPayments', N'U') IS NULL
CREATE TABLE dbo.CharlieReceiptPayments (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ReceiptId INT NOT NULL,
    PaymentTypeId INT NOT NULL,
    AmountKopecks BIGINT NOT NULL,
    CONSTRAINT FK_CharlieReceiptPayments_Receipts
        FOREIGN KEY (ReceiptId) REFERENCES dbo.CharlieReceipts (Id) ON DELETE CASCADE,
    CONSTRAINT FK_CharlieReceiptPayments_PaymentTypes
        FOREIGN KEY (PaymentTypeId) REFERENCES dbo.CharliePaymentTypes (Id),
    CONSTRAINT UQ_CharlieReceiptPayments_Receipt_Type
        UNIQUE (ReceiptId, PaymentTypeId)
);

-- Разбивка суммы чека по ставкам НДС (12 колонок CSV)
IF OBJECT_ID(N'dbo.CharlieReceiptVatAmounts', N'U') IS NULL
CREATE TABLE dbo.CharlieReceiptVatAmounts (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ReceiptId INT NOT NULL,
    VatRateId INT NOT NULL,
    AmountKopecks BIGINT NOT NULL,
    CONSTRAINT FK_CharlieReceiptVatAmounts_Receipts
        FOREIGN KEY (ReceiptId) REFERENCES dbo.CharlieReceipts (Id) ON DELETE CASCADE,
    CONSTRAINT FK_CharlieReceiptVatAmounts_VatRates
        FOREIGN KEY (VatRateId) REFERENCES dbo.CharlieVatRates (Id),
    CONSTRAINT UQ_CharlieReceiptVatAmounts_Receipt_Rate
        UNIQUE (ReceiptId, VatRateId)
);
