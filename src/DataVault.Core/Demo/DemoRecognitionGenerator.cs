using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using DataVault.Core.Data;
using DataVault.Core.Models;
using DataVault.Core.Recognition;
using DataVault.Core.Storage;
using Microsoft.EntityFrameworkCore;

namespace DataVault.Core.Demo;

/// <summary>
/// Демонстрационные результаты распознавания: файлы JSON/CSV и их сохранение
/// штатным <see cref="DataVaultService"/>. Используются только автономным хостом.
/// </summary>
public sealed class DemoRecognitionGenerator
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly DataVaultService _service;
    private readonly RecordAcceptancePolicy _policy;

    public DemoRecognitionGenerator(
        IDbContextFactory<DataVaultDbContext> factory,
        string demoDirectory,
        RecordAcceptancePolicy? policy = null)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _service = new DataVaultService(factory, policy);
        _policy = policy ?? RecordAcceptancePolicy.Default;
        DemoDirectory = demoDirectory;
    }

    public string DemoDirectory { get; }

    /// <summary>Создаёт четыре исходных демонстрационных пакета (по одному разу).</summary>
    public IReadOnlyList<RecognitionBatchResult> GenerateInitial()
    {
        Directory.CreateDirectory(DemoDirectory);
        var results = new List<RecognitionBatchResult>();

        results.Add(Save(WriteJson("scan_2026_12_ok.json", BuildOkBatch())));
        results.Add(Save(WriteCsv("scan_2026_12_mixed.csv", BuildMixedBatch())));
        results.Add(Save(WriteJson("scan_2026_12_duplicates.json", BuildDuplicatesBatch())));
        results.Add(Save(WriteJson("scan_2026_12_bad.json", BuildBadBatch())));

        return results;
    }

    /// <summary>Создаёт ещё один демонстрационный пакет с уникальными данными.</summary>
    public RecognitionBatchResult GenerateRandom(int seed)
    {
        Directory.CreateDirectory(DemoDirectory);
        var random = new Random(seed);
        var ticks = DateTime.Now.Ticks;
        var batch = BuildRandomBatch(random, ticks);
        var fileName = $"scan_demo_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        var path = WriteJson(fileName, batch);
        return Save(path);
    }

    private RecognitionBatchResult Save(string path)
    {
        var input = RecognitionImportReader.ReadFile(path);
        input.SourceName = Path.GetFileName(path);
        input.SourcePath = path;
        return _service.SaveBatch(input);
    }

    private string WriteJson(string fileName, RecognitionBatchInput batch)
    {
        Directory.CreateDirectory(DemoDirectory);
        var path = Path.Combine(DemoDirectory, fileName);
        batch.SourceName = fileName;
        batch.SourcePath = path;
        File.WriteAllText(path, JsonSerializer.Serialize(batch, JsonOptions), new UTF8Encoding(true));
        return path;
    }

    private string WriteCsv(string fileName, RecognitionBatchInput batch)
    {
        Directory.CreateDirectory(DemoDirectory);
        var path = Path.Combine(DemoDirectory, fileName);
        batch.SourceName = fileName;
        batch.SourcePath = path;

        var builder = new StringBuilder();
        builder.AppendLine("Номер;ФД;ФПД;ФН;ККТ;ИНН;Наименование;ДатаРасчета;ТипОперации;Сумма;Наличными;Безналичными;НДС;СНО;Уверенность");
        foreach (var record in batch.Records)
        {
            var values = new[]
            {
                record.RecordNumber.ToString(CultureInfo.InvariantCulture),
                record.DocumentNumber,
                record.FiscalSign,
                record.FiscalDriveNumber,
                record.KktRegNumber,
                record.Inn,
                record.BuyerName,
                record.ReceiptDate,
                record.OperationType,
                record.Total,
                record.Cash,
                record.Electronic,
                record.Vat,
                record.TaxSystem,
                record.Confidence?.ToString("0.00", CultureInfo.InvariantCulture)
            };

            builder.AppendLine(string.Join(";", values.Select(EscapeCsv)));
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        return path;
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Contains(';') || value.Contains('"') || value.Contains('\r') || value.Contains('\n')
            ? '"' + value.Replace("\"", "\"\"") + '"'
            : value;
    }

    private RecognitionBatchInput BuildOkBatch() => new()
    {
        Format = RecognitionSourceFormat.Json,
        RecognizedAt = new DateTime(2026, 12, 18, 10, 30, 0),
        RecognizerName = "CheckControl OCR",
        RecognizerVersion = "1.0",
        Comment = "Корректный результат распознавания за 18.12.2026",
        Records =
        {
            Draft(1, "9960440301234567", "52001", "1234567890", "0001234567890123", "7701234567",
                "ООО «Ромашка»", "18.12.2026 10:25", "Приход", "1250,50", "1250,50", "0", "208,42", "УСН", 0.97),
            Draft(2, "9960440307654321", "52002", "2345678901", "0007654321098765", "780987654321",
                "ИП Смирнов А. А.", "18.12.2026 11:40", "Расход", "890,00", "0", "890,00", "148,33", "ОСН", 0.93),
            Draft(3, "9960440301112223", "52003", "3456789012", "0001112223334445", "7701112223",
                "ООО «Василёк»", "18.12.2026 12:05", "Возврат прихода", "430,00", "430,00", "0", "71,67", "ПСН", 0.88),
            Draft(4, "9960440304445556", "52004", "4567890123", "0004445556667778", "500100732259",
                "ООО «Север»", "18.12.2026 13:15", "Приход", "15990,00", "0", "15990,00", "2665,00", "ОСН", 0.99)
        }
    };

    private RecognitionBatchInput BuildMixedBatch() => new()
    {
        Format = RecognitionSourceFormat.Csv,
        RecognizedAt = new DateTime(2026, 12, 19, 9, 10, 0),
        RecognizerName = "CheckControl OCR",
        RecognizerVersion = "1.0",
        Comment = "Смешанный результат: корректные записи, низкая уверенность и ошибки полей",
        Records =
        {
            Draft(1, "9960440307778889", "52005", "5678901234", "0007778889990001", "7702223334",
                "ООО «Вектор»", "19.12.2026 08:55", "Приход", "640,50", "640,50", "0", "106,75", "УСН", 0.91),
            Draft(2, "9960440309990001", "52006", "6789012345", "0009990001112223", "7703334445",
                "ООО «Заря»", "19.12.2026 09:05", "Расход", "3120,00", "0", "3120,00", "520,00", "ОСН", 0.86),
            Draft(3, "9960440302223334", "52007", "7890123456", "0002223334445556", "7704445556",
                "ООО «Низкая уверенность»", "19.12.2026 09:06", "Приход", "99,90", "99,90", "0", "16,65", "УСН", 0.42),
            new RecognitionDraft
            {
                RecordNumber = 4,
                Confidence = 0.94,
                DocumentNumber = "52O08",
                FiscalSign = "8901234567",
                FiscalDriveNumber = "9960440303334445",
                KktRegNumber = "0003334445556667",
                Inn = "7705556667",
                BuyerName = "ООО «Ошибка номера ФД»",
                ReceiptDate = "19.12.2026 09:07",
                OperationType = "Приход",
                Total = "450,00",
                Cash = "450,00",
                Electronic = "0",
                Vat = "75,00",
                TaxSystem = "УСН"
            },
            new RecognitionDraft
            {
                RecordNumber = 5,
                Confidence = 0.89,
                DocumentNumber = "52009",
                FiscalSign = "9012345678",
                FiscalDriveNumber = "9960440304445556",
                KktRegNumber = "0004445556667778",
                Inn = "",
                BuyerName = "ООО «Нет ИНН»",
                ReceiptDate = "19.12.2026 09:08",
                OperationType = "Приход",
                Total = "780,00",
                Cash = "0",
                Electronic = "780,00",
                Vat = "130,00",
                TaxSystem = "ОСН"
            }
        }
    };

    private RecognitionBatchInput BuildDuplicatesBatch() => new()
    {
        Format = RecognitionSourceFormat.Json,
        RecognizedAt = new DateTime(2026, 12, 19, 14, 20, 0),
        RecognizerName = "CheckControl OCR",
        RecognizerVersion = "1.0",
        Comment = "Повторная выгрузка: два документа уже есть в базе",
        Records =
        {
            Draft(1, "9960440301234567", "52001", "1234567890", "0001234567890123", "7701234567",
                "ООО «Ромашка»", "18.12.2026 10:25", "Приход", "1250,50", "1250,50", "0", "208,42", "УСН", 0.97),
            Draft(2, "9960440307654321", "52002", "2345678901", "0007654321098765", "780987654321",
                "ИП Смирнов А. А.", "18.12.2026 11:40", "Расход", "890,00", "0", "890,00", "148,33", "ОСН", 0.93),
            Draft(3, "9960440301213141", "52010", "6789012345", "0001213141516171", "7706667778",
                "ООО «Новый документ»", "19.12.2026 14:15", "Приход", "2100,00", "2100,00", "0", "350,00", "УСН", 0.95)
        }
    };

    private RecognitionBatchInput BuildBadBatch() => new()
    {
        Format = RecognitionSourceFormat.Json,
        RecognizedAt = new DateTime(2026, 12, 19, 18, 45, 0),
        RecognizerName = "CheckControl OCR",
        RecognizerVersion = "1.0",
        Comment = "Некорректный результат: ни одна запись не должна быть сохранена",
        Records =
        {
            new RecognitionDraft
            {
                RecordNumber = 1,
                Confidence = 0.31,
                DocumentNumber = "",
                FiscalSign = "123",
                FiscalDriveNumber = "9960440305556667",
                KktRegNumber = "0005556667778889",
                Inn = "7707778889",
                ReceiptDate = "не дата",
                OperationType = "Неизвестная операция",
                Total = "-10,00"
            },
            new RecognitionDraft
            {
                RecordNumber = 2,
                Confidence = 1.5,
                DocumentNumber = "52011",
                FiscalSign = "0123456789",
                FiscalDriveNumber = "9960440306667778",
                KktRegNumber = "0006667778889990",
                Inn = "12345",
                ReceiptDate = "19.12.2026 18:40",
                OperationType = "Приход",
                Total = "abc"
            },
            new RecognitionDraft
            {
                RecordNumber = 3,
                Confidence = 0.95,
                DocumentNumber = "52012",
                FiscalSign = "1123456789",
                FiscalDriveNumber = "9960440307778889",
                KktRegNumber = "0007778889990001",
                Inn = "77088899901",
                ReceiptDate = "19.12.2026 18:41",
                OperationType = "Приход",
                Total = "100,00"
            }
        }
    };

    private RecognitionBatchInput BuildRandomBatch(Random random, long ticks)
    {
        var date = DateTime.Now.Date;
        var buyers = new[] { "ООО «Альфа»", "ООО «Бета»", "ИП Иванов И. И.", "ООО «Гамма»", "АО «Дельта»" };
        var operations = new[] { "Приход", "Расход", "Возврат прихода", "Возврат расхода" };
        var taxSystems = new[] { "ОСН", "УСН", "ПСН" };

        var batch = new RecognitionBatchInput
        {
            Format = RecognitionSourceFormat.Demo,
            RecognizedAt = DateTime.Now,
            RecognizerName = "CheckControl OCR",
            RecognizerVersion = "1.0",
            Comment = "Демонстрационный пакет, созданный по кнопке «Демо-данные»"
        };

        for (var i = 1; i <= 5; i++)
        {
            var total = Math.Round((decimal)random.Next(100, 50000) / 100m, 2);
            var cash = i % 2 == 0 ? 0m : total;
            var electronic = total - cash;
            var vat = Math.Round(total * 20m / 120m, 2);
            var driveNumber = "99604403" + ((ticks + i * 7919) % 100000000).ToString("D8", CultureInfo.InvariantCulture);
            var fd = (ticks + i * 104729) % 900000000 + 100000;
            var fpd = random.NextInt64(1_000_000_000, 9_999_999_999).ToString(CultureInfo.InvariantCulture);
            var kkt = "000" + random.NextInt64(1_000_000_000_000, 9_999_999_999_999).ToString(CultureInfo.InvariantCulture);

            var draft = Draft(
                i,
                driveNumber[..16],
                fd.ToString(CultureInfo.InvariantCulture),
                fpd,
                kkt[..16],
                random.Next(2) == 0 ? "770" + random.Next(1000000, 9999999).ToString(CultureInfo.InvariantCulture) : "770" + random.Next(100000000, 999999999).ToString(CultureInfo.InvariantCulture),
                buyers[random.Next(buyers.Length)],
                date.AddHours(9).AddMinutes(i * 7).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                operations[random.Next(operations.Length)],
                total.ToString("0.00", CultureInfo.InvariantCulture),
                cash.ToString("0.00", CultureInfo.InvariantCulture),
                electronic.ToString("0.00", CultureInfo.InvariantCulture),
                vat.ToString("0.00", CultureInfo.InvariantCulture),
                taxSystems[random.Next(taxSystems.Length)],
                i == 4 ? 0.45 : 0.85 + random.NextDouble() * 0.14);

            if (i == 5)
            {
                draft.Total = "n/a";
            }

            batch.Records.Add(draft);
        }

        return batch;
    }

    private static RecognitionDraft Draft(
        int number,
        string fn,
        string fd,
        string fpd,
        string kkt,
        string inn,
        string buyer,
        string date,
        string operation,
        string total,
        string? cash = null,
        string? electronic = null,
        string? vat = null,
        string? taxSystem = null,
        double confidence = 0.95) => new()
    {
        RecordNumber = number,
        Confidence = confidence,
        DocumentNumber = fd,
        FiscalSign = fpd,
        FiscalDriveNumber = fn,
        KktRegNumber = kkt,
        Inn = inn,
        BuyerName = buyer,
        ReceiptDate = date,
        OperationType = operation,
        Total = total,
        Cash = cash,
        Electronic = electronic,
        Vat = vat,
        TaxSystem = taxSystem
    };
}
