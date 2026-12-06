using GovernmentDataAiWorker.Models.CompanyProfiles;

namespace GovernmentDataAiWorker.Services;

public interface ICompanyProfileAiService
{
    Task<CompanyProfileResult> GenerateProfileAsync(
        CompanyProfileInput input,
        CancellationToken cancellationToken);
}
