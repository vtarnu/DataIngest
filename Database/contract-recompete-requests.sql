-- Apply once to an existing database if not deploying the SQL project.
IF OBJECT_ID(N'dbo.AiContractRecompeteRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AiContractRecompeteRequests
    (
        ContractAwardId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_AiContractRecompeteRequests PRIMARY KEY,
        Status VARCHAR(12) NOT NULL,
        SourceHash VARBINARY(32) NOT NULL,
        PromptVersion NVARCHAR(100) NOT NULL,
        ModelVersion NVARCHAR(200) NOT NULL,
        RequestedUtc DATETIME2 NOT NULL,
        LeaseId UNIQUEIDENTIFIER NULL,
        LeaseUntilUtc DATETIME2 NULL,
        Attempts INT NOT NULL,
        CONSTRAINT FK_AiContractRecompeteRequests_ContractAwards
            FOREIGN KEY (ContractAwardId) REFERENCES dbo.ContractAwards(Id),
        CONSTRAINT CK_AiContractRecompeteRequests_Status
            CHECK (Status = 'failed' OR Status = 'ready' OR Status = 'processing' OR Status = 'queued'),
        CONSTRAINT CK_AiContractRecompeteRequests_Attempts CHECK (Attempts >= 0)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE object_id = OBJECT_ID(N'dbo.AiContractRecompeteRequests')
                 AND name = N'IX_AiContractRecompeteRequests_Queue')
    CREATE INDEX IX_AiContractRecompeteRequests_Queue
        ON dbo.AiContractRecompeteRequests (Status, RequestedUtc)
        INCLUDE (LeaseUntilUtc, Attempts);
GO
