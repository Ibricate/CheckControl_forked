-- 1. Ежедневная аналитика по магазинам, кассам и СНО
CREATE OR ALTER VIEW dbo.vw_DailyAnalytics AS
WITH VatPerReceipt AS (
    SELECT
        ReceiptId,
        COALESCE(SUM(CASE WHEN VatRateId NOT IN (1, 2) THEN AmountKopecks ELSE 0 END), 0) AS VatKopecks
    FROM dbo.CharlieReceiptVatAmounts
    GROUP BY ReceiptId
)
SELECT
    CAST(r.IssuedAt AS DATE) AS ReportDate,
    r.SellerName,
    r.CashboxName,
    r.TaxSystemCode,
    ts.ShortName AS TaxSystemName,
    COUNT(CASE WHEN r.OperationType = 1 THEN 1 END) AS IncomeReceiptsCount,
    COUNT(CASE WHEN r.OperationType = 2 THEN 1 END) AS ReturnReceiptsCount,
    COALESCE(SUM(CASE WHEN r.OperationType = 1 THEN r.TotalAmountKopecks ELSE 0 END), 0) AS GrossIncomeKopecks,
    COALESCE(SUM(CASE WHEN r.OperationType = 2 THEN r.TotalAmountKopecks ELSE 0 END), 0) AS IncomeReturnKopecks,
    COALESCE(SUM(
        CASE
            WHEN r.OperationType = 1 THEN r.TotalAmountKopecks
            WHEN r.OperationType = 2 THEN -r.TotalAmountKopecks
            ELSE 0
        END
    ), 0) AS NetRevenueKopecks,
    COALESCE(SUM(
        CASE
            WHEN r.OperationType = 1 THEN COALESCE(v.VatKopecks, 0)
            WHEN r.OperationType = 2 THEN -COALESCE(v.VatKopecks, 0)
            ELSE 0
        END
    ), 0) AS NetVatKopecks
FROM dbo.CharlieReceipts r
JOIN dbo.CharlieTaxSystems ts ON ts.Code = r.TaxSystemCode
LEFT JOIN VatPerReceipt v ON v.ReceiptId = r.Id
GROUP BY CAST(r.IssuedAt AS DATE), r.SellerName, r.CashboxName, r.TaxSystemCode, ts.ShortName;
GO

-- 2. Таблица зафиксированных отчётов
IF OBJECT_ID(N'dbo.CharlieSavedReports', N'U') IS NULL
CREATE TABLE dbo.CharlieSavedReports (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Title NVARCHAR(200) NOT NULL,
    PeriodStart DATE NOT NULL,
    PeriodEnd DATE NOT NULL,
    SellerName NVARCHAR(256) NULL,
    TaxSystemCode INT NULL,
    CreatedAt DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET(),
    TotalIncomeKopecks BIGINT NOT NULL,
    TotalReturnKopecks BIGINT NOT NULL,
    NetRevenueKopecks BIGINT NOT NULL,
    TotalVatKopecks BIGINT NOT NULL,
    ReceiptsCount INT NOT NULL,
    LimitExceeded BIT NOT NULL DEFAULT 0,
    Notes NVARCHAR(500) NULL,
    CONSTRAINT FK_CharlieSavedReports_TaxSystems
        FOREIGN KEY (TaxSystemCode) REFERENCES dbo.CharlieTaxSystems (Code)
);
GO
