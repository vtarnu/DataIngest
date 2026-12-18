using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using GovernmentDataAiWorker.Models.AgencyRecommendations;
using GovernmentDataAiWorker.Services;
using AiUsage;

namespace GovernmentDataAiWorker;

public sealed class AgencyRecommendationWorker(
    AgencyRecommendationRepository repository,
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerOptions> options,
    ILogger<AgencyRecommendationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        Guid? afterCompanyId = null;
        string? afterAgencyName = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            IReadOnlyList<AiAgencyRecommendationInput> inputs;
            try
            {
                inputs = await repository.GetPendingAsync(
                    afterCompanyId, afterAgencyName, settings.BatchSize, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to read agency recommendations; retrying after the poll interval.");
                await timer.WaitForNextTickAsync(stoppingToken);
                afterCompanyId = null;
                afterAgencyName = null;
                continue;
            }

            if (inputs.Count == 0)
            {
                afterCompanyId = null;
                afterAgencyName = null;
                await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
                continue;
            }

            foreach (var input in inputs)
            {
                afterCompanyId = input.CompanyId;
                afterAgencyName = input.AgencyName;
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<IAgencyRecommendationService>();
                    var result = await aiService.GenerateRecommendationAsync(input, stoppingToken);
                    var recommendation = new AiAgencyRecommendation(
                        Guid.NewGuid(),
                        input.CompanyId,
                        input.AgencyName,
                        result.RecommendationScore,
                        JsonSerializer.Serialize(new
                        {
                            result.Rationale,
                            result.SupportingEvidence,
                            result.Uncertainties
                        }),
                        input.CompanyProfileGeneratedUtc,
                        input.SourceLastSyncedUtc,
                        input.SourceInputHash,
                        input.PromptVersion,
                        input.ModelVersion);
                    await repository.SaveAsync(recommendation, stoppingToken);
                    logger.LogInformation(
                        "Generated agency recommendation for company {CompanyId} and agency {AgencyName} with score {RecommendationScore}.",
                        input.CompanyId,
                        input.AgencyName,
                        result.RecommendationScore);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (AiUsageUnavailableException exception)
                {
                    logger.LogWarning("Agency recommendation deferred: {Reason}", exception.Message);
                    afterCompanyId = null;
                    afterAgencyName = null;
                    await timer.WaitForNextTickAsync(stoppingToken);
                    break;
                }
                catch (SqlException exception) when (exception.Number is 50036 or 50037)
                {
                    logger.LogInformation(
                        "Discarded stale agency recommendation for company {CompanyId} and agency {AgencyName} because {ChangedData} changed during generation; it will be retried on a later poll.",
                        input.CompanyId,
                        input.AgencyName,
                        exception.Number == 50036 ? "the company profile" : "the agency source data");
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Agency recommendation generation or persistence failed for company {CompanyId} and agency {AgencyName}.",
                        input.CompanyId,
                        input.AgencyName);
                }
            }
        }
    }
}
