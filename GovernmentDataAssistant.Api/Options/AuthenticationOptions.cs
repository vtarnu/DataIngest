namespace GovernmentDataAssistant.Api.Options;

public sealed class AuthenticationOptions
{
    public string Authority { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string RequiredScope { get; set; } = "assistant.access";
    public bool RequireHttpsMetadata { get; set; } = true;
}
