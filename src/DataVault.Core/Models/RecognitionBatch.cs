using System.ComponentModel.DataAnnotations.Schema;

namespace DataVault.Core.Models;

/// <summary>
/// Пакет результатов распознавания: один импортированный файл или один вызов API.
/// Хранит счётчики, статус и замечания, по которым видно, почему часть записей не сохранена.
/// </summary>
public class RecognitionBatch
{
    public int Id { get; set; }

    /// <summary>Имя источника (обычно имя файла распознавания).</summary>
    public string SourceName { get; set; } = string.Empty;

    /// <summary>Полный путь к исходному файлу на момент импорта.</summary>
    public string? SourcePath { get; set; }

    /// <summary>Формат источника.</summary>
    public RecognitionSourceFormat Format { get; set; }

    /// <summary>Дата и время распознавания (из результата или время импорта).</summary>
    public DateTime RecognizedAt { get; set; }

    /// <summary>Дата и время сохранения пакета в локальную БД.</summary>
    public DateTime ImportedAt { get; set; }

    /// <summary>Наименование распознавателя (модуля/сервиса).</summary>
    public string? RecognizerName { get; set; }

    /// <summary>Версия распознавателя.</summary>
    public string? RecognizerVersion { get; set; }

    /// <summary>Комментарий к пакету.</summary>
    public string? Comment { get; set; }

    /// <summary>SHA-256 исходного файла (если пакет создан из файла).</summary>
    public string? SourceHash { get; set; }

    /// <summary>Всего записей в результате распознавания.</summary>
    public int TotalRecords { get; set; }

    /// <summary>Сохранено корректных записей.</summary>
    public int AcceptedRecords { get; set; }

    /// <summary>Отклонено записей (ошибки распознавания/проверки).</summary>
    public int RejectedRecords { get; set; }

    /// <summary>Пропущено дубликатов (уже сохранённые фискальные документы).</summary>
    public int DuplicateRecords { get; set; }

    /// <summary>Итоговый статус пакета.</summary>
    public RecognitionBatchStatus Status { get; set; }

    /// <summary>Сохранённые корректные записи пакета.</summary>
    public List<RecognizedRecord> Records { get; set; } = new();

    /// <summary>Замечания пакета: причины отклонения и предупреждения.</summary>
    public List<RecognitionIssue> Issues { get; set; } = new();

    [NotMapped]
    public string FormatText => RecognitionDisplay.Format(Format);

    [NotMapped]
    public string StatusText => RecognitionDisplay.BatchStatus(Status);

    [NotMapped]
    public string RecognizedAtText => RecognitionDisplay.Date(RecognizedAt);

    [NotMapped]
    public string ImportedAtText => RecognitionDisplay.Date(ImportedAt);

    [NotMapped]
    public string RecognizerText
    {
        get
        {
            if (string.IsNullOrWhiteSpace(RecognizerName))
            {
                return "—";
            }

            return string.IsNullOrWhiteSpace(RecognizerVersion)
                ? RecognizerName
                : $"{RecognizerName} {RecognizerVersion}";
        }
    }

    [NotMapped]
    public string SourcePathText => string.IsNullOrWhiteSpace(SourcePath) ? "—" : SourcePath;

    [NotMapped]
    public string CommentText => string.IsNullOrWhiteSpace(Comment) ? "—" : Comment;

    [NotMapped]
    public string HashText => string.IsNullOrWhiteSpace(SourceHash) ? "—" : SourceHash;

    [NotMapped]
    public string CountersText =>
        $"всего {TotalRecords} · сохранено {AcceptedRecords} · отклонено {RejectedRecords} · дубликатов {DuplicateRecords}";

    [NotMapped]
    public string AcceptedRateText => TotalRecords == 0
        ? "0 %"
        : ((double)AcceptedRecords / TotalRecords).ToString("P0", RecognitionDisplay.Culture);

    [NotMapped]
    public int IssuesCount => Issues.Count;

    [NotMapped]
    public bool HasIssues => Issues.Count > 0;

    [NotMapped]
    public bool HasComment => !string.IsNullOrWhiteSpace(Comment);
}
