using System.ComponentModel.DataAnnotations.Schema;

namespace DataVault.Core.Models;

/// <summary>
/// Замечание пакета распознавания: причина отклонения записи или предупреждение
/// (например, низкая уверенность, дубликат, несовпадение сумм).
/// </summary>
public class RecognitionIssue
{
    public int Id { get; set; }

    /// <summary>Пакет, к которому относится замечание.</summary>
    public int BatchId { get; set; }

    public RecognitionBatch? Batch { get; set; }

    public RecognitionIssueSeverity Severity { get; set; }

    public RecognitionIssueScope Scope { get; set; }

    /// <summary>Машиночитаемый код замечания (например, FIELD_TYPE, LOW_CONFIDENCE).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Номер записи в исходном результате распознавания.</summary>
    public int? RecordNumber { get; set; }

    /// <summary>Название поля, к которому относится замечание.</summary>
    public string? FieldName { get; set; }

    /// <summary>Значение поля (фрагмент), вызвавшее замечание.</summary>
    public string? Value { get; set; }

    /// <summary>Текст замечания.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Порядок вывода внутри пакета.</summary>
    public int SortOrder { get; set; }

    [NotMapped]
    public string SeverityText => RecognitionDisplay.Severity(Severity);

    [NotMapped]
    public string ScopeText => RecognitionDisplay.Scope(Scope);

    [NotMapped]
    public string FieldText => string.IsNullOrWhiteSpace(FieldName) ? "—" : FieldName;

    [NotMapped]
    public string ValueText => string.IsNullOrWhiteSpace(Value) ? "—" : Value;

    [NotMapped]
    public string RecordText => RecordNumber is int number ? $"запись {number}" : "пакет";
}
