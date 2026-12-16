using System.Collections.Concurrent;
using Lockte.Web.Accounts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Lockte.Web.Monitoring;

public sealed record OnlineUser(string UserName, string DisplayName, string? Ip, string Page, DateTimeOffset ConnectedAt, DateTimeOffset LastActivity);

/// <summary>Every open circuit (a browser tab on the app) of the app: who, from where, on which page, active when.</summary>
public sealed class OnlineUsers
{
    private readonly ConcurrentDictionary<string, Entry> circuits = new();

    internal void Add(string id, Entry entry) => circuits[id] = entry;
    internal void Remove(string id) => circuits.TryRemove(id, out _);

    public int Count => circuits.Count;

    public async Task<IReadOnlyList<OnlineUser>> ListAsync()
    {
        var list = new List<OnlineUser>();
        foreach (var entry in circuits.Values)
        {
            var user = (await entry.Auth.GetAuthenticationStateAsync()).User;
            var name = user.Identity?.IsAuthenticated == true ? user.Identity.Name ?? "?" : "(ยังไม่ได้ login)";
            string page;
            try { page = "/" + entry.Navigation.ToBaseRelativePath(entry.Navigation.Uri); }
            catch (InvalidOperationException) { page = "?"; } // not initialized yet
            list.Add(new OnlineUser(name, AccountClaims.DisplayNameOf(user), entry.Ip, page, entry.ConnectedAt, entry.Activity.LastActivity));
        }
        return list.OrderBy(u => u.UserName, StringComparer.OrdinalIgnoreCase).ThenBy(u => u.ConnectedAt).ToList();
    }

    internal sealed record Entry(AuthenticationStateProvider Auth, NavigationManager Navigation, CircuitActivity Activity, string? Ip, DateTimeOffset ConnectedAt);
}

/// <summary>Puts each circuit into <see cref="OnlineUsers"/> while its connection is up.</summary>
internal sealed class OnlineUsersCircuitHandler(
    OnlineUsers online, AuthenticationStateProvider auth, NavigationManager navigation, CircuitActivity activity,
    IHttpContextAccessor http, TimeProvider clock) : CircuitHandler
{
    private string? ip;
    private DateTimeOffset connectedAt;

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        ip = http.HttpContext?.Connection.RemoteIpAddress?.ToString();
        connectedAt = clock.GetUtcNow();
        return Task.CompletedTask;
    }

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        ip ??= http.HttpContext?.Connection.RemoteIpAddress?.ToString();
        online.Add(circuit.Id, new(auth, navigation, activity, ip, connectedAt == default ? clock.GetUtcNow() : connectedAt));
        return Task.CompletedTask;
    }

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        online.Remove(circuit.Id);
        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        online.Remove(circuit.Id);
        return Task.CompletedTask;
    }
}
