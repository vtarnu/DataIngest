using System.Net;
using System.Text.Json;
using AiUsage;
using GovernmentDataAiWorker.Models.CompanyProfiles;
using GovernmentDataAiWorker.Services;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace GovernmentDataAiWorker;

public sealed class CompanyAnalysisCompanyWorker(
    CompanyAnalysisRepository jobs,
    CompanyProfileRepository profiles,
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerOptions> options,
    ILogger<CompanyAnalysisCompanyWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            CompanyAnalysisClaim? claim = null;
            try
            {
                claim = await jobs.ClaimCompanyAsync(stoppingToken);
                if (claim is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds), stoppingToken);
                    continue;
                }

                await ProcessAsync(claim, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (SqlException exception) when (exception.Number == 50222)
            {
                logger.LogInformation("Discarded obsolete company analysis lease for {CompanyProfileId}.", claim?.CompanyProfileId);
            }
            catch (SqlException exception) when (exception.Number == 50223 && claim is not null)
            {
                logger.LogInformation("Company evidence changed during analysis for {CompanyProfileId}; retrying.", claim.CompanyProfileId);
                await ReleaseAsync(claim, false, false, 5, stoppingToken);
            }
            catch (AiUsageUnavailableException exception) when (claim is not null)
            {
                logger.LogWarning("Company analysis deferred: {Reason}", exception.Message);
                await ReleaseAsync(claim, false, false, options.Value.PollIntervalSeconds, stoppingToken);
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests && claim is not null)
            {
                logger.LogWarning("Company analysis deferred because Azure OpenAI is rate limited.");
                await ReleaseAsync(claim, false, false, options.Value.PollIntervalSeconds, stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Company analysis failed for {CompanyProfileId}.", claim?.CompanyProfileId);
                if (claim is null)
                    await Task.Delay(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds), stoppingToken);
                else
                    await ReleaseAsync(claim, claim.Failures >= 2, true, options.Value.PollIntervalSeconds, stoppingToken);
            }
        }
    }

    private async Task ProcessAsync(CompanyAnalysisClaim claim, CancellationToken ct)
    {
        if (await jobs.AdvanceCompanyAsync(claim, ct) != "pending")
            return;

        var pending = await profiles.GetPendingAsync(null, 2, ct, claim.CompanyProfileId);
        if (pending.Count != 1)
        {
            if (await jobs.AdvanceCompanyAsync(claim, ct) == "pending")
                throw new InvalidOperationException("The requested company profile could not be resolved.");
            return;
        }

        if (!await jobs.RenewAsync(claim, ct))
            return;

        var input = pending[0];
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICompanyProfileAiService>()
            .GenerateProfileAsync(input, ct);
        if (!await jobs.RenewAsync(claim, ct))
            return;

        var profile = new AiCompanyProfile(
            input.CompanyUei, input.CompanyName, result.ExecutiveSummary,
            JsonSerializer.Serialize(result.CoreCapabilities), JsonSerializer.Serialize(result.IndustryKeywords),
            JsonSerializer.Serialize(result.PreferredAgencies), JsonSerializer.Serialize(result.PreferredNaics),
            input.SourceAwardCount, input.SourceLastSyncedUtc, input.SourceEvidenceHash,
            input.PromptVersion, input.ModelVersion);
        await profiles.SaveAsync(profile, ct, claim);
        var state = await jobs.AdvanceCompanyAsync(claim, ct);
        if (state == "pending")
            await ReleaseAsync(claim, false, false, 5, ct);
    }

    private async Task ReleaseAsync(
        CompanyAnalysisClaim claim, bool failed, bool incrementFailures, int delaySeconds, CancellationToken ct)
    {
        try
        {
            if (!await jobs.ReleaseCompanyAsync(claim, failed, incrementFailures, delaySeconds, ct))
                logger.LogInformation("Company analysis lease was no longer current for {CompanyProfileId}.", claim.CompanyProfileId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not release company analysis lease for {CompanyProfileId}.", claim.CompanyProfileId);
        }
    }
}
