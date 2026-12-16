using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Application.Identity;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Identity;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Identity;

// Yalnızca testte eklenen uçlar: politikaların gerçek token'larla nasıl davrandığını sınar.
[ApiController]
[Route("test-policies")]
public sealed class TestPoliciesController : ControllerBase
{
    [HttpGet("workshop")]
    [Authorize(Policy = "WorkshopOnly")]
    public IActionResult Workshop() => Ok();

    [HttpGet("admin")]
    [Authorize(Policy = "AdminOnly")]
    public IActionResult Admin() => Ok();
}

// Testing ortamı: user-secrets yüklenmez, seed çalışmaz. Migration, roller ve kullanıcılar burada kurulur.
public sealed class AuthorizationFixture : IAsyncLifetime
{
    private const string TestSigningKey = "test-only-signing-key-at-least-32-bytes-long";
    private const string TestPassword = "Guclu.Sifre123";

    private readonly WebApplicationFactory<Program> _factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.DisableCatalogSeed();
            builder.UseSetting("Jwt:Issuer", "EsraAtolye");
            builder.UseSetting("Jwt:Audience", "EsraAtolye.Client");
            builder.UseSetting("Jwt:SigningKey", TestSigningKey);
            builder.ConfigureServices(services =>
                services.AddControllers().AddApplicationPart(typeof(TestPoliciesController).Assembly));
        });

    private readonly Dictionary<string, string> _tokens = [];

    public HttpClient CreateClient() => _factory.CreateClient();

    public string TokenFor(string role) => _tokens[role];

    public async Task InitializeAsync()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            foreach (var role in Roles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new ApplicationRole(role));
                }
            }
        }

        using var client = _factory.CreateClient();

        // Müşteri gerçek kayıt ucuyla açılır; Customer rolünü kayıt akışı verir.
        var customerEmail = $"yetki-musteri-{Guid.NewGuid():N}@example.com";
        using (var register = await client.PostAsJsonAsync("/api/auth/register", new
               {
                   email = customerEmail,
                   password = TestPassword,
                   fullName = "Yetki Müşteri",
                   phone = (string?)null
               }))
        {
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        }

        var workshopEmail = await CreateUserAsync("yetki-esra", "Yetki Esra", Roles.Workshop);
        var adminEmail = await CreateUserAsync("yetki-admin", "Yetki Admin", Roles.Admin);

        _tokens[Roles.Customer] = await LoginAsync(client, customerEmail);
        _tokens[Roles.Workshop] = await LoginAsync(client, workshopEmail);
        _tokens[Roles.Admin] = await LoginAsync(client, adminEmail);
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<string> CreateUserAsync(string prefix, string fullName, string role)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = $"{prefix}-{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName,
            IsFrozen = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var created = await userManager.CreateAsync(user, TestPassword);
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(e => e.Description)));
        var addedToRole = await userManager.AddToRoleAsync(user, role);
        Assert.True(addedToRole.Succeeded, string.Join(", ", addedToRole.Errors.Select(e => e.Description)));
        return email;
    }

    private static async Task<string> LoginAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = TestPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }
}

public sealed class AuthorizationPolicyTests(AuthorizationFixture fixture) : IClassFixture<AuthorizationFixture>
{
    public static TheoryData<string, string, HttpStatusCode> Matrix => new()
    {
        { Roles.Customer, "/test-policies/workshop", HttpStatusCode.Forbidden },
        { Roles.Customer, "/test-policies/admin", HttpStatusCode.Forbidden },
        { Roles.Workshop, "/test-policies/workshop", HttpStatusCode.OK },
        { Roles.Workshop, "/test-policies/admin", HttpStatusCode.Forbidden },
        { Roles.Admin, "/test-policies/workshop", HttpStatusCode.OK },
        { Roles.Admin, "/test-policies/admin", HttpStatusCode.OK }
    };

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task Policy_endpoint_returns_expected_status_for_role(string role, string path, HttpStatusCode expected)
    {
        using var client = fixture.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.TokenFor(role));

        using var response = await client.SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("/test-policies/workshop")]
    [InlineData("/test-policies/admin")]
    public async Task Policy_endpoint_returns_401_without_token(string path)
    {
        using var client = fixture.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
