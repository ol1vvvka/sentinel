using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sentinel.Dashboard;
using Sentinel.Dashboard.Components;
using System.Security.Claims;
using System.Threading.RateLimiting;

if (args is ["--setup-owner"])
{
    Environment.ExitCode = OwnerAccount.Setup();
    return;
}

var builder = WebApplication.CreateBuilder(args);
var owner = OwnerAccount.Load(builder.Configuration[OwnerAccount.FileSetting]);
var api = new Uri(builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7201/");
if (owner is not null && !api.IsLoopback && api.Scheme != Uri.UriSchemeHttps)
    throw new InvalidOperationException("Для удалённого API требуется HTTPS.");

builder.Services.AddHttpClient("Sentinel", client =>
{
    client.BaseAddress = api;
    if (owner is not null) client.DefaultRequestHeaders.Authorization = new("Bearer", owner.ApiKey);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });

builder.Services.AddSingleton(new WorkspaceInfo(owner is not null));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<OwnerSessions>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/";
    options.Cookie.Name = "Sentinel.Session";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = OwnerSessions.Lifetime;
    options.SlidingExpiration = false;
    options.Events.OnValidatePrincipal = context =>
    {
        if (!context.HttpContext.RequestServices.GetRequiredService<OwnerSessions>().IsActive(context.Principal))
            context.RejectPrincipal();
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRateLimiter(options =>
{
    options.OnRejected = (context, _) =>
    {
        context.HttpContext.Response.Redirect("/?limited=true");
        return ValueTask.CompletedTask;
    };
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 8, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddScoped<AuthenticationStateProvider, OwnerAuthenticationState>();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
// повторный проход отклонённой формы снова упирается в проверку CSRF и заканчивается исключением
app.UseWhen(http => HttpMethods.IsGet(http.Request.Method), pages =>
    pages.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/account/login", async (HttpContext http, OwnerSessions sessions,
    [FromForm] string email, [FromForm] string password) =>
{
    if (owner is null || !owner.Matches(email, password))
        return Results.LocalRedirect("/?invalid=true");

    var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
    var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, owner.Email),
        new Claim(OwnerSessions.ClaimType, sessions.Start())], scheme);
    await http.SignInAsync(scheme, new ClaimsPrincipal(identity));
    return Results.LocalRedirect("/cabinet");
}).RequireRateLimiting("login");

app.MapPost("/account/logout", async (HttpContext http, OwnerSessions sessions, IAntiforgery antiforgery) =>
{
    if (!await antiforgery.IsRequestValidAsync(http)) return Results.BadRequest();
    sessions.End(http.User);
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.LocalRedirect("/");
}).RequireAuthorization();

app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

public sealed record WorkspaceInfo(bool IsConfigured);
