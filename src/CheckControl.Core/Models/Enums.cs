namespace CheckControl.Core.Models;

/// <summary>Формат импортированного файла.</summary>
public enum FileFormat
{
    Csv,
    Xml,
    Xlsx
}

/// <summary>Состояние обработки пакета импорта.</summary>
public enum PackageStatus
{
    /// <summary>Файл принят, идёт разбор.</summary>
    Processing,

    /// <summary>Все записи файла импортированы без ошибок.</summary>
    Processed,

    /// <summary>Часть записей импортирована, часть отклонена.</summary>
    PartiallyProcessed,

    /// <summary>Файл не удалось разобрать или все записи отклонены.</summary>
    Failed
}

/// <summary>Тип операции расчёта (признак расчёта по ФФД).</summary>
public enum OperationType
{
    /// <summary>Приход.</summary>
    Income,

    /// <summary>Расход.</summary>
    Expense,

    /// <summary>Возврат прихода.</summary>
    IncomeRefund,

    /// <summary>Возврат расхода.</summary>
    ExpenseRefund
}

/// <summary>Результат проверки чека после разбора.</summary>
public enum ValidationStatus
{
    /// <summary>Чек корректен.</summary>
    Valid,

    /// <summary>Чек импортирован, но есть замечания.</summary>
    Warning,

    /// <summary>Чек отклонён (в базу не попадает).</summary>
    Error
}

/// <summary>Результат обработки строки файла (фиксируется в журнале RowLogs).</summary>
public enum RowStatus
{
    /// <summary>Строка обработана успешно.</summary>
    Success,

    /// <summary>Строка обработана с предупреждением (замечания или повтор).</summary>
    Warning,

    /// <summary>Строка отклонена с ошибкой.</summary>
    Error
}
