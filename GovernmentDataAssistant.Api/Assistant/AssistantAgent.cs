using GovernmentDataAssistant.Api.Data;

namespace GovernmentDataAssistant.Api.Assistant;

public sealed class AssistantAgent(IAzureOpenAiToolClient toolClient, AssistantDataRepository dataRepository)
{
    public Task<string> AnswerAsync(
        string question,
        Guid? companyId,
        Guid? companyProfileId,
        bool hasDeclaredCapabilities,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            throw new ArgumentException("A question is required.", nameof(question));
        }

        return toolClient.CompleteAsync(
            question, companyId, companyProfileId, hasDeclaredCapabilities, isAdmin, dataRepository, cancellationToken);
    }
}
