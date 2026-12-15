using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Gamify.Api;
using Gamify.Api.Ai;
using Gamify.Api.Data;
using Gamify.Api.PlayStation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CatalogIndex>();
builder.Services.AddScoped<RequestStatistics>();
builder.Services.AddHostedService<StatisticsCleanup>();
builder.Services.AddMemoryCache();
builder.Services.AddDataProtection();
builder.Services.AddSingleton<RecommendationTickets>();
builder.Services.AddTransient<LiveRecommendations>();
builder.Services.AddHttpClient<LiveStoreClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(6);
    client.MaxResponseContentBufferSize = 4 * 1024 * 1024;
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
        }] = Array.Empty<string>()
    });
});

builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
        .WithMethods("GET", "POST", "PUT", "DELETE")
        .AllowAnyHeader()));

var configuredKey = builder.Configuration["Jwt:SigningKey"];
var keyBytes = string.IsNullOrWhiteSpace(configuredKey)
    ? RandomNumberGenerator.GetBytes(32)
    : Encoding.UTF8.GetBytes(configuredKey);
if (keyBytes.Length < 32)
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes.");

var signingKey = new SymmetricSecurityKey(keyBytes);
builder.Services.AddSingleton(new JwtSessions(signingKey));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = JwtSessions.Issuer,
        ValidAudience = JwtSessions.Audience,
        IssuerSigningKey = signingKey,
        ValidateIssuerSigningKey = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.Zero
    };
    options.Events = new JwtBearerEvents
    {
        OnChallenge = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api/admin/statistics"))
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
            }
            return Task.CompletedTask;
        },
        OnTokenValidated = async context =>
        {
            if (!JwtSessions.TryReadClaims(context.Principal, out var userId, out var sessionId))
            {
                context.Fail("Invalid session claims.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<GamifyDbContext>();
            var role = await (
                from session in db.UserSessions
                join user in db.Users on session.UserId equals user.Id
                where session.Id == sessionId && session.UserId == userId
                select user.Role)
                .SingleOrDefaultAsync(context.HttpContext.RequestAborted);
            if (role is null)
            {
                context.Fail("Session ended.");
                return;
            }

            context.Principal?.AddIdentity(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)]));
        }
    };
});
builder.Services.AddAuthorization(options =>
    options.AddPolicy("Administrator", policy => policy.RequireRole("Administrator")));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("recommendations", context => RateLimitPartition.GetFixedWindowLimiter(
        JwtSessions.TryReadClaims(context.User, out var userId, out _) ? userId.ToString() : "anonymous",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("store-clicks", context => RateLimitPartition.GetFixedWindowLimiter(
        JwtSessions.TryReadClaims(context.User, out var userId, out _) ? userId.ToString() : "anonymous",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("psn", context => RateLimitPartition.GetFixedWindowLimiter(
        JwtSessions.TryReadClaims(context.User, out var userId, out _) ? userId.ToString() : "anonymous",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
});

var connectionString = builder.Configuration.GetConnectionString("Gamify")
    ?? throw new InvalidOperationException("The Gamify SQLite connection string is missing.");
var sqlite = new SqliteConnectionStringBuilder(connectionString) { ForeignKeys = true };
if (sqlite.DataSource != ":memory:")
{
    sqlite.DataSource = Path.GetFullPath(sqlite.DataSource, builder.Environment.ContentRootPath);
}
builder.Services.AddDbContext<GamifyDbContext>(options => options.UseSqlite(sqlite.ToString()));

builder.Services.AddSingleton<IOptions<AiOptions>>(
    Options.Create(AiOptions.Load(builder.Environment.ContentRootPath)));
builder.Services.AddHttpClient<OpenAiResponsesClient>(client =>
{
    client.BaseAddress = new Uri("https://api.openai.com/v1/");
    client.Timeout = Timeout.InfiniteTimeSpan;
}).RedactLoggedHeaders(["Authorization"]);
builder.Services.AddSingleton<PsnHistoryClient>();
builder.Services.AddHttpClient(nameof(PsnHistoryClient), client =>
{
    client.Timeout = TimeSpan.FromSeconds(40);
    client.MaxResponseContentBufferSize = 24 * 1024 * 1024;
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Gamify/1.0");
    client.DefaultRequestHeaders.Accept.ParseAdd("text/html");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false,
    UseCookies = false,
    AutomaticDecompression = System.Net.DecompressionMethods.All
}).RemoveAllLoggers();
builder.Services.AddHttpClient<LocalGameRecommendations>(client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:11434/");
    client.Timeout = TimeSpan.FromSeconds(120);
    client.MaxResponseContentBufferSize = 256 * 1024;
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });

var app = builder.Build();
_ = app.Services.GetRequiredService<CatalogIndex>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseMiddleware<RequestStatisticsMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

app.Run();
