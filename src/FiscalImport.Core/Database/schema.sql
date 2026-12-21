CREATE TABLE "FiscalImportPackages" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_FiscalImportPackages" PRIMARY KEY AUTOINCREMENT,
    "FileName" TEXT NOT NULL,
    "Format" TEXT NOT NULL,
    "FileSizeBytes" INTEGER NOT NULL,
    "FileHash" TEXT NOT NULL,
    "ImportedAt" TEXT NOT NULL,
    "SourceName" TEXT NOT NULL,
    "PeriodFrom" TEXT NULL,
    "PeriodTo" TEXT NULL,
    "TotalRecords" INTEGER NOT NULL,
    "ImportedRecords" INTEGER NOT NULL,
    "RejectedRecords" INTEGER NOT NULL,
    "Status" TEXT NOT NULL,
    "ErrorMessage" TEXT NULL,
    "Comment" TEXT NULL
);


CREATE TABLE "FiscalReceipts" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_FiscalReceipts" PRIMARY KEY AUTOINCREMENT,
    "ImportPackageId" INTEGER NOT NULL,
    "FiscalDocumentNumber" INTEGER NOT NULL,
    "FiscalSign" TEXT NOT NULL,
    "FiscalDriveNumber" TEXT NOT NULL,
    "RegistrationNumber" TEXT NOT NULL,
    "TaxpayerInn" TEXT NOT NULL,
    "TaxpayerName" TEXT NULL,
    "OperationType" TEXT NOT NULL,
    "SettlementDate" TEXT NOT NULL,
    "TotalSum" TEXT NOT NULL,
    "CashSum" TEXT NOT NULL,
    "ElectronicSum" TEXT NOT NULL,
    "VatSum" TEXT NOT NULL,
    "TaxationSystem" TEXT NULL,
    "ValidationStatus" TEXT NOT NULL,
    "ValidationMessage" TEXT NULL,
    "SourceRowNumber" INTEGER NOT NULL,
    "RowHash" TEXT NOT NULL,
    CONSTRAINT "FK_FiscalReceipts_FiscalImportPackages" FOREIGN KEY ("ImportPackageId") REFERENCES "FiscalImportPackages" ("Id") ON DELETE CASCADE
);


CREATE TABLE "FiscalSourceRequisites" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_FiscalSourceRequisites" PRIMARY KEY AUTOINCREMENT,
    "ReceiptId" INTEGER NOT NULL,
    "OrdinalPosition" INTEGER NOT NULL,
    "FieldName" TEXT NOT NULL,
    "FieldValue" TEXT NULL,
    "DataType" TEXT NOT NULL,
    "SourceFile" TEXT NULL,
    "SourceLine" INTEGER NOT NULL,
    "IsKey" INTEGER NOT NULL,
    "Comment" TEXT NULL,
    CONSTRAINT "FK_FiscalSourceRequisites_FiscalReceipts" FOREIGN KEY ("ReceiptId") REFERENCES "FiscalReceipts" ("Id") ON DELETE CASCADE
);


CREATE INDEX "IX_FiscalImportPackages_ImportedAt" ON "FiscalImportPackages" ("ImportedAt");


CREATE UNIQUE INDEX "UX_FiscalImportPackages_FileHash" ON "FiscalImportPackages" ("FileHash");


CREATE INDEX "IX_FiscalReceipts_FN_FD" ON "FiscalReceipts" ("FiscalDriveNumber", "FiscalDocumentNumber");


CREATE INDEX "IX_FiscalReceipts_ImportPackageId" ON "FiscalReceipts" ("ImportPackageId");


CREATE INDEX "IX_FiscalReceipts_RowHash" ON "FiscalReceipts" ("RowHash");


CREATE INDEX "IX_FiscalReceipts_SettlementDate" ON "FiscalReceipts" ("SettlementDate");


CREATE INDEX "IX_FiscalReceipts_TaxpayerInn" ON "FiscalReceipts" ("TaxpayerInn");


CREATE INDEX "IX_FiscalSourceRequisites_FieldName" ON "FiscalSourceRequisites" ("FieldName");


CREATE INDEX "IX_FiscalSourceRequisites_ReceiptId" ON "FiscalSourceRequisites" ("ReceiptId");
