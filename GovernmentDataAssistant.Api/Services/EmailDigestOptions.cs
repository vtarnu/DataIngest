namespace GovernmentDataAssistant.Api.Services;

public sealed record EmailDigestOptions(
    bool IsConfigured,
    string? SenderAddress,
    int DailySendHourUtc);
