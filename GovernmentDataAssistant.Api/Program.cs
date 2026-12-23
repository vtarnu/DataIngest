using System.Diagnostics;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ContractSummaries;
using ContractRecompetes;
using AiUsage;
using GovernmentDataAssistant.Api.Middleware;
using Azure.Communication.Email;
using Azure.Identity;
using GovernmentDataAssistant.Api.Assistant;
using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Options;
using GovernmentDataAssistant.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Routing;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AiUsageExceptionHandler>();

var authentication = builder.Configuration.GetSection("Authentication").Get<AuthenticationOptions>() ?? new();
if (!Uri.TryCreate(authentication.Authority, UriKind.Absolute, out var authorityUri)
    || authorityUri.Scheme != Uri.UriSchemeHttps)
{
    throw new InvalidOperationException("Configure Authentication:Authority as the HTTPS authority of your hosted identity provider.");
}

if (string.IsNullOrWhiteSpace(authentication.Audience))
{
    throw new InvalidOperationException("Configure Authentication:Audience with the API application's expected access-token audience.");
}

if (string.IsNullOrWhiteSpace(authentication.RequiredScope)
    || string.IsNullOrWhiteSpace(authentication.AdminRoleClaim)
    || string.IsNullOrWhiteSpace(authentication.AdminRoleName))
{
    throw new InvalidOperationException("Configure Authentication:RequiredScope with the API permission, AdminRoleClaim, and AdminRoleName.");
}

var maxQuestionCharacters = builder.Configuration.GetValue("Assistant:MaxQuestionCharacters", 4000);
if (maxQuestionCharacters is < 1 or > 4000)
{
    throw new InvalidOperationException("Configure Assistant:MaxQuestionCharacters between 1 and 4000.");
}

var maxRowsPerTool = builder.Configuration.GetValue("Assistant:MaxRowsPerTool", 20);
if (maxRowsPerTool is < 1 or > 30)
{
    throw new InvalidOperationException("Configure Assistant:MaxRowsPerTool between 1 and 30.");
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection through a secure configuration provider.");
}

var emailEndpointSetting = builder.Configuration["AzureCommunicationServices:Endpoint"];
var emailSenderAddress = builder.Configuration["EmailDigest:SenderAddress"];
var emailDigestConfigured = !string.IsNullOrWhiteSpace(emailEndpointSetting)
    && !string.IsNullOrWhiteSpace(emailSenderAddress);
if ((!string.IsNullOrWhiteSpace(emailEndpointSetting) || !string.IsNullOrWhiteSpace(emailSenderAddress))
    && !emailDigestConfigured)
{
    throw new InvalidOperationException("Configure both AzureCommunicationServices:Endpoint and EmailDigest:SenderAddress to enable email digests.");
}

if (emailDigestConfigured
    && (!Uri.TryCreate(emailEndpointSetting, UriKind.Absolute, out var emailEndpoint)
        || emailEndpoint.Scheme != Uri.UriSchemeHttps))
{
    throw new InvalidOperationException("Configure AzureCommunicationServices:Endpoint as the HTTPS endpoint of your Azure Communication Services resource.");
}

var dailySendHourUtc = builder.Configuration.GetValue("EmailDigest:DailySendHourUtc", 13);
if (dailySendHourUtc is < 0 or > 23)
{
    throw new InvalidOperationException("Configure EmailDigest:DailySendHourUtc between 0 and 23.");
}

var emailDigestOptions = new EmailDigestOptions(emailDigestConfigured, emailSenderAddress, dailySendHourUtc);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authentication.Authority;
        options.Audience = authentication.Audience;
        options.RequireHttpsMetadata = authentication.RequireHttpsMetadata;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AssistantAccess", policy => policy.RequireAuthenticatedUser().RequireAssertion(context =>
    {
        var scopeClaim = context.User.FindFirst("scp")?.Value ?? context.User.FindFirst("scope")?.Value;
        return scopeClaim?.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Contains(authentication.RequiredScope, StringComparer.Ordinal) == true;
    }));
    options.AddPolicy("AssistantAdmin", policy => policy.RequireAuthenticatedUser().RequireAssertion(context =>
        RoleAuthorization.HasRole(context.User, authentication.AdminRoleClaim, authentication.AdminRoleName)));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("assistant", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var allowedOrigins = builder.Configuration.GetSection("Assistant:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
}

builder.Services.AddSingleton(sp => new AssistantDataRepository(
    connectionString,
    sp.GetRequiredService<IConfiguration>(),
    sp.GetRequiredService<ILogger<AssistantDataRepository>>()));
builder.Services.AddSingleton<IOpportunitySearchService, OpportunitySearchService>();
builder.Services.AddSingleton<ICompanyAnalysisService>(sp => new CompanyAnalysisService(
    connectionString, sp.GetRequiredService<ILogger<CompanyAnalysisService>>()));
builder.Services.AddSingleton(new ContractSummaryRepository(connectionString));
builder.Services.AddSingleton(new ContractRecompeteQueue(connectionString));
builder.Services.AddScoped<IContractRecompeteService, ContractRecompeteService>();
builder.Services.AddSingleton(new AiUsageStore(connectionString));
builder.Services.AddTransient<AiUsageGuard>();
builder.Services.AddHttpClient<UsaSpendingContractVerifier>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<IContractSummaryService, ContractSummaryService>();
builder.Services.AddSingleton(sp => new UserCompanyRepository(
    connectionString,
    sp.GetRequiredService<ILogger<UserCompanyRepository>>()));
builder.Services.AddSingleton(sp => new AdminCompanyRepository(
    connectionString,
    sp.GetRequiredService<ILogger<AdminCompanyRepository>>()));
builder.Services.AddSingleton(sp => new SamEntityRepository(
    connectionString,
    sp.GetRequiredService<ILogger<SamEntityRepository>>()));
builder.Services.AddSingleton(sp => new EmailSubscriptionRepository(
    connectionString,
    sp.GetRequiredService<IConfiguration>(),
    sp.GetRequiredService<ILogger<EmailSubscriptionRepository>>()));
builder.Services.AddSingleton(emailDigestOptions);
builder.Services.AddSingleton<AuthenticatedUserService>();
builder.Services.AddSingleton<SamEntityVerificationService>();
builder.Services.AddHostedService<SamEntityRefreshBackgroundService>();
builder.Services.AddSingleton<IAiDigestEmailSender, UnconfiguredAiDigestEmailSender>();
if (emailDigestConfigured)
{
    builder.Services.AddSingleton(new EmailClient(new Uri(emailEndpointSetting!), new DefaultAzureCredential()));
    builder.Services.AddSingleton<IAiDigestEmailSender, AzureCommunicationEmailSender>();
    builder.Services.AddHostedService<DailyAiDigestBackgroundService>();
}
builder.Services.AddScoped<AssistantAgent>();
builder.Services.AddHttpClient<IAzureOpenAiToolClient, AzureOpenAiToolClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
}).AddHttpMessageHandler<AiUsageGuard>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRouting();
var httpLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("ApiRequest");
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
    Exception? requestException = null;
    try
    {
        await next();
    }
    catch (Exception exception)
    {
        requestException = exception;
        throw;
    }
    finally
    {
        var statusCode = requestException is null
            ? context.Response.StatusCode
            : StatusCodes.Status500InternalServerError;
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            httpLogger.LogError(
                "HTTP {Method} {Route} returned {StatusCode} in {ElapsedMilliseconds} ms (request {RequestId}).",
                context.Request.Method,
                route,
                statusCode,
                stopwatch.ElapsedMilliseconds,
                context.TraceIdentifier);
        }
        else if (statusCode >= StatusCodes.Status400BadRequest)
        {
            httpLogger.LogWarning(
                "HTTP {Method} {Route} returned {StatusCode} in {ElapsedMilliseconds} ms (request {RequestId}).",
                context.Request.Method,
                route,
                statusCode,
                stopwatch.ElapsedMilliseconds,
                context.TraceIdentifier);
        }
        else
        {
            httpLogger.LogInformation(
                "HTTP {Method} {Route} returned {StatusCode} in {ElapsedMilliseconds} ms (request {RequestId}).",
                context.Request.Method,
                route,
                statusCode,
                stopwatch.ElapsedMilliseconds,
                context.TraceIdentifier);
        }
    }
});
if (allowedOrigins.Length > 0)
{
    app.UseCors();
}
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.Run();
