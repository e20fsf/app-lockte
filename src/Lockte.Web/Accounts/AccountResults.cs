using Microsoft.AspNetCore.Identity;

namespace Lockte.Web.Accounts;

public enum LoginStatus
{
    Succeeded,
    /// <summary>Password correct, but it is a temporary one: sign in only to the change-password page.</summary>
    MustChangePassword,
    LockedOut,
    Disabled,
    Invalid,
}

public sealed record LoginResult(LoginStatus Status, string? UserId = null, DateTimeOffset? LockedUntil = null)
{
    public bool CanSignIn => Status is LoginStatus.Succeeded or LoginStatus.MustChangePassword;
}

/// <summary>Outcome of an account change; <see cref="Errors"/> are Thai messages for the screen.</summary>
public sealed record AccountResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static AccountResult Ok { get; } = new(true, []);

    public static AccountResult Fail(params string[] errors) => new(false, errors);

    public static AccountResult From(IdentityResult result)
        => result.Succeeded ? Ok : new(false, result.Errors.Select(e => e.Description).ToArray());
}

public sealed record UserSummary(
    string Id,
    string UserName,
    string DisplayName,
    bool IsAdmin,
    bool IsActive,
    bool MustChangePassword,
    bool CanViewPay,
    IReadOnlyList<string> Programs,
    IReadOnlyList<string> ReadOnlyPrograms,
    DateTimeOffset? LockedUntil,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    string UpdatedBy,
    DateTimeOffset UpdatedAt,
    byte[] RowVersion);

/// <summary>What <see cref="UserAdminService.CreateMissingAsync"/> did, by user name.</summary>
public sealed record SeedUsersResult(IReadOnlyList<string> Created, IReadOnlyList<string> Skipped, IReadOnlyList<string> Errors);

/// <summary>What the form แก้สิทธิ์ saves. For an admin the programs and the pay right are dropped.</summary>
public sealed record UserAccess(string DisplayName, bool IsAdmin, IReadOnlyCollection<string> Programs,
    IReadOnlyCollection<string> ReadOnlyPrograms, bool CanViewPay);
