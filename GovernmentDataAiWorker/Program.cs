using GovernmentDataAiWorker;
using GovernmentDataAiWorker.Services;
using ContractSummaries;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection through environment variables or another secure configuration provider.");
}

builder.Services.AddSingleton(new OpportunityProfileRepository(connectionString));
builder.Services.AddSingleton(new OpportunityEmbeddingRepository(connectionString));
builder.Services.AddSingleton(new ContractRecompeteRepository(connectionString));
builder.Services.AddSingleton(new ContractSummaryRepository(connectionString));
builder.Services.AddSingleton<AzureOpenAiRateLimitCoordinator>();
builder.Services.AddTransient<AzureOpenAiRateLimitHandler>();
builder.Services.AddHttpClient<UsaSpendingContractVerifier>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient<ContractSummaryAiService>(client => client.Timeout = TimeSpan.FromSeconds(90))
    .AddHttpMessageHandler<AzureOpenAiRateLimitHandler>();
builder.Services.AddSingleton(new CompetitorProfileRepository(connectionString));
builder.Services.AddSingleton(new AgencyRecommendationRepository(connectionString));
builder.Services.AddSingleton(new CompanyProfileRepository(connectionString));
builder.Services.AddSingleton(new OpportunityScoreRepository(connectionString));
builder.Services.AddHttpClient<IOpportunityProfileService, OpportunityProfileAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>();
builder.Services.AddHttpClient<IOpportunityEmbeddingService, OpportunityEmbeddingService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
});
builder.Services.AddHttpClient<IContractRecompeteAiService, ContractRecompeteAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>();
builder.Services.AddHttpClient<IAgencyRecommendationService, AgencyRecommendationService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>();
builder.Services.AddHttpClient<ICompanyProfileAiService, CompanyProfileAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>();
builder.Services.AddHttpClient<IOpportunityScoringService, OpportunityScoringService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>();
builder.Services.AddOptions<WorkerOptions>()
    .Bind(builder.Configuration.GetSection("GovernmentDataAiWorker"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHealthChecks();
builder.Services.AddHostedService<OpportunityProfileWorker>();
builder.Services.AddHostedService<OpportunityEmbeddingWorker>();
builder.Services.AddHostedService<ContractRecompeteWorker>();
builder.Services.AddHostedService<ContractSummaryWorker>();
builder.Services.AddHostedService<CompetitorProfileWorker>();
builder.Services.AddHostedService<AgencyRecommendationWorker>();
builder.Services.AddHostedService<CompanyProfileWorker>();
builder.Services.AddHostedService<OpportunityScoreWorker>();
builder.Services.AddHostedService<CompanyProfileOpportunityScoreWorker>();

var app = builder.Build();
app.MapHealthChecks("/health");
app.Run();
