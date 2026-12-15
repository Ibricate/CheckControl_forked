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
