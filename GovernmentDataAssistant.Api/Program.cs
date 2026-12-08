using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using GovernmentDataAssistant.Api.Assistant;
using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Options;
using GovernmentDataAssistant.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var authentication = builder.Configuration.GetSection("Authentication").Get<AuthenticationOptions>() ?? new();
if (!Uri.TryCreate(authentication.Authority, UriKind.Absolute, out var authorityUri)
    || authorityUri.Scheme != Uri.UriSchemeHttps)
{
    throw new InvalidOperationException("Configure Authentication:Authority as the HTTPS OpenID Connect authority for your Entra External ID tenant.");
}

if (string.IsNullOrWhiteSpace(authentication.Audience))
{
    throw new InvalidOperationException("Configure Authentication:Audience with the registered API application/client ID.");
}

if (string.IsNullOrWhiteSpace(authentication.RequiredScope))
{
    throw new InvalidOperationException("Configure Authentication:RequiredScope with the delegated API scope required for assistant access.");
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
builder.Services.AddAuthorization(options => options.AddPolicy("AssistantAccess", policy =>
    policy.RequireAuthenticatedUser().RequireAssertion(context =>
        context.User.FindFirst("scp")?.Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Contains(authentication.RequiredScope, StringComparer.Ordinal) == true)));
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

builder.Services.AddSingleton(new AssistantDataRepository(connectionString));
builder.Services.AddSingleton(new UserCompanyRepository(connectionString));
builder.Services.AddSingleton(new SamEntityRepository(connectionString));
builder.Services.AddSingleton<AuthenticatedUserService>();
builder.Services.AddSingleton<SamEntityVerificationService>();
builder.Services.AddScoped<AssistantAgent>();
builder.Services.AddHttpClient<IAzureOpenAiToolClient, AzureOpenAiToolClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
});

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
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
