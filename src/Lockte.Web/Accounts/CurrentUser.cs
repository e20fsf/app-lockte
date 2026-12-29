using System.Security.Claims;
using Lockte.Calib.Data;
using Lockte.Cash.Data;
using Lockte.Hr.Data;
using Lockte.Org.Data;
using Lockte.Prod.Data;
using Lockte.Purch.Data;
using Lockte.Sales.Data;
using Lockte.SharedKernel.Persistence;
using Lockte.Web.Menus;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Lockte.Web.Accounts;

/// <summary>
/// The signed-in user for CreatedBy/UpdatedBy. Inside a Blazor circuit there is no HttpContext, so
/// <see cref="CurrentUserCircuitHandler"/> hands over the circuit's user.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public const string Anonymous = "anonymous";

    internal ClaimsPrincipal? CircuitUser { get; set; }

    internal ClaimsPrincipal? Principal => CircuitUser ?? http.HttpContext?.User;

    /// <summary>Set by work that runs outside any user, e.g. the reset-admin command.</summary>
    internal string? OverrideUserName { get; set; }

    public string UserName
        => OverrideUserName ?? ((CircuitUser ?? http.HttpContext?.User)?.Identity?.Name is { Length: > 0 } name ? name : Anonymous);
}

/// <summary>#277: reads the flag from the same user <see cref="CurrentUser"/> names. No signed-in user → no access.</summary>
public sealed class UserPayAccess(CurrentUser current) : IPayAccess
{
    public bool CanViewPay => current.OverrideUserName is not null || (current.Principal is { } user && AccountClaims.CanViewPay(user));
}

/// <summary>
/// ดูอย่างเดียว per data: each module's DbContext belongs to a program. A context of a program the user may edit is writable;
/// data of no program (เลขเอกสาร), or of programs the user does not have, is read-only only for a user who edits nothing.
/// Work outside a signed-in user (reset-admin) writes as before.
/// </summary>
public sealed class UserWriteAccess(CurrentUser current) : IWriteAccess
{
    private static readonly Dictionary<Type, string> Owners = new()
    {
        [typeof(OrgDbContext)] = EmployeeMenu.Menu.Key,
        [typeof(HrDbContext)] = EmployeeMenu.Menu.Key,
        [typeof(SalesDbContext)] = OrderMenu.Menu.Key,
        [typeof(ProdDbContext)] = OrderMenu.Menu.Key,
        [typeof(PurchDbContext)] = PurchMenu.Menu.Key,
        [typeof(CalibDbContext)] = CalibMenu.Menu.Key,
        [typeof(CashDbContext)] = CashMenu.Menu.Key,
    };

    public bool IsReadOnly(Type context)
    {
        if (current.OverrideUserName is not null || current.Principal is not { } user) return false;
        return Owners.TryGetValue(context, out var program) && AccountClaims.CanUseProgram(user, program)
            ? AccountClaims.IsReadOnly(user, program)
            : AccountClaims.IsReadOnlyEverywhere(user);
    }
}

internal sealed class CurrentUserCircuitHandler(AuthenticationStateProvider authState, CurrentUser currentUser)
    : CircuitHandler, IDisposable
{
    public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        authState.AuthenticationStateChanged += OnChanged;
        currentUser.CircuitUser = (await authState.GetAuthenticationStateAsync()).User;
    }

    private async void OnChanged(Task<AuthenticationState> state)
    {
        try { currentUser.CircuitUser = (await state).User; }
        catch { currentUser.CircuitUser = null; }
    }

    public void Dispose() => authState.AuthenticationStateChanged -= OnChanged;
}
