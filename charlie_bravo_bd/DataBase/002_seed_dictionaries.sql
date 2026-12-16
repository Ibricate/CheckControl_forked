MERGE dbo.TaxSystems AS target
USING (VALUES
    (1,  N'ОСН',              N'Общая система налогообложения'),
    (2,  N'УСН доход',        N'Упрощённая система налогообложения (доход)'),
    (4,  N'УСН доход-расход', N'Упрощённая система налогообложения (доход минус расход)'),
    (8,  N'ЕНВД',             N'Единый налог на вменённый доход (архивный код ФНС)'),
    (16, N'ЕСХН',             N'Единый сельскохозяйственный налог'),
    (32, N'ПСН',              N'Патентная система налогообложения')
) AS source (Code, ShortName, FullName)
ON target.Code = source.Code
WHEN NOT MATCHED THEN
    INSERT (Code, ShortName, FullName) VALUES (source.Code, source.ShortName, source.FullName);

MERGE dbo.PaymentTypes AS target
USING (VALUES
    (1, N'cash',        1031, N'Наличными'),
    (2, N'cashless',    1081, N'Безналичными'),
    (3, N'prepayment',  1215, N'Предварительная оплата (аванс)'),
    (4, N'postpayment', 1216, N'Последующая оплата (кредит)'),
    (5, N'other',       1217, N'Иная форма оплаты')
) AS source (Id, Code, FnsTag, Name)
ON target.Id = source.Id
WHEN NOT MATCHED THEN
    INSERT (Id, Code, FnsTag, Name) VALUES (source.Id, source.Code, source.FnsTag, source.Name);



INSERT INTO dbo.LimitParameterTypes (Id, Code, Name, UnitType, Description)
VALUES 
    (1, N'MAX_REVENUE_YEAR', N'Годовой лимит выручки по СНО', N'KOPECKS', N'Предельный доход для сохранения права на спецрежим'),
    (2, N'MAX_SINGLE_RECEIPT', N'Лимит суммы одного чека', N'KOPECKS', N'Порог для контроля крупных операций / расчетов наличными'),
    (3, N'MAX_REFUND_SHARE', N'Допустимая доля возвратов', N'PERCENT', N'Максимальный процент возвратов от общей выручки за период'),
    (4, N'MAX_CASH_SHARE', N'Порог доли наличных расчетов', N'PERCENT', N'Контроль доли наличной оплаты в общем обороте');

INSERT INTO dbo.ControlLimits (
    ParameterTypeId, SellerInn, TaxSystemCode, PaymentTypeId, 
    AmountKopecks, DecimalValue, ValidFrom, ValidTo, Comment
)
VALUES (
    2,
    NULL,
    NULL,
    1,
    10000000,
    NULL,
    '2026-01-01T00:00:00+02:00',
    NULL,
    N'Лимит расчетов наличными по одному договору/чеку'
);
