using Microsoft.AspNetCore.Antiforgery;

namespace Lockte.Web.Accounts;

/// <summary>
/// A sign-in or change-password form whose antiforgery token no longer matches the browser's cookie — the page was
/// left open while the user signed in in another tab, or the cookie went away — goes back to its page instead of
/// the bare "HTTP ERROR 400" that the antiforgery check answers (14/12/2569, seen through the DDNS address).
/// </summary>
internal static class StaleAccountForm
{
    public const string LoginPath = "/Account/Login";
    public const string ChangePasswordPath = "/Account/ChangePassword";

    /// <summary>The query reason the login page shows a notice for.</summary>
    public const string ExpiredReason = "expired";

    /// <summary>Where a stale post to <paramref name="path"/> goes; null for a path this does not handle.</summary>
    public static string? RedirectFor(PathString path, bool signedIn)
    {
        if (path.Equals(LoginPath, StringComparison.OrdinalIgnoreCase))
            // already signed in (in another tab): the login page would sign them out, so go to their start page
            return signedIn ? AccountsRegistration.HomeEndpoint : $"{LoginPath}?reason={ExpiredReason}";
        if (path.Equals(ChangePasswordPath, StringComparison.OrdinalIgnoreCase))
            return ChangePasswordPath;
        return null;
    }

    /// <summary>Before <c>UseAntiforgery</c>.</summary>
    public static IApplicationBuilder UseStaleAccountFormRedirect(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (HttpMethods.IsPost(context.Request.Method)
            && RedirectFor(context.Request.Path, context.User.Identity?.IsAuthenticated == true) is { } target
            && !await context.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(context))
        {
            context.Response.Redirect(target);
            return;
        }
        await next();
    });
}
