using System.Text.Json;
using Microsoft.Extensions.Options;
using GovernmentDataAiWorker.Models.CompanyProfiles;
using GovernmentDataAiWorker.Services;
using AiUsage;

namespace GovernmentDataAiWorker;

public sealed class CompanyProfileWorker(
    CompanyProfileRepository repository,
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerOptions> options,
    ILogger<CompanyProfileWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        string? afterCompanyUei = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            IReadOnlyList<AiCompanyProfileInput> companies;
            try
            {
                companies = await repository.GetPendingAsync(afterCompanyUei, settings.BatchSize, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to read companies for AI profile generation; retrying after the poll interval.");
                await timer.WaitForNextTickAsync(stoppingToken);
                afterCompanyUei = null;
                continue;
            }

            if (companies.Count == 0)
            {
                afterCompanyUei = null;
                await timer.WaitForNextTickAsync(stoppingToken);
                continue;
            }

            foreach (var company in companies)
            {
                afterCompanyUei = company.CompanyUei;
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<ICompanyProfileAiService>();
                    var result = await aiService.GenerateProfileAsync(company, stoppingToken);
                    var profile = new AiCompanyProfile(
                        company.CompanyUei,
                        company.CompanyName,
                        result.ExecutiveSummary,
                        JsonSerializer.Serialize(result.CoreCapabilities),
                        JsonSerializer.Serialize(result.IndustryKeywords),
                        JsonSerializer.Serialize(result.PreferredAgencies),
                        JsonSerializer.Serialize(result.PreferredNaics),
                        company.SourceAwardCount,
                        company.SourceLastSyncedUtc,
                        company.SourceEvidenceHash,
                        company.PromptVersion,
                        company.ModelVersion);
                    await repository.SaveAsync(profile, stoppingToken);
                    logger.LogInformation("Generated AI company profile for UEI {CompanyUei}.", company.CompanyUei);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (AiUsageUnavailableException exception)
                {
                    logger.LogWarning("Company profiling deferred: {Reason}", exception.Message);
                    afterCompanyUei = null;
                    await timer.WaitForNextTickAsync(stoppingToken);
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Company profile generation or persistence failed for UEI {CompanyUei}.", company.CompanyUei);
                }
            }
        }
    }
}
