using DataVault.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace DataVault.Core.Data;

/// <summary>
/// Контекст EF Core модуля сохранения распознанных данных. Схема:
/// DataVaultBatches (1) ──&lt; DataVaultRecords (Cascade);
/// DataVaultBatches (1) ──&lt; DataVaultIssues (Cascade).
/// </summary>
public class DataVaultDbContext : DbContext
{
    public DataVaultDbContext(DbContextOptions<DataVaultDbContext> options)
        : base(options)
    {
    }

    /// <summary>Пакеты результатов распознавания.</summary>
    public DbSet<RecognitionBatch> Batches => Set<RecognitionBatch>();

    /// <summary>Корректно распознанные и сохранённые записи.</summary>
    public DbSet<RecognizedRecord> Records => Set<RecognizedRecord>();

    /// <summary>Замечания пакетов: причины отклонения и предупреждения.</summary>
    public DbSet<RecognitionIssue> Issues => Set<RecognitionIssue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RecognitionBatch>(e =>
        {
            e.ToTable("DataVaultBatches");
            e.HasKey(x => x.Id);

            e.Property(x => x.SourceName).IsRequired().HasMaxLength(260);
            e.Property(x => x.SourcePath).HasMaxLength(500);
            e.Property(x => x.RecognizerName).HasMaxLength(200);
            e.Property(x => x.RecognizerVersion).HasMaxLength(50);
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.Property(x => x.SourceHash).HasMaxLength(64);

            e.Property(x => x.Format).HasConversion<string>().HasMaxLength(8);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(x => x.RecognizedAt).HasDatabaseName("IX_DataVaultBatches_RecognizedAt");
            e.HasIndex(x => x.ImportedAt).HasDatabaseName("IX_DataVaultBatches_ImportedAt");
            e.HasIndex(x => x.Status).HasDatabaseName("IX_DataVaultBatches_Status");
            e.HasIndex(x => x.Format).HasDatabaseName("IX_DataVaultBatches_Format");
        });

        modelBuilder.Entity<RecognizedRecord>(e =>
        {
            e.ToTable("DataVaultRecords");
            e.HasKey(x => x.Id);

            e.Property(x => x.FiscalSign).IsRequired().HasMaxLength(10);
            e.Property(x => x.FiscalDriveNumber).IsRequired().HasMaxLength(16);
            e.Property(x => x.KktRegNumber).IsRequired().HasMaxLength(16);
            e.Property(x => x.Inn).IsRequired().HasMaxLength(12);
            e.Property(x => x.BuyerName).HasMaxLength(300);
            e.Property(x => x.OperationType).IsRequired().HasMaxLength(60);
            e.Property(x => x.TaxSystem).HasMaxLength(100);
            e.Property(x => x.SourceFileName).HasMaxLength(260);
            e.Property(x => x.RawPayload).HasMaxLength(4000);
            e.Property(x => x.ExtraJson).HasMaxLength(8000);

            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.Cash).HasPrecision(18, 2);
            e.Property(x => x.Electronic).HasPrecision(18, 2);
            e.Property(x => x.Vat).HasPrecision(18, 2);

            e.HasOne(x => x.Batch)
                .WithMany(b => b.Records)
                .HasForeignKey(x => x.BatchId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_DataVaultRecords_DataVaultBatches");

            // Один и тот же фискальный документ сохраняется один раз:
            // идентификатор = ФН + номер ФД + ФПД.
            e.HasIndex(x => new { x.FiscalDriveNumber, x.DocumentNumber, x.FiscalSign })
                .IsUnique()
                .HasDatabaseName("UX_DataVaultRecords_FiscalIdentity");

            e.HasIndex(x => x.BatchId).HasDatabaseName("IX_DataVaultRecords_BatchId");
            e.HasIndex(x => x.ReceiptDate).HasDatabaseName("IX_DataVaultRecords_ReceiptDate");
            e.HasIndex(x => x.SavedAt).HasDatabaseName("IX_DataVaultRecords_SavedAt");
            e.HasIndex(x => x.Inn).HasDatabaseName("IX_DataVaultRecords_Inn");
            e.HasIndex(x => x.KktRegNumber).HasDatabaseName("IX_DataVaultRecords_KktRegNumber");
        });

        modelBuilder.Entity<RecognitionIssue>(e =>
        {
            e.ToTable("DataVaultIssues");
            e.HasKey(x => x.Id);

            e.Property(x => x.Code).IsRequired().HasMaxLength(60);
            e.Property(x => x.FieldName).HasMaxLength(100);
            e.Property(x => x.Value).HasMaxLength(500);
            e.Property(x => x.Message).IsRequired().HasMaxLength(2000);

            e.Property(x => x.Severity).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Scope).HasConversion<string>().HasMaxLength(16);

            e.HasOne(x => x.Batch)
                .WithMany(b => b.Issues)
                .HasForeignKey(x => x.BatchId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_DataVaultIssues_DataVaultBatches");

            e.HasIndex(x => x.BatchId).HasDatabaseName("IX_DataVaultIssues_BatchId");
            e.HasIndex(x => x.Severity).HasDatabaseName("IX_DataVaultIssues_Severity");
            e.HasIndex(x => x.Code).HasDatabaseName("IX_DataVaultIssues_Code");
        });
    }
}
