using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DataVault.Core.Models;

namespace DataVault.Core.Recognition;

/// <summary>Ошибка чтения файла результатов распознавания.</summary>
public sealed class RecognitionImportException : Exception
{
    public RecognitionImportException(string message)
        : base(message)
    {
    }

    public RecognitionImportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Чтение результатов распознавания из JSON и CSV. Поддерживаются как типовые английские
/// имена полей, так и русские названия (ФД, ФПД, ФН, ККТ, ИНН, дата расчёта, сумма и т. д.).
/// </summary>
public static class RecognitionImportReader
{
    /// <summary>Читает файл результатов распознавания (JSON или CSV).</summary>
    public static RecognitionBatchInput ReadFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Не задан путь к файлу результатов распознавания.", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new RecognitionImportException($"Файл не найден: {path}");
        }

        var bytes = File.ReadAllBytes(path);
        var text = TextFileDecoder.Decode(bytes).Text;
        var extension = Path.GetExtension(path).ToLowerInvariant();
        var trimmed = text.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
        var looksJson = trimmed.StartsWith('{') || trimmed.StartsWith('[');
        var looksXml = trimmed.StartsWith('<');

        RecognitionBatchInput batch;
        if (extension == ".json" || (extension is not ".csv" and not ".txt" and not ".tsv" && looksJson))
        {
            batch = ReadJson(text, Path.GetFileName(path));
        }
        else if (looksXml)
        {
            throw new RecognitionImportException(
                "XML не поддерживается этим модулем: ожидается JSON или CSV с результатами распознавания.");
        }
        else
        {
            batch = ReadCsv(text, Path.GetFileName(path));
        }

        batch.SourceName = Path.GetFileName(path);
        batch.SourcePath = Path.GetFullPath(path);
        batch.SourceHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        if (batch.RecognizedAt == default)
        {
            batch.RecognizedAt = File.GetLastWriteTime(path);
        }

        return batch;
    }

    /// <summary>Читает JSON-строку с результатами распознавания.</summary>
    public static RecognitionBatchInput ReadJson(string json, string? sourceName = null)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
        }
        catch (JsonException ex)
        {
            throw new RecognitionImportException("Некорректный JSON результатов распознавания: " + ex.Message, ex);
        }

        using (document)
        {
            var root = document.RootElement;
            var batch = new RecognitionBatchInput
            {
                SourceName = sourceName ?? "Результат распознавания",
                Format = RecognitionSourceFormat.Json,
                RecognizedAt = DateTime.Now
            };

            if (root.ValueKind == JsonValueKind.Array)
            {
                FillRecords(batch, root);
                return batch;
            }

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new RecognitionImportException(
                    "Корень JSON должен быть объектом с полем records или массивом записей.");
            }

            batch.SourceName = GetString(root, "sourceName", "source", "name") ?? batch.SourceName;
            batch.RecognizerName = GetString(root, "recognizerName", "recognizer", "engine");
            batch.RecognizerVersion = GetString(root, "recognizerVersion", "version");
            batch.Comment = GetString(root, "comment", "description");
            var recognizedAt = GetString(root, "recognizedAt", "recognizedAtUtc", "dateTime");
            if (recognizedAt is not null && RecognitionValueParser.TryParseDate(recognizedAt, out var parsedDate))
            {
                batch.RecognizedAt = parsedDate;
            }

            if (TryGetProperty(root, out var records, "records", "items", "documents", "results") &&
                records.ValueKind == JsonValueKind.Array)
            {
                FillRecords(batch, records);
                return batch;
            }

            // Объект без массива records может быть одной распознанной записью.
            var single = ReadRecord(root, 1);
            batch.Records.Add(single);
            return batch;
        }
    }

    /// <summary>Читает CSV-строку с результатами распознавания.</summary>
    public static RecognitionBatchInput ReadCsv(string csv, string? sourceName = null)
    {
        var parsed = CsvFileReader.Parse(csv);
        if (!parsed.Success)
        {
            throw new RecognitionImportException(parsed.ErrorMessage ?? "Некорректный CSV.");
        }

        if (parsed.Rows.Count == 0)
        {
            throw new RecognitionImportException("CSV не содержит строк с результатами распознавания.");
        }

        var batch = new RecognitionBatchInput
        {
            SourceName = sourceName ?? "Результат распознавания",
            Format = RecognitionSourceFormat.Csv,
            RecognizedAt = DateTime.Now
        };

        var header = parsed.Rows[0].Values;
        for (var rowIndex = 1; rowIndex < parsed.Rows.Count; rowIndex++)
        {
            var row = parsed.Rows[rowIndex];
            var draft = new RecognitionDraft
            {
                RecordNumber = rowIndex,
                SourceFileName = batch.SourceName
            };

            for (var column = 0; column < header.Count; column++)
            {
                var headerName = header[column];
                if (string.IsNullOrWhiteSpace(headerName))
                {
                    continue;
                }

                var value = column < row.Values.Count ? row.Values[column] : null;
                var canonical = FieldAliases.Resolve(headerName);
                if (canonical is not null)
                {
                    FieldAliases.Apply(draft, canonical, value);
                }
                else if (!string.IsNullOrWhiteSpace(value))
                {
                    draft.ExtraFields ??= new Dictionary<string, string?>();
                    draft.ExtraFields[headerName.Trim()] = value.Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(draft.SourceFileName))
            {
                draft.SourceFileName = batch.SourceName;
            }

            batch.Records.Add(draft);
        }

        return batch;
    }

    private static void FillRecords(RecognitionBatchInput batch, JsonElement array)
    {
        var index = 1;
        foreach (var element in array.EnumerateArray())
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                batch.Records.Add(ReadRecord(element, index));
            }

            index++;
        }
    }

    private static RecognitionDraft ReadRecord(JsonElement element, int fallbackNumber)
    {
        var draft = new RecognitionDraft { RecordNumber = fallbackNumber };
        var rawText = element.GetRawText();

        foreach (var property in element.EnumerateObject())
        {
            var value = ValueToText(property.Value);
            var canonical = FieldAliases.Resolve(property.Name);
            if (canonical is not null)
            {
                FieldAliases.Apply(draft, canonical, value);
            }
            else
            {
                draft.ExtraFields ??= new Dictionary<string, string?>();
                draft.ExtraFields[property.Name] = value;
            }
        }

        if (draft.RecordNumber <= 0)
        {
            draft.RecordNumber = fallbackNumber;
        }

        draft.RawPayload ??= rawText;
        return draft;
    }

    private static string? ValueToText(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Object or JsonValueKind.Array => value.GetRawText(),
        _ => value.GetRawText()
    };

    private static string? GetString(JsonElement obj, params string[] names)
    {
        foreach (var name in names)
        {
            if (TryGetProperty(obj, out var value, name) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }
        }

        return null;
    }

    private static bool TryGetProperty(JsonElement obj, out JsonElement value, params string[] names)
    {
        foreach (var property in obj.EnumerateObject())
        {
            foreach (var name in names)
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }
}
