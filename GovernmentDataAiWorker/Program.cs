using GovernmentDataAiWorker;
using GovernmentDataAiWorker.Services;
using ContractSummaries;
using AiUsage;
using ContractRecompetes;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection through environment variables or another secure configuration provider.");
}

builder.Services.AddSingleton(new OpportunityProfileRepository(connectionString));
builder.Services.AddSingleton(new OpportunityEmbeddingRepository(connectionString));
builder.Services.AddSingleton(new ContractRecompeteQueue(connectionString));
builder.Services.AddSingleton(new ContractSummaryRepository(connectionString));
builder.Services.AddSingleton(new AiUsageStore(connectionString));
builder.Services.AddTransient<AiUsageGuard>();
builder.Services.AddSingleton<AzureOpenAiRateLimitCoordinator>();
builder.Services.AddTransient<AzureOpenAiRateLimitHandler>();
builder.Services.AddHttpClient<UsaSpendingContractVerifier>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient<ContractSummaryAiService>(client => client.Timeout = TimeSpan.FromSeconds(90))
    .AddHttpMessageHandler<AzureOpenAiRateLimitHandler>()
    .AddHttpMessageHandler<AiUsageGuard>();
builder.Services.AddSingleton(new CompetitorProfileRepository(connectionString));
builder.Services.AddSingleton(new AgencyRecommendationRepository(connectionString, builder.Configuration));
builder.Services.AddSingleton(new CompanyProfileRepository(connectionString, builder.Configuration));
builder.Services.AddSingleton(new OpportunityScoreRepository(connectionString));
builder.Services.AddSingleton(new OpportunityShortlistRepository(connectionString));
builder.Services.AddSingleton(new CompanyAnalysisRepository(connectionString, builder.Configuration));
builder.Services.AddHttpClient<IOpportunityProfileService, OpportunityProfileAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>().AddHttpMessageHandler<AiUsageGuard>();
builder.Services.AddHttpClient<IOpportunityEmbeddingService, OpportunityEmbeddingService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AiUsageGuard>();
builder.Services.AddHttpClient<IContractRecompeteAiService, ContractRecompeteAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>().AddHttpMessageHandler<AiUsageGuard>();
builder.Services.AddHttpClient<IAgencyRecommendationService, AgencyRecommendationService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>().AddHttpMessageHandler<AiUsageGuard>();
builder.Services.AddHttpClient<ICompanyProfileAiService, CompanyProfileAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>().AddHttpMessageHandler<AiUsageGuard>();
builder.Services.AddHttpClient<IOpportunityScoringService, OpportunityScoringService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AzureOpenAiRateLimitHandler>().AddHttpMessageHandler<AiUsageGuard>();
builder.Services.AddOptions<WorkerOptions>()
    .Bind(builder.Configuration.GetSection("GovernmentDataAiWorker"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHealthChecks();
builder.Services.AddHostedService<OpportunityShortlistWorker>(services => new OpportunityShortlistWorker(
    services.GetRequiredService<OpportunityShortlistRepository>(),
    services.GetRequiredService<IServiceScopeFactory>(),
    services.GetRequiredService<IConfiguration>(),
    services.GetRequiredService<Microsoft.Extensions.Options.IOptions<WorkerOptions>>(),
    services.GetRequiredService<ILogger<OpportunityShortlistWorker>>(),
    onDemandOnly: true));
builder.Services.AddHostedService<ContractRecompeteWorker>();
builder.Services.AddHostedService<ContractSummaryWorker>();
builder.Services.AddHostedService<CompanyAnalysisCompanyWorker>();
builder.Services.AddHostedService<CompanyAnalysisScoringWorker>();
builder.Services.AddHostedService<CompanyAnalysisCompetitorWorker>();
builder.Services.AddHostedService<CompanyAnalysisAgencyWorker>();

var app = builder.Build();
app.MapHealthChecks("/health");
app.Run();
