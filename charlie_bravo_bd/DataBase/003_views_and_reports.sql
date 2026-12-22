CREATE OR ALTER VIEW dbo.vw_DailyAnalytics AS
SELECT
    CAST(r.IssuedAt AS DATE) AS ReportDate,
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
            WHEN r.OperationType = 1 THEN r.TotalVatKopecks
            WHEN r.OperationType = 2 THEN -r.TotalVatKopecks
            ELSE 0
        END
    ), 0) AS NetVatKopecks
FROM dbo.CharlieReceipts r
JOIN dbo.CharlieTaxSystems ts ON ts.Code = r.TaxSystemCode
GROUP BY CAST(r.IssuedAt AS DATE), r.TaxSystemCode, ts.ShortName;
GO

-- 2. Таблица для сохранения зафиксированных отчётов
IF OBJECT_ID(N'dbo.CharlieSavedReports', N'U') IS NULL
CREATE TABLE dbo.CharlieSavedReports (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Title NVARCHAR(200) NOT NULL,
    PeriodStart DATE NOT NULL,
    PeriodEnd DATE NOT NULL,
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