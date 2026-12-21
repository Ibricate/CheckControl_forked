using System.ComponentModel.DataAnnotations.Schema;

namespace DataVault.Core.Models;

/// <summary>
/// Одна корректно распознанная запись фискального документа, сохранённая в локальной БД.
/// Строки создаются только для записей, прошедших проверку политики приёма;
/// отклонённые записи в таблицу не попадают, причины фиксируются в замечаниях пакета.
/// </summary>
public class RecognizedRecord
{
    public int Id { get; set; }

    /// <summary>Пакет распознавания, в составе которого сохранена запись.</summary>
    public int BatchId { get; set; }

    public RecognitionBatch? Batch { get; set; }

    /// <summary>Номер записи в исходном результате распознавания (1 — первая запись).</summary>
    public int RecordNumber { get; set; }

    /// <summary>Номер фискального документа (ФД).</summary>
    public long DocumentNumber { get; set; }

    /// <summary>Фискальный признак документа (ФПД), ровно 10 цифр.</summary>
    public string FiscalSign { get; set; } = string.Empty;

    /// <summary>Номер фискального накопителя (ФН), 10–16 цифр.</summary>
    public string FiscalDriveNumber { get; set; } = string.Empty;

    /// <summary>Регистрационный номер ККТ, 14–16 цифр.</summary>
    public string KktRegNumber { get; set; } = string.Empty;

    /// <summary>ИНН пользователя, 10 или 12 цифр.</summary>
    public string Inn { get; set; } = string.Empty;

    /// <summary>Наименование покупателя (пользователя).</summary>
    public string? BuyerName { get; set; }

    /// <summary>Дата и время расчёта.</summary>
    public DateTime ReceiptDate { get; set; }

    /// <summary>Тип операции (признак расчёта).</summary>
    public string OperationType { get; set; } = string.Empty;

    /// <summary>Итоговая сумма расчёта.</summary>
    public decimal Total { get; set; }

    /// <summary>Сумма наличными.</summary>
    public decimal? Cash { get; set; }

    /// <summary>Сумма безналичными.</summary>
    public decimal? Electronic { get; set; }

    /// <summary>Сумма НДС.</summary>
    public decimal? Vat { get; set; }

    /// <summary>Система налогообложения.</summary>
    public string? TaxSystem { get; set; }

    /// <summary>Уверенность распознавания от 0 до 1.</summary>
    public double Confidence { get; set; }

    /// <summary>Имя исходного файла распознавания.</summary>
    public string? SourceFileName { get; set; }

    /// <summary>Исходный фрагмент распознавания (может быть обрезан при сохранении).</summary>
    public string? RawPayload { get; set; }

    /// <summary>Дополнительные поля распознавания в формате JSON.</summary>
    public string? ExtraJson { get; set; }

    /// <summary>Дата и время сохранения записи в локальную БД.</summary>
    public DateTime SavedAt { get; set; }

    [NotMapped]
    public string DocumentText => DocumentNumber.ToString(RecognitionDisplay.Culture);

    [NotMapped]
    public string FiscalSignText => FiscalSign;

    [NotMapped]
    public string FiscalDriveNumberText => FiscalDriveNumber;

    [NotMapped]
    public string KktRegNumberText => KktRegNumber;

    [NotMapped]
    public string InnText => Inn;

    [NotMapped]
    public string BuyerText => string.IsNullOrWhiteSpace(BuyerName) ? "—" : BuyerName;

    [NotMapped]
    public string ReceiptDateText => RecognitionDisplay.Date(ReceiptDate);

    [NotMapped]
    public string SavedAtText => RecognitionDisplay.Date(SavedAt);

    [NotMapped]
    public string OperationText => RecognitionDisplay.Operation(OperationType);

    [NotMapped]
    public string TotalText => RecognitionDisplay.Money(Total);

    [NotMapped]
    public string CashText => Cash is decimal cash ? RecognitionDisplay.Money(cash) : "—";

    [NotMapped]
    public string ElectronicText => Electronic is decimal electronic ? RecognitionDisplay.Money(electronic) : "—";

    [NotMapped]
    public string VatText => Vat is decimal vat ? RecognitionDisplay.Money(vat) : "—";

    [NotMapped]
    public string TaxSystemText => string.IsNullOrWhiteSpace(TaxSystem) ? "—" : TaxSystem;

    [NotMapped]
    public string ConfidenceText => RecognitionDisplay.Confidence(Confidence);

    [NotMapped]
    public string SourceText => Batch?.SourceName ?? "—";

    [NotMapped]
    public string BatchText => Batch is null ? "—" : $"№{Batch.Id} · {Batch.SourceName}";

    [NotMapped]
    public string FiscalIdentityText => $"{FiscalDriveNumber} / {DocumentNumber} / {FiscalSign}";

    [NotMapped]
    public string RawText => RawPayload ?? string.Empty;

    [NotMapped]
    public string ExtraText => ExtraJson ?? string.Empty;

    [NotMapped]
    public bool HasRawPayload => !string.IsNullOrWhiteSpace(RawPayload);

    [NotMapped]
    public bool HasExtra => !string.IsNullOrWhiteSpace(ExtraJson);
}
