using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Lockte.Web.Accounts;

public static class AccountClaims
{
    public const string DisplayName = "lockte:display_name";
    public const string Admin = "lockte:admin";
    public const string MustChangePassword = "lockte:must_change_password";
    public const string ViewPay = "lockte:view_pay";
    /// <summary>One claim per program the user may only look at; the value is the program key.</summary>
    public const string ReadOnly = "lockte:read_only";
    /// <summary>One claim per program the user may open; the value is the program key (ADR 0005).</summary>
    public const string Program = "lockte:program";

    public static string DisplayNameOf(ClaimsPrincipal user)
        => user.FindFirstValue(DisplayName) ?? user.Identity?.Name ?? "";

    public static bool IsAdmin(ClaimsPrincipal user) => user.HasClaim(c => c.Type == Admin);

    /// <summary>#277: the user may see ข้อมูลค่าจ้าง. The admin never does.</summary>
    public static bool CanViewPay(ClaimsPrincipal user) => user.HasClaim(c => c.Type == ViewPay) && !IsAdmin(user);

    /// <summary>ดูอย่างเดียว in this program (<see cref="AppUser.ReadOnlyPrograms"/>).</summary>
    public static bool IsReadOnly(ClaimsPrincipal user, string programKey) => user.HasClaim(ReadOnly, programKey) && !IsAdmin(user);

    /// <summary>Every program the user may open is ดูอย่างเดียว: what decides pages and data of no single program.</summary>
    public static bool IsReadOnlyEverywhere(ClaimsPrincipal user)
        => !IsAdmin(user) && user.HasClaim(c => c.Type == ReadOnly) && user.FindAll(Program).All(c => user.HasClaim(ReadOnly, c.Value));

    /// <summary>ADR 0005: the user may open this program. The admin never does.</summary>
    public static bool CanUseProgram(ClaimsPrincipal user, string programKey)
        => user.HasClaim(Program, programKey) && !IsAdmin(user);

    /// <summary>Signed in as staff: not the admin, password not temporary (the <see cref="AuthPolicies.Staff"/> gate).</summary>
    public static bool IsStaff(ClaimsPrincipal user)
        => user.Identity?.IsAuthenticated == true && !IsAdmin(user) && !MustChange(user);

    public static bool MustChange(ClaimsPrincipal user) => user.HasClaim(c => c.Type == MustChangePassword);

    /// <summary>
    /// The one page this user may start from (base-relative): must change password → change-password page,
    /// admin → user management, everyone else → เมนูหลัก.
    /// </summary>
    public static string HomeHref(ClaimsPrincipal user)
        => MustChange(user) ? "Account/ChangePassword" : IsAdmin(user) ? "admin/users" : "";
}

/// <summary>Puts the display name, the admin / pay / must-change-password flags and the programs into the login cookie.</summary>
public sealed class AppClaimsPrincipalFactory(UserManager<AppUser> userManager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser>(userManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AccountClaims.DisplayName, user.DisplayName));
        if (user.IsAdmin) identity.AddClaim(new Claim(AccountClaims.Admin, "1"));
        if (user.CanViewPay && !user.IsAdmin) identity.AddClaim(new Claim(AccountClaims.ViewPay, "1"));
        if (!user.IsAdmin)
        {
            foreach (var program in ProgramAccess.Parse(user.Programs)) identity.AddClaim(new Claim(AccountClaims.Program, program));
            foreach (var program in ProgramAccess.Parse(user.ReadOnlyPrograms)) identity.AddClaim(new Claim(AccountClaims.ReadOnly, program));
        }
        if (user.MustChangePassword) identity.AddClaim(new Claim(AccountClaims.MustChangePassword, "1"));
        return identity;
    }
}

/// <summary>
/// Identity asks this before every sign-in (SignIn.RequireConfirmedAccount = true):
/// a deactivated user cannot sign in, even with the right password.
/// </summary>
public sealed class ActiveUserConfirmation : IUserConfirmation<AppUser>
{
    public Task<bool> IsConfirmedAsync(UserManager<AppUser> manager, AppUser user) => Task.FromResult(user.IsActive);
}
