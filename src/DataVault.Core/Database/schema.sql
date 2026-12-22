CREATE TABLE "DataVaultBatches" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DataVaultBatches" PRIMARY KEY AUTOINCREMENT,
    "SourceName" TEXT NOT NULL,
    "SourcePath" TEXT NULL,
    "Format" TEXT NOT NULL,
    "RecognizedAt" TEXT NOT NULL,
    "ImportedAt" TEXT NOT NULL,
    "RecognizerName" TEXT NULL,
    "RecognizerVersion" TEXT NULL,
    "Comment" TEXT NULL,
    "SourceHash" TEXT NULL,
    "TotalRecords" INTEGER NOT NULL,
    "AcceptedRecords" INTEGER NOT NULL,
    "RejectedRecords" INTEGER NOT NULL,
    "DuplicateRecords" INTEGER NOT NULL,
    "Status" TEXT NOT NULL
);


CREATE TABLE "DataVaultIssues" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DataVaultIssues" PRIMARY KEY AUTOINCREMENT,
    "BatchId" INTEGER NOT NULL,
    "Severity" TEXT NOT NULL,
    "Scope" TEXT NOT NULL,
    "Code" TEXT NOT NULL,
    "RecordNumber" INTEGER NULL,
    "FieldName" TEXT NULL,
    "Value" TEXT NULL,
    "Message" TEXT NOT NULL,
    "SortOrder" INTEGER NOT NULL,
    CONSTRAINT "FK_DataVaultIssues_DataVaultBatches" FOREIGN KEY ("BatchId") REFERENCES "DataVaultBatches" ("Id") ON DELETE CASCADE
);


CREATE TABLE "DataVaultRecords" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DataVaultRecords" PRIMARY KEY AUTOINCREMENT,
    "BatchId" INTEGER NOT NULL,
    "RecordNumber" INTEGER NOT NULL,
    "DocumentNumber" INTEGER NOT NULL,
    "FiscalSign" TEXT NOT NULL,
    "FiscalDriveNumber" TEXT NOT NULL,
    "KktRegNumber" TEXT NOT NULL,
    "Inn" TEXT NOT NULL,
    "BuyerName" TEXT NULL,
    "ReceiptDate" TEXT NOT NULL,
    "OperationType" TEXT NOT NULL,
    "Total" TEXT NOT NULL,
    "Cash" TEXT NULL,
    "Electronic" TEXT NULL,
    "Vat" TEXT NULL,
    "TaxSystem" TEXT NULL,
    "Confidence" REAL NOT NULL,
    "SourceFileName" TEXT NULL,
    "RawPayload" TEXT NULL,
    "ExtraJson" TEXT NULL,
    "SavedAt" TEXT NOT NULL,
    CONSTRAINT "FK_DataVaultRecords_DataVaultBatches" FOREIGN KEY ("BatchId") REFERENCES "DataVaultBatches" ("Id") ON DELETE CASCADE
);


CREATE INDEX "IX_DataVaultBatches_Format" ON "DataVaultBatches" ("Format");


CREATE INDEX "IX_DataVaultBatches_ImportedAt" ON "DataVaultBatches" ("ImportedAt");


CREATE INDEX "IX_DataVaultBatches_RecognizedAt" ON "DataVaultBatches" ("RecognizedAt");


CREATE INDEX "IX_DataVaultBatches_Status" ON "DataVaultBatches" ("Status");


CREATE INDEX "IX_DataVaultIssues_BatchId" ON "DataVaultIssues" ("BatchId");


CREATE INDEX "IX_DataVaultIssues_Code" ON "DataVaultIssues" ("Code");


CREATE INDEX "IX_DataVaultIssues_Severity" ON "DataVaultIssues" ("Severity");


CREATE INDEX "IX_DataVaultRecords_BatchId" ON "DataVaultRecords" ("BatchId");


CREATE INDEX "IX_DataVaultRecords_Inn" ON "DataVaultRecords" ("Inn");


CREATE INDEX "IX_DataVaultRecords_KktRegNumber" ON "DataVaultRecords" ("KktRegNumber");


CREATE INDEX "IX_DataVaultRecords_ReceiptDate" ON "DataVaultRecords" ("ReceiptDate");


CREATE INDEX "IX_DataVaultRecords_SavedAt" ON "DataVaultRecords" ("SavedAt");


CREATE UNIQUE INDEX "UX_DataVaultRecords_FiscalIdentity" ON "DataVaultRecords" ("FiscalDriveNumber", "DocumentNumber", "FiscalSign");


