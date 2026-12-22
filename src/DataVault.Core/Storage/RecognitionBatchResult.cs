using DataVault.Core.Models;

namespace DataVault.Core.Storage;

/// <summary>Результат проверки/сохранения пакета распознавания.</summary>
public sealed class RecognitionBatchResult
{
    /// <summary>Идентификатор сохранённого пакета; <c>null</c> для предпросмотра.</summary>
    public int? BatchId { get; init; }

    public string SourceName { get; init; } = string.Empty;

    public int TotalRecords { get; init; }

    public int AcceptedRecords { get; init; }

    public int RejectedRecords { get; init; }

    public int DuplicateRecords { get; init; }

    public RecognitionBatchStatus Status { get; init; }

    public IReadOnlyList<RecognitionIssue> Issues { get; init; } = Array.Empty<RecognitionIssue>();

    public bool IsSaved => BatchId.HasValue;

    public bool HasAccepted => AcceptedRecords > 0;

    public bool HasErrors => Issues.Any(i => i.Severity == RecognitionIssueSeverity.Error);
}

/// <summary>Сводные показатели локального хранилища распознанных данных.</summary>
public sealed class DataVaultStats
{
    public int BatchesCount { get; init; }

    public int RecordsCount { get; init; }

    public int RejectedRecords { get; init; }

    public int DuplicateRecords { get; init; }

    public decimal TotalSum { get; init; }
}
