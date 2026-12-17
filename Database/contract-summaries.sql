-- Apply once to an existing database after reviewing the deployment plan.
-- The SQL project contains the equivalent declarative definitions.
IF OBJECT_ID(N'dbo.ContractSummaries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ContractSummaries
    (
        Source VARCHAR(12) NOT NULL,
        AwardId UNIQUEIDENTIFIER NOT NULL,
        Status VARCHAR(12) NOT NULL,
        SourceHash VARBINARY(32) NULL,
        PromptVersion NVARCHAR(100) NULL,
        ModelVersion NVARCHAR(200) NULL,
        Summary NVARCHAR(MAX) NULL,
        GeneratedUtc DATETIME2 NULL,
        RequestedUtc DATETIME2 NOT NULL,
        LeaseId UNIQUEIDENTIFIER NULL,
        LeaseUntilUtc DATETIME2 NULL,
        Attempts INT NOT NULL,
        CONSTRAINT PK_ContractSummaries PRIMARY KEY (Source, AwardId),
        CONSTRAINT CK_ContractSummaries_Source CHECK (Source IN ('sam', 'usaspending')),
        CONSTRAINT CK_ContractSummaries_Status CHECK (Status IN ('queued', 'processing', 'ready', 'failed')),
        CONSTRAINT CK_ContractSummaries_Attempts CHECK (Attempts >= 0)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ContractSummaries') AND name = N'IX_ContractSummaries_Queue')
    CREATE INDEX IX_ContractSummaries_Queue ON dbo.ContractSummaries (Status, RequestedUtc)
        INCLUDE (LeaseUntilUtc, Attempts);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SpendingAwardsRaw') AND name = N'IX_SpendingAwardsRaw_AwardId')
    CREATE INDEX IX_SpendingAwardsRaw_AwardId ON dbo.SpendingAwardsRaw (AwardId)
        INCLUDE (GeneratedAwardId, ImportedUtc);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ContractAwards') AND name = N'IX_ContractAwards_Piid')
    CREATE INDEX IX_ContractAwards_Piid ON dbo.ContractAwards (Piid, ContractId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ContractAwardsRaw') AND name = N'IX_ContractAwardsRaw_ContractId')
    CREATE INDEX IX_ContractAwardsRaw_ContractId ON dbo.ContractAwardsRaw (ContractId, ImportedUtc);
GO
