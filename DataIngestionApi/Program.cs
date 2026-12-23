var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddHttpClient<DataIngestionApi.Services.SamContractOpportunitiesClient>();
builder.Services.AddHttpClient<DataIngestionApi.Services.SamContractAwardsClient>();
builder.Services.AddHttpClient<DataIngestionApi.Services.UsaSpendingAwardsClient>();
builder.Services.AddHttpClient<DataIngestionApi.Services.GrantsGovOpportunitiesClient>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(5);
});
builder.Services.AddScoped<
    DataIngestionApi.Services.IGrantsGovOpportunityIngestionService,
    DataIngestionApi.Services.GrantsGovOpportunityIngestionService>();
builder.Services.AddSingleton<DataIngestionApi.Services.GovernmentDataSyncControl>();
builder.Services.AddSingleton<DataIngestionApi.Services.GovernmentDataSyncService>();
builder.Services.AddHostedService(services => services.GetRequiredService<DataIngestionApi.Services.GovernmentDataSyncService>());
builder.Services.AddHostedService<DataIngestionApi.Services.CompanyEvidenceRefreshBackgroundService>();
builder.Services.AddScoped<DataIngestionApi.Services.GovernmentDataRepository>(services =>
{
    var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection to enable database persistence.");
    }

    var logger = services.GetRequiredService<ILogger<DataIngestionApi.Services.GovernmentDataRepository>>();
    return new DataIngestionApi.Services.GovernmentDataRepository(connectionString, logger);
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
