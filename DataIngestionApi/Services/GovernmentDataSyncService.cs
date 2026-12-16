using System.Globalization;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public sealed class GovernmentDataSyncService(
    IServiceScopeFactory scopeFactory,
    GovernmentDataSyncControl control,
    ILogger<GovernmentDataSyncService> logger) : BackgroundService
{
    private static readonly TimeSpan OpportunitiesInterval = TimeSpan.FromHours(4);
    private static readonly TimeSpan GrantsInterval = TimeSpan.FromHours(12);
    private static readonly TimeSpan AwardsInterval = TimeSpan.FromHours(12);
    private const int OpportunitiesPageSize = 1000;
    private const int ContractAwardsPageSize = 100;
    private const int SpendingAwardsPageSize = 100;

    private static readonly string[] SpendingAwardBaseFields =
    [
        "Award ID", "Recipient Name", "Recipient UEI", "Recipient DUNS Number", "Recipient Location",
        "recipient_id", "Awarding Agency", "Awarding Agency Code", "Awarding Sub Agency",
        "Awarding Sub Agency Code", "Funding Agency", "Funding Agency Code", "Funding Sub Agency",
        "Funding Sub Agency Code", "Place of Performance City Code", "Place of Performance State Code",
        "Place of Performance Country Code", "Place of Performance Zip5", "Primary Place of Performance",
        "Description", "Last Modified Date", "Base Obligation Date", "prime_award_recipient_id",
        "generated_internal_id", "def_codes", "COVID-19 Obligations", "COVID-19 Outlays",
        "Infrastructure Obligations", "Infrastructure Outlays"
    ];

    private static readonly SpendingAwardCategory[] SpendingAwardCategories =
    [
        new(["A", "B", "C", "D"],
            [.. SpendingAwardBaseFields, "Start Date", "End Date", "Award Amount", "Total Outlays", "Contract Award Type", "NAICS", "PSC"]),
        new(["IDV_A", "IDV_B", "IDV_B_A", "IDV_B_B", "IDV_B_C", "IDV_C", "IDV_D", "IDV_E"],
            [.. SpendingAwardBaseFields, "Start Date", "Award Amount", "Total Outlays", "Contract Award Type", "Last Date to Order", "NAICS", "PSC"]),
        new(["07", "08"],
            [.. SpendingAwardBaseFields, "Issued Date", "Loan Value", "Subsidy Cost", "SAI Number", "CFDA Number", "Assistance Listings", "primary_assistance_listing"]),
        new(["02", "03", "04", "05", "06", "09", "10", "11", "-1"],
            [.. SpendingAwardBaseFields, "Start Date", "End Date", "Award Amount", "Total Outlays", "Award Type", "SAI Number", "CFDA Number", "Assistance Listings", "primary_assistance_listing"])
    ];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await control.WaitForEnabledAsync(stoppingToken);
            logger.LogInformation("Government data ingestion schedules enabled.");

            using var scheduleCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            var schedules = Task.WhenAll(
                RunScheduleAsync("SAM opportunities", OpportunitiesInterval, SyncOpportunitiesAsync, scheduleCancellation.Token),
                RunScheduleAsync("Grants.gov opportunities", GrantsInterval, SyncGrantsGovOpportunitiesAsync, scheduleCancellation.Token),
                RunScheduleAsync("USAspending awards", AwardsInterval, SyncSpendingAwardsAsync, scheduleCancellation.Token),
                RunScheduleAsync("SAM contract awards", AwardsInterval, SyncContractAwardsAsync, scheduleCancellation.Token));

            try
            {
                await control.WaitForDisabledAsync(stoppingToken);
            }
            finally
            {
                await scheduleCancellation.CancelAsync();
                try
                {
                    await schedules;
                }
                catch (OperationCanceledException) when (scheduleCancellation.IsCancellationRequested)
                {
                }
            }

            logger.LogInformation("Government data ingestion schedules disabled.");
        }
    }

    private async Task SyncGrantsGovOpportunitiesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var ingestionService = scope.ServiceProvider.GetRequiredService<IGrantsGovOpportunityIngestionService>();
        await ingestionService.IngestAsync(includeResponsePayloads: false, cancellationToken);
    }

    private async Task RunScheduleAsync(
        string name,
        TimeSpan interval,
        Func<CancellationToken, Task> sync,
        CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(interval);
        do
        {
            try
            {
                await sync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Scheduled {SyncName} sync failed.", name);
            }
        }
        while (await timer.WaitForNextTickAsync(cancellationToken));
    }

    private async Task SyncOpportunitiesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<GovernmentDataRepository>();
        var client = scope.ServiceProvider.GetRequiredService<SamContractOpportunitiesClient>();
        var now = DateTime.UtcNow;
        var cutoff = now.AddHours(-24);
        var lastSuccessfulSync = await repository.GetLastSuccessfulSyncUtcAsync("SAM_OPPORTUNITIES", cancellationToken);
        var postedFrom = lastSuccessfulSync is { } lastSync && lastSync < cutoff ? lastSync : cutoff;

        var opportunities = new List<SamContractOpportunity>();
        var offset = 0;
        while (true)
        {
            var page = await client.GetContractOpportunitiesAsync(
                postedFrom, now, OpportunitiesPageSize, offset, cancellationToken);
            opportunities.AddRange(page.OpportunitiesData);
            if (page.OpportunitiesData.Count == 0 || offset + page.OpportunitiesData.Count >= page.TotalRecords)
            {
                break;
            }

            offset += page.OpportunitiesData.Count;
        }

        await repository.SaveScheduledOpportunitiesAsync(
            new GetSamContractOpportunitiesResponse { OpportunitiesData = opportunities }, cancellationToken);
        logger.LogInformation("Scheduled SAM opportunities sync persisted {RecordCount} records.", opportunities.Count);
    }

    private async Task SyncSpendingAwardsAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<GovernmentDataRepository>();
        var client = scope.ServiceProvider.GetRequiredService<UsaSpendingAwardsClient>();
        var now = DateTime.UtcNow;
        var cutoff = now.AddDays(-7);
        var lastSuccessfulSync = await repository.GetLastSuccessfulSyncUtcAsync("USA_SPENDING", cancellationToken);
        var startDate = lastSuccessfulSync is { } lastSync && lastSync < cutoff ? lastSync : cutoff;
        var results = new List<Dictionary<string, System.Text.Json.JsonElement>>();
        foreach (var category in SpendingAwardCategories)
        {
            var pageNumber = 1;
            PostUsaSpendingAwardsResponse page;
            do
            {
                var request = new PostUsaSpendingAwardsRequest
                {
                    Filters = new PostUsaSpendingAwardsFilters
                    {
                        AwardTypeCodes = category.AwardTypeCodes,
                        TimePeriod =
                        [
                            new PostUsaSpendingAwardsTimePeriod
                            {
                                StartDate = startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                                EndDate = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                            }
                        ]
                    },
                    Fields = category.Fields,
                    Page = pageNumber,
                    Limit = SpendingAwardsPageSize
                };
                page = await client.SearchAsync(request, cancellationToken);
                results.AddRange(page.Results);
                if (page.PageMetadata?.HasNext == true && page.Results.Count == 0)
                {
                    throw new InvalidOperationException("USAspending.gov indicated another page but returned no records.");
                }

                pageNumber++;
            }
            while (page.PageMetadata?.HasNext == true);
        }

        await repository.SaveScheduledSpendingAwardsAsync(
            new PostUsaSpendingAwardsResponse { Results = results }, cancellationToken);
        logger.LogInformation("Scheduled USAspending sync persisted {RecordCount} records.", results.Count);
    }

    private async Task SyncContractAwardsAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<GovernmentDataRepository>();
        var client = scope.ServiceProvider.GetRequiredService<SamContractAwardsClient>();
        var now = DateTime.UtcNow;
        var cutoff = now.AddDays(-7);
        var lastSuccessfulSync = await repository.GetLastSuccessfulSyncUtcAsync("SAM_CONTRACT_AWARDS", cancellationToken);
        var dateFrom = lastSuccessfulSync is { } lastSync && lastSync < cutoff ? lastSync : cutoff;
        var awards = new List<SamContractAwardSummary>();
        var offset = 1;
        while (true)
        {
            var request = new GetSamContractAwardsInput
            {
                DateSignedFrom = dateFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                DateSignedTo = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                IncludeSections = "coreData,awardDetails",
                Limit = ContractAwardsPageSize,
                Offset = offset
            };
            var page = await client.GetSamContractAwardsAsync(request, cancellationToken);
            awards.AddRange(page.AwardSummary);
            if (page.AwardSummary.Count == 0 || page.AwardSummary.Count < ContractAwardsPageSize)
            {
                break;
            }

            offset += page.AwardSummary.Count;
        }

        await repository.SaveScheduledContractAwardsAsync(
            new GetSamContractAwardsResponse { AwardSummary = awards }, cancellationToken);
        logger.LogInformation("Scheduled SAM contract-awards sync persisted {RecordCount} records.", awards.Count);
    }

    private sealed record SpendingAwardCategory(string[] AwardTypeCodes, string[] Fields);
}
