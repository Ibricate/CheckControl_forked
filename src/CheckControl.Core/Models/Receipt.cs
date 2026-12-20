using System.ComponentModel.DataAnnotations.Schema;

namespace CheckControl.Core.Models;

/// <summary>
/// Кассовый чек (фискальный документ), разобранный из пакета импорта.
/// Хранит нормализованные реквизиты, пригодные для поиска и отчётности.
/// </summary>
public class Receipt
{
    public long Id { get; set; }

    /// <summary>Пакет импорта, из которого получен чек.</summary>
    public int ImportPackageId { get; set; }

    public ImportPackage? ImportPackage { get; set; }

    /// <summary>
    /// Уникальный идентификатор чека: SHA-256 по ключевым реквизитам
    /// (ФН, ФД, ФПД, ИНН, дата/время, сумма, тип операции).
    /// </summary>
    public string CheckUid { get; set; } = string.Empty;

    /// <summary>Номер фискального документа (ФД).</summary>
    public long FiscalDocumentNumber { get; set; }

    /// <summary>Тип фискального документа (Тип ФД).</summary>
    public string? FiscalDocType { get; set; }

    /// <summary>Номер смены.</summary>
    public int? ShiftNumber { get; set; }

    /// <summary>Фискальный признак документа (ФПД / ФП).</summary>
    public string FiscalSign { get; set; } = string.Empty;

    /// <summary>Номер фискального накопителя (ФН).</summary>
    public string FiscalDriveNumber { get; set; } = string.Empty;

    /// <summary>Регистрационный номер ККТ (РНМ).</summary>
    public string RegistrationNumber { get; set; } = string.Empty;

    /// <summary>Имя магазина.</summary>
    public string? ShopName { get; set; }

    /// <summary>Имя кассы.</summary>
    public string? CashRegisterName { get; set; }

    /// <summary>Место / адрес расчётов (тег 1009).</summary>
    public string? SettlementAddress { get; set; }

    /// <summary>Кассир.</summary>
    public string? CashierName { get; set; }

    /// <summary>ИНН кассира.</summary>
    public string? CashierInn { get; set; }

    /// <summary>ИНН налогоплательщика (пользователя ККТ).</summary>
    public string TaxpayerInn { get; set; } = string.Empty;

    /// <summary>Наименование налогоплательщика / организации (ИП / ООО).</summary>
    public string? TaxpayerName { get; set; }

    /// <summary>Тип операции расчёта (признак расчёта).</summary>
    public OperationType OperationType { get; set; }

    /// <summary>Дата и время расчёта.</summary>
    public DateTime SettlementDate { get; set; }

    /// <summary>Итоговая сумма чека.</summary>
    public decimal TotalSum { get; set; }

    /// <summary>Оплачено наличными.</summary>
    public decimal CashSum { get; set; }

    /// <summary>Оплачено электронными средствами (безнал).</summary>
    public decimal ElectronicSum { get; set; }

    /// <summary>Итоговая сумма НДС.</summary>
    public decimal VatSum { get; set; }

    /// <summary>Система налогообложения (СНО / тип налогообложения).</summary>
    public string? TaxationSystem { get; set; }

    /// <summary>Результат проверки чека при импорте.</summary>
    public ValidationStatus ValidationStatus { get; set; }

    /// <summary>Замечания проверки (если есть).</summary>
    public string? ValidationMessage { get; set; }

    /// <summary>Номер строки/записи в исходном файле.</summary>
    public int SourceRowNumber { get; set; }

    /// <summary>SHA-256 исходной записи — контроль дублей.</summary>
    public string RowHash { get; set; } = string.Empty;

    /// <summary>Исходные реквизиты записи (как они были в файле).</summary>
    public List<SourceRequisite> Requisites { get; set; } = new();

    [NotMapped]
    public string OperationText => DisplayText.Operation(OperationType);

    [NotMapped]
    public string ValidationText => DisplayText.Validation(ValidationStatus);

    [NotMapped]
    public string PackageName => ImportPackage?.FileName ?? "—";

    [NotMapped]
    public string SettlementDateText => SettlementDate.ToString("dd.MM.yyyy HH:mm", DisplayText.Culture);

    [NotMapped]
    public string ReceiptTitle => $"ФД {FiscalDocumentNumber} от {SettlementDate.ToString("dd.MM.yyyy HH:mm", DisplayText.Culture)}";

    [NotMapped]
    public string TotalSumText => $"{TotalSum.ToString("N2", DisplayText.Culture)} ₽";

    [NotMapped]
    public string ShortUid => CheckUid.Length > 12 ? CheckUid[..12] + "…" : CheckUid;

    [NotMapped]
    public bool HasValidationIssues => ValidationStatus != ValidationStatus.Valid;
}
