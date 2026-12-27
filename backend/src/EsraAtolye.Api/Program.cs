using EsraAtolye.Infrastructure.Ordering;
using System.Text;
using EsraAtolye.Api.Assistant;
using EsraAtolye.Api.Common;
using EsraAtolye.Api.Identity;
using EsraAtolye.Application;
using EsraAtolye.Application.Identity;
using EsraAtolye.Infrastructure;
using EsraAtolye.Infrastructure.Assistant.Seed;
using EsraAtolye.Infrastructure.Catalog.Seed;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Identity;
using EsraAtolye.Infrastructure.Tailoring.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;

const string FrontendCorsPolicy = "Frontend";

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services
    .AddControllers(options => options.ConfigureTurkishModelBinding())
    .ConfigureApiBehaviorOptions(options => options.ConfigureTurkishValidationProblemDetails());
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("X-Guest-Token", "Retry-After")));

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, configuration) =>
    {
        options.MapInboundClaims = false;

        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        var signingKey = jwtSection["SigningKey"] ?? string.Empty;
        var keyBytes = Encoding.UTF8.GetBytes(signingKey);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSection["Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = keyBytes.Length >= 32,
            IssuerSigningKey = keyBytes.Length >= 32 ? new SymmetricSecurityKey(keyBytes) : null,
            NameClaimType = "sub",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("WorkshopOnly", policy => policy.RequireRole(Roles.Workshop, Roles.Admin))
    .AddPolicy("AdminOnly", policy => policy.RequireRole(Roles.Admin));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration,
    builder.Environment.ContentRootPath,
    allowFakePayments: builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"),
    isTesting: builder.Environment.IsEnvironment("Testing"));
builder.Services.AddAssistantApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Yalnızca Development'ta migration'lar ve seed açılışta uygulanır.
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await IdentitySeeder.SeedAsync(app.Services);
    await CatalogSeeder.SeedAsync(app.Services, app.Environment.ContentRootPath);
    await TailoringSeeder.SeedAsync(app.Services);
    await ShippingSettingsSeeder.SeedAsync(app.Services);
    await AssistantSeeder.SeedAsync(app.Services);
}

var storageRoot = CatalogSeeder.ResolveStorageRoot(app.Configuration, app.Environment.ContentRootPath);
Directory.CreateDirectory(storageRoot);

app.UseExceptionHandler();
app.UseSerilogRequestLogging();
app.UseCors(FrontendCorsPolicy);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storageRoot),
    RequestPath = "/uploads"
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthChecks("/health");
app.MapControllers();

await app.RunAsync();

public partial class Program { }
