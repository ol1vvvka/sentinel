using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;

namespace Sentinel.Dashboard;

// cookie сама по себе не отзывается: выход и срок действия проверяются по этому списку
public sealed class OwnerSessions(TimeProvider time)
{
    public const string ClaimType = "session";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);
    private readonly ConcurrentDictionary<string, DateTimeOffset> active = new();

    public string Start()
    {
        var now = time.GetUtcNow();
        foreach (var (key, expires) in active)
            if (expires <= now) active.TryRemove(key, out _);
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        active[id] = now + Lifetime;
        return id;
    }

    public bool IsActive(ClaimsPrincipal? user) => user?.FindFirstValue(ClaimType) is { } id &&
        active.TryGetValue(id, out var expires) && expires > time.GetUtcNow();

    public void End(ClaimsPrincipal user)
    {
        if (user.FindFirstValue(ClaimType) is { } id) active.TryRemove(id, out _);
    }
}

// соединение Blazor живёт дольше HTTP-запроса и само не замечает выход в другой вкладке
public sealed class OwnerAuthenticationState(ILoggerFactory loggers, OwnerSessions sessions)
    : RevalidatingServerAuthenticationStateProvider(loggers)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromSeconds(10);

    protected override Task<bool> ValidateAuthenticationStateAsync(AuthenticationState state, CancellationToken cancellationToken) =>
        Task.FromResult(sessions.IsActive(state.User));
}
