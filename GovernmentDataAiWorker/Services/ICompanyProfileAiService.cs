using GovernmentDataAiWorker.Models.CompanyProfiles;

namespace GovernmentDataAiWorker.Services;

public interface ICompanyProfileAiService
{
    Task<AiCompanyProfileResult> GenerateProfileAsync(
        AiCompanyProfileInput input,
        CancellationToken cancellationToken);
}
