-- Deploy the SQL project first. Set prices to the actual rates for each deployment.
-- Reservations and limits cover only applications using the shared usage guard.
-- Periods reset at UTC midnight / the first of the month. Limits begin at deployment;
-- they do not include prior Azure charges or usage by other applications.
-- Company scoring limits count requests with a charge or an unresolved reservation.
-- The current application enforces a maximum of 50 per company even if an existing policy is higher.
-- Unknown outcomes remain reserved. Compare estimates with Azure Cost Management.
IF NOT EXISTS (SELECT 1 FROM dbo.AiUsagePolicy WHERE Id = 1)
    INSERT dbo.AiUsagePolicy (Id, DailyLimitUsd, MonthlyLimitUsd, RequestsPerMinute, ScoresPerCompanyPerDay)
    VALUES (1, 20, 500, 2000, 50);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AiDeploymentPrices WHERE DeploymentName = N'gpt-4.1-mini-1')
    INSERT dbo.AiDeploymentPrices (DeploymentName, RequestKind, InputUsdPerMillion, OutputUsdPerMillion)
    VALUES (N'gpt-4.1-mini-1', 'chat', 0.40, 1.60);
IF NOT EXISTS (SELECT 1 FROM dbo.AiDeploymentPrices WHERE DeploymentName = N'text-embedding-3-small')
    INSERT dbo.AiDeploymentPrices (DeploymentName, RequestKind, InputUsdPerMillion, OutputUsdPerMillion)
    VALUES (N'text-embedding-3-small', 'embedding', 0.02, 0);
GO
