IF OBJECT_ID(N'dbo.TaxSystems', N'U') IS NULL
CREATE TABLE dbo.TaxSystems (
    Code INT NOT NULL PRIMARY KEY,
    ShortName NVARCHAR(50) NOT NULL,
    FullName NVARCHAR(150) NOT NULL
);

IF OBJECT_ID(N'dbo.PaymentTypes', N'U') IS NULL
CREATE TABLE dbo.PaymentTypes (
    Id INT NOT NULL PRIMARY KEY,
    Code NVARCHAR(30) NOT NULL,
    FnsTag INT NOT NULL,
    Name NVARCHAR(100) NOT NULL
);

IF OBJECT_ID(N'dbo.Receipts', N'U') IS NULL
CREATE TABLE dbo.Receipts (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    FiscalDocNumber BIGINT NOT NULL,
    ShiftNumber INT NOT NULL,
    KktRegNumber NVARCHAR(20) NOT NULL,
    FnNumber NVARCHAR(20) NOT NULL,
    Fpd NVARCHAR(20) NOT NULL,
    SellerName NVARCHAR(256) NOT NULL,
    SellerInn NVARCHAR(12) NOT NULL,
    SettlementAddress NVARCHAR(256) NOT NULL,
    IssuedAt DATETIMEOFFSET NOT NULL,
    OperationType INT NOT NULL,
    TaxSystemCode INT NOT NULL,
    TotalAmountKopecks BIGINT NOT NULL,
    TotalVatKopecks BIGINT NOT NULL,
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

IF OBJECT_ID(N'dbo.ReceiptItems', N'U') IS NULL
CREATE TABLE dbo.ReceiptItems (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ReceiptId INT NOT NULL,
    Name NVARCHAR(128) NOT NULL,
    PriceKopecks BIGINT NOT NULL,
    Quantity DECIMAL(18, 4) NOT NULL,
    MeasureUnitCode INT NOT NULL,
    AmountKopecks BIGINT NOT NULL,
    VatRate INT NOT NULL,
    VatAmountKopecks BIGINT NOT NULL,
    CONSTRAINT FK_ReceiptItems_Receipts
        FOREIGN KEY (ReceiptId) REFERENCES dbo.Receipts (Id) ON DELETE CASCADE
);

IF OBJECT_ID(N'dbo.ReceiptPayments', N'U') IS NULL
CREATE TABLE dbo.ReceiptPayments (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ReceiptId INT NOT NULL,
    PaymentTypeId INT NOT NULL,
    AmountKopecks BIGINT NOT NULL,
    CONSTRAINT FK_ReceiptPayments_Receipts
        FOREIGN KEY (ReceiptId) REFERENCES dbo.Receipts (Id) ON DELETE CASCADE,
    CONSTRAINT FK_ReceiptPayments_PaymentTypes
        FOREIGN KEY (PaymentTypeId) REFERENCES dbo.PaymentTypes (Id)
);