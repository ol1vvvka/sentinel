using Sentinel.IntegrationTests.Fixtures;
using System.Net;
using System.Text.RegularExpressions;

namespace Sentinel.IntegrationTests.Dashboard;

public sealed class AccountTests
{
    [Fact]
    public async Task Login_WithOwnerCredentials_OpensCabinet()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();

        using var login = await LoginAsync(browser);

        AssertRedirect("/cabinet", login);
        using var cabinet = await browser.GetAsync("/cabinet");
        Assert.Equal(HttpStatusCode.OK, cabinet.StatusCode);
        Assert.Contains(("/api/services", "Bearer " + app.Owner!.ApiKey), app.Api.Requests);
    }

    [Theory]
    [InlineData(DashboardFactory.Email, "wrong password 123")]
    [InlineData("other@example.com", DashboardFactory.Password)]
    [InlineData("", "")]
    public async Task Login_WithWrongCredentials_IsRejected(string email, string password)
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();

        using var login = await LoginAsync(browser, email, password);

        AssertRedirect("/?invalid=true", login);
        Assert.Null(SessionCookie(login));
        AssertRedirect("/?ReturnUrl=%2Fcabinet", await browser.GetAsync("/cabinet"));
        Assert.Empty(app.Api.Requests);
    }

    [Fact]
    public async Task Login_WithoutOwnerFile_IsRejected()
    {
        await using var app = new DashboardFactory(configured: false);
        using var browser = app.CreateBrowser();

        AssertRedirect("/?invalid=true", await LoginAsync(browser));
        Assert.Contains("--setup-owner", await browser.GetStringAsync("/"));
    }

    [Fact]
    public async Task Login_WithoutAntiforgeryToken_ReturnsBadRequest()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();

        using var login = await browser.PostAsync("/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["email"] = DashboardFactory.Email,
            ["password"] = DashboardFactory.Password
        }));

        Assert.Equal(HttpStatusCode.BadRequest, login.StatusCode);
        Assert.Null(SessionCookie(login));
    }

    [Fact]
    public async Task Login_SessionCookie_IsProtected()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();

        var cookie = SessionCookie(await LoginAsync(browser));

        Assert.NotNull(cookie);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expires", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_AfterEightAttempts_IsLimited()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();
        for (var i = 0; i < 8; i++)
            AssertRedirect("/?invalid=true", await LoginAsync(browser, password: "wrong password 123"));

        using var login = await LoginAsync(browser);

        AssertRedirect("/?limited=true", login);
        Assert.Null(SessionCookie(login));
        Assert.Contains("Слишком много попыток", WebUtility.HtmlDecode(await browser.GetStringAsync("/?limited=true")));
    }

    [Fact]
    public async Task Session_AfterLifetime_Expires()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();
        await LoginAsync(browser);

        app.Time.Advance(TimeSpan.FromHours(7.9));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/cabinet")).StatusCode);

        app.Time.Advance(TimeSpan.FromHours(0.2));
        AssertRedirect("/?ReturnUrl=%2Fcabinet", await browser.GetAsync("/cabinet"));
    }

    [Fact]
    public async Task Logout_RevokesCopiedCookie()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();
        var copied = SessionCookie(await LoginAsync(browser))!.Split(';')[0];

        using var logout = await PostAsync(browser, "/cabinet", "/account/logout", []);

        AssertRedirect("/", logout);
        AssertRedirect("/?ReturnUrl=%2Fcabinet", await browser.GetAsync("/cabinet"));
        using var thief = app.CreateBrowser(handleCookies: false);
        thief.DefaultRequestHeaders.Add("Cookie", copied);
        AssertRedirect("/?ReturnUrl=%2Fcabinet", await thief.GetAsync("/cabinet"));
    }

    [Fact]
    public async Task Logout_WithoutAntiforgeryToken_KeepsSession()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();
        await LoginAsync(browser);

        using var logout = await browser.PostAsync("/account/logout", new FormUrlEncodedContent([]));

        Assert.Equal(HttpStatusCode.BadRequest, logout.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/cabinet")).StatusCode);
    }

    [Fact]
    public async Task Cookie_FromAnotherInstance_IsRejected()
    {
        await using var first = new DashboardFactory();
        await using var second = new DashboardFactory();
        using var browser = first.CreateBrowser();
        var cookie = SessionCookie(await LoginAsync(browser))!.Split(';')[0];

        using var stranger = second.CreateBrowser(handleCookies: false);
        stranger.DefaultRequestHeaders.Add("Cookie", cookie);

        AssertRedirect("/?ReturnUrl=%2Fcabinet", await stranger.GetAsync("/cabinet"));
        Assert.Empty(second.Api.Requests);
    }

    [Fact]
    public async Task UnknownPage_ShowsNotFound()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();

        using var response = await browser.GetAsync("/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Страница не найдена", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Demo_NeverUsesOwnerData(bool signedIn)
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();
        if (signedIn) await LoginAsync(browser);

        var html = await browser.GetStringAsync("/demo");

        Assert.Contains("API Gateway", html);
        Assert.Empty(app.Api.Requests);
        AssertNoSecrets(app, html);
        Assert.DoesNotContain(DashboardFactory.Email, html);
    }

    [Fact]
    public async Task Pages_DoNotExposeKeyOrPasswordHash()
    {
        await using var app = new DashboardFactory();
        using var browser = app.CreateBrowser();
        AssertNoSecrets(app, await browser.GetStringAsync("/"));
        await LoginAsync(browser);

        AssertNoSecrets(app, await browser.GetStringAsync("/"));
        AssertNoSecrets(app, await browser.GetStringAsync("/cabinet"));
    }

    private static void AssertNoSecrets(DashboardFactory app, string html)
    {
        Assert.DoesNotContain(app.Owner!.ApiKey, html);
        Assert.DoesNotContain(app.Owner.ApiKey[..16], html);
        Assert.DoesNotContain(app.Owner.PasswordHash, WebUtility.HtmlDecode(html));
    }

    private static void AssertRedirect(string expected, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        Assert.Equal(expected, location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString);
    }

    private static string? SessionCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.SingleOrDefault(x => x.StartsWith("Sentinel.Session=", StringComparison.Ordinal)) : null;

    private static Task<HttpResponseMessage> LoginAsync(HttpClient browser,
        string email = DashboardFactory.Email, string password = DashboardFactory.Password) =>
        PostAsync(browser, "/", "/account/login", new() { ["email"] = email, ["password"] = password });

    private static async Task<HttpResponseMessage> PostAsync(HttpClient browser, string page, string action,
        Dictionary<string, string> form)
    {
        var html = await browser.GetStringAsync(page);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"");
        Assert.True(token.Success);
        form["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value);
        return await browser.PostAsync(action, new FormUrlEncodedContent(form));
    }
}
