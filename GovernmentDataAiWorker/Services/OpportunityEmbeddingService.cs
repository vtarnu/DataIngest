using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GovernmentDataAiWorker.Models.OpportunityEmbeddings;
using GovernmentDataAiWorker.Models.Shared;

namespace GovernmentDataAiWorker.Services;

public sealed class OpportunityEmbeddingService : IOpportunityEmbeddingService
{
    private const int MaximumInputCharacters = 6000;
    private readonly HttpClient httpClient;
    private readonly Uri embeddingEndpoint;
    private readonly string apiKey;
    private readonly string deploymentName;

    public OpportunityEmbeddingService(HttpClient httpClient, IConfiguration configuration)
    {
        this.httpClient = httpClient;
        var endpoint = configuration["AzureOpenAI:Endpoint"];
        apiKey = configuration["AzureOpenAI:ApiKey"] ?? string.Empty;
        deploymentName = configuration["AzureOpenAI:EmbeddingDeploymentName"] ?? string.Empty;
        EmbeddingVersion = configuration["AzureOpenAI:EmbeddingVersion"] ?? string.Empty;

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var resourceUri) || resourceUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Configure AzureOpenAI:Endpoint as an HTTPS Azure OpenAI resource endpoint.");
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Configure AzureOpenAI:ApiKey through a secure configuration provider.");
        }

        if (string.IsNullOrWhiteSpace(deploymentName))
        {
            throw new InvalidOperationException("Configure AzureOpenAI:EmbeddingDeploymentName with the deployed embedding model name.");
        }

        if (string.IsNullOrWhiteSpace(EmbeddingVersion) || EmbeddingVersion.Length > 50)
        {
            throw new InvalidOperationException("Configure AzureOpenAI:EmbeddingVersion with the embedding model/version (1-50 characters).");
        }

        embeddingEndpoint = new Uri($"{resourceUri.GetLeftPart(UriPartial.Authority)}/openai/v1/embeddings");
    }

    public string EmbeddingVersion { get; }

    public async Task<AiOpportunityEmbeddingResult> GenerateEmbeddingAsync(
        AiOpportunityRecord opportunity,
        CancellationToken cancellationToken)
    {
        var input = BuildEmbeddingInput(opportunity);
        using var request = new HttpRequestMessage(HttpMethod.Post, embeddingEndpoint)
        {
            Content = JsonContent.Create(new { model = deploymentName, input })
        };
        request.Headers.Add("api-key", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Azure OpenAI embeddings returned HTTP {(int)response.StatusCode} ({response.StatusCode}).",
                null,
                response.StatusCode);
        }

        using var responseJson = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var root = responseJson.RootElement;
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array || data.GetArrayLength() != 1)
        {
            throw new InvalidOperationException("Azure OpenAI returned an invalid embedding response.");
        }

        var embedding = data[0].GetProperty("embedding");
        if (embedding.ValueKind != JsonValueKind.Array || embedding.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Azure OpenAI returned an empty embedding vector.");
        }

        var vector = new float[embedding.GetArrayLength()];
        for (var index = 0; index < vector.Length; index++)
        {
            vector[index] = embedding[index].GetSingle();
            if (!float.IsFinite(vector[index]))
            {
                throw new InvalidOperationException("Azure OpenAI returned a non-finite embedding value.");
            }
        }

        return new AiOpportunityEmbeddingResult(EmbeddingVersion, vector);
    }

    private static string BuildEmbeddingInput(AiOpportunityRecord opportunity)
    {
        var input = $"Title: {opportunity.Title ?? string.Empty}\n" +
                    $"Agency: {opportunity.Agency ?? string.Empty}\n" +
                    $"NAICS code: {opportunity.NaicsCode ?? string.Empty}\n" +
                    $"Set-aside: {opportunity.SetAsideCode ?? string.Empty}\n" +
                    $"Description: {opportunity.Description ?? string.Empty}";

        if (input.Length > MaximumInputCharacters)
        {
            input = input[..MaximumInputCharacters];
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            throw new InvalidOperationException($"Opportunity {opportunity.Id} has no text to embed.");
        }

        return input;
    }
}
