using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Sentinel.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Sentinel.IntegrationTests.Api;

// доступ к API проверяется в Production: отдельного обхода для тестов нет
public sealed class OwnerKeyTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    public static TheoryData<string, string> Endpoints => new()
    {
        { "GET", "/api/services" },
        { "GET", "/API/services" },
        { "GET", "/api/services/{id}" },
        { "GET", "/api/services/{id}/monitoring" },
        { "POST", "/api/services" },
        { "PUT", "/api/services/{id}" },
        { "DELETE", "/api/services/{id}" },
        { "PATCH", "/api/services/{id}/enable" },
        { "PATCH", "/api/services/{id}/disable" }
    };

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Request_WithoutKey_ReturnsUnauthorized(string method, string path)
    {
        await fixture.ResetDatabaseAsync();
        using var owner = OwnerFile.WithKey();
        await using var host = CreateHost(owner);
        using var client = CreateClient(host);
        using var request = new HttpRequestMessage(new HttpMethod(method), path.Replace("{id}", Guid.NewGuid().ToString()));
        if (method is "POST" or "PUT") request.Content = JsonContent.Create(new { name = "Чужой", url = "https://example.org" });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.ToString());
        await using var db = fixture.CreateDbContext();
        Assert.False(await db.MonitoredServices.AnyAsync());
    }

    [Theory]
    [InlineData("Bearer")]
    [InlineData("Bearer {other}")]
    [InlineData("Bearer {key}0")]
    [InlineData("Bearer {lower}")]
    [InlineData("Basic {key}")]
    [InlineData("{key}")]
    public async Task Request_WithWrongKey_ReturnsUnauthorized(string header)
    {
        using var owner = OwnerFile.WithKey();
        await using var host = CreateHost(owner);
        using var client = CreateClient(host);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", header
            .Replace("{other}", new string('A', 64))
            .Replace("{key}", owner.Key)
            .Replace("{lower}", owner.Key.ToLowerInvariant()));

        using var response = await client.GetAsync("/api/services");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain(owner.Key, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Request_WithKey_ReturnsServices()
    {
        using var owner = OwnerFile.WithKey();
        await using var host = CreateHost(owner);
        using var client = CreateClient(host);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.Key);

        using var response = await client.GetAsync("/api/services");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Request_WithoutOwnerFile_ReturnsServiceUnavailable()
    {
        using var owner = OwnerFile.Missing();
        await using var host = CreateHost(owner);
        using var client = CreateClient(host);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new string('A', 64));

        using var response = await client.GetAsync("/api/services");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"ApiKey":null}""")]
    [InlineData("""{"ApiKey":"short"}""")]
    [InlineData("""{"ApiKey":42}""")]
    public async Task Startup_WithDamagedOwnerFile_Fails(string content)
    {
        using var owner = OwnerFile.WithContent(content);
        await using var host = CreateHost(owner);

        Assert.Throws<InvalidDataException>(() => host.CreateClient());
    }

    private WebApplicationFactory<Program> CreateHost(OwnerFile owner) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("SENTINEL_OWNER_FILE", owner.Path);
            builder.UseSetting("ConnectionStrings:SentinelDb", fixture.ConnectionString);
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
}
