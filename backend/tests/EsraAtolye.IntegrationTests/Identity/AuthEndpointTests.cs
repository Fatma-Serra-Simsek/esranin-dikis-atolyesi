using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EsraAtolye.Application.Identity;
using EsraAtolye.Infrastructure.Common.Persistence;
using EsraAtolye.Infrastructure.Identity;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Identity;

public sealed class AuthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestSigningKey = "test-only-signing-key-at-least-32-bytes-long";

    private WebApplicationFactory<Program> CreateFactory(Dictionary<string, string?>? extraSettings = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "EsraAtolye",
            ["Jwt:Audience"] = "EsraAtolye.Client",
            ["Jwt:SigningKey"] = TestSigningKey,
            [TestSettings.CatalogSeedKey] = "false"
        };

        if (extraSettings is not null)
        {
            foreach (var kv in extraSettings)
            {
                settings[kv.Key] = kv.Value;
            }
        }

        return factory.WithWebHostBuilder(builder =>
        {
            foreach (var kv in settings)
            {
                builder.UseSetting(kv.Key, kv.Value);
            }
        });
    }

    [Fact]
    public async Task Register_returns_201_with_token_and_Customer_role()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var email = $"musteri-{Guid.NewGuid():N}@example.com";

        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Ayşe Yılmaz",
            phone = "+90 555 111 22 33"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("accessToken").GetString()));
        Assert.True(root.TryGetProperty("expiresAt", out _));

        var user = root.GetProperty("user");
        Assert.Equal(email, user.GetProperty("email").GetString());
        Assert.Equal("Ayşe Yılmaz", user.GetProperty("fullName").GetString());
        Assert.Equal("+90 555 111 22 33", user.GetProperty("phone").GetString());
        Assert.Equal(["Customer"], user.GetProperty("roles").EnumerateArray().Select(r => r.GetString()!).ToArray());
    }

    [Fact]
    public async Task Register_returns_409_with_turkish_problem_details_when_email_exists()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var email = $"ayni-{Guid.NewGuid():N}@example.com";
        var payload = new { email, password = "Guclu.Sifre123", fullName = "Ayşe Yılmaz", phone = (string?)null };

        using var first = await client.PostAsJsonAsync("/api/auth/register", payload);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var second = await client.PostAsJsonAsync("/api/auth/register", payload);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("application/problem+json", second.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.Equal(409, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Identity.EmailAlreadyExists", json.RootElement.GetProperty("code").GetString());
        Assert.Contains("zaten kayıtlı", json.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Register_returns_400_with_turkish_errors_when_password_is_invalid()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = $"zayif-{Guid.NewGuid():N}@example.com",
            password = "zayif",
            fullName = "Ayşe Yılmaz",
            phone = (string?)null
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Equal("Common.Validation", root.GetProperty("code").GetString());

        var passwordErrors = root.GetProperty("errors").GetProperty("password")
            .EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains("Şifre en az 8 karakter olmalı.", passwordErrors);
        Assert.Contains("Şifre en az bir büyük harf içermelidir.", passwordErrors);
        Assert.Contains("Şifre en az bir rakam içermelidir.", passwordErrors);
    }

    [Fact]
    public async Task Login_returns_200_and_me_requires_token()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var email = $"giris-{Guid.NewGuid():N}@example.com";

        using var registerRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Zeynep Kaya",
            phone = (string?)null
        });
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        using var unauthMe = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthMe.StatusCode);

        using var loginRes = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "Guclu.Sifre123"
        });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        using var loginJson = JsonDocument.Parse(await loginRes.Content.ReadAsStringAsync());
        var token = loginJson.RootElement.GetProperty("accessToken").GetString()!;

        using var meReq = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var meRes = await client.SendAsync(meReq);

        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        using var meJson = JsonDocument.Parse(await meRes.Content.ReadAsStringAsync());
        Assert.Equal(email, meJson.RootElement.GetProperty("email").GetString());
        Assert.Equal("Zeynep Kaya", meJson.RootElement.GetProperty("fullName").GetString());
        Assert.Equal(["Customer"], meJson.RootElement.GetProperty("roles").EnumerateArray().Select(r => r.GetString()!).ToArray());
    }

    [Fact]
    public async Task Login_returns_401_for_invalid_credentials_and_locks_after_5_attempts()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var email = $"kilit-{Guid.NewGuid():N}@example.com";

        await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Deneme Kullanıcı"
        });

        for (var i = 0; i < 4; i++)
        {
            using var attempt = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Yanlis.Sifre1" });
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
            using var j = JsonDocument.Parse(await attempt.Content.ReadAsStringAsync());
            Assert.Equal("Identity.InvalidCredentials", j.RootElement.GetProperty("code").GetString());
        }

        using var fifth = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Yanlis.Sifre1" });
        Assert.Equal(HttpStatusCode.Unauthorized, fifth.StatusCode);
        using var fifthJson = JsonDocument.Parse(await fifth.Content.ReadAsStringAsync());
        Assert.Equal("Identity.AccountLocked", fifthJson.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Login_returns_401_account_frozen_only_when_password_is_correct()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();
        var email = $"donuk-{Guid.NewGuid():N}@example.com";

        await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Guclu.Sifre123",
            fullName = "Donuk Kullanıcı"
        });

        await using (var scope = appFactory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(email);
            user!.IsFrozen = true;
            await userManager.UpdateAsync(user);
        }

        using var wrongPw = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Yanlis.Sifre1" });
        using var wrongJson = JsonDocument.Parse(await wrongPw.Content.ReadAsStringAsync());
        Assert.Equal("Identity.InvalidCredentials", wrongJson.RootElement.GetProperty("code").GetString());

        using var rightPw = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Guclu.Sifre123" });
        Assert.Equal(HttpStatusCode.Unauthorized, rightPw.StatusCode);
        using var rightJson = JsonDocument.Parse(await rightPw.Content.ReadAsStringAsync());
        Assert.Equal("Identity.AccountFrozen", rightJson.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Me_returns_401_problem_when_user_in_token_does_not_exist()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();

        // Geçerli imzalı ama veritabanında olmayan bir kullanıcıya ait token (ör. silinmiş hesap).
        var tokenService = appFactory.Services.GetRequiredService<IJwtTokenService>();
        var (token, _) = tokenService.CreateToken(
            new CurrentUserDto(Guid.NewGuid(), "yok@example.com", "Olmayan Kullanıcı", null, ["Customer"]));

        using var meReq = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var meRes = await client.SendAsync(meReq);

        Assert.Equal(HttpStatusCode.Unauthorized, meRes.StatusCode);
        Assert.Equal("application/problem+json", meRes.Content.Headers.ContentType?.MediaType);
        using var meJson = JsonDocument.Parse(await meRes.Content.ReadAsStringAsync());
        Assert.Equal("Identity.InvalidSession", meJson.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Seed_creates_workshop_and_admin_accounts_idempotently()
    {
        var workshopEmail = $"esra-{Guid.NewGuid():N}@example.com";
        var adminEmail = $"admin-{Guid.NewGuid():N}@example.com";

        using var appFactory = CreateFactory(new Dictionary<string, string?>
        {
            ["Seed:WorkshopEmail"] = workshopEmail,
            ["Seed:WorkshopPassword"] = "Esra.Sifre123",
            ["Seed:AdminEmail"] = adminEmail,
            ["Seed:AdminPassword"] = "Admin.Sifre123"
        });
        using var client = appFactory.CreateClient();

        // İkinci kez seed çağrıldığında kopya veya hata olmamalı.
        await IdentitySeeder.SeedAsync(appFactory.Services);

        using var workshopLogin = await client.PostAsJsonAsync("/api/auth/login", new { email = workshopEmail, password = "Esra.Sifre123" });
        Assert.Equal(HttpStatusCode.OK, workshopLogin.StatusCode);
        using var wJson = JsonDocument.Parse(await workshopLogin.Content.ReadAsStringAsync());
        Assert.Equal(["Workshop"], wJson.RootElement.GetProperty("user").GetProperty("roles").EnumerateArray().Select(r => r.GetString()!).ToArray());

        using var adminLogin = await client.PostAsJsonAsync("/api/auth/login", new { email = adminEmail, password = "Admin.Sifre123" });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        using var aJson = JsonDocument.Parse(await adminLogin.Content.ReadAsStringAsync());
        Assert.Equal(["Admin"], aJson.RootElement.GetProperty("user").GetProperty("roles").EnumerateArray().Select(r => r.GetString()!).ToArray());
    }

    [Fact]
    public async Task OpenApi_document_exposes_auth_endpoints_with_Identity_tag()
    {
        using var appFactory = CreateFactory();
        using var client = appFactory.CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var paths = doc.RootElement.GetProperty("paths");

        Assert.True(paths.TryGetProperty("/api/auth/register", out var registerPath));
        Assert.True(paths.TryGetProperty("/api/auth/login", out _));
        Assert.True(paths.TryGetProperty("/api/auth/me", out _));
        Assert.Contains("Identity", registerPath.GetProperty("post").GetProperty("tags").EnumerateArray().Select(t => t.GetString()));
    }
}
