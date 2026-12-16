using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace Lockte.Web;

/// <summary>
/// What the app needs when it runs in a container behind a reverse proxy (Ubuntu + docker compose), off when not set:
/// <list type="bullet">
/// <item><c>DataProtection:KeysPath</c> — the folder (a volume) that keeps the keys of the login cookies and antiforgery
/// tokens. Without it the keys live inside the container and every update would sign everyone out.</item>
/// <item><c>ReverseProxy:Enabled</c> — trusts <c>X-Forwarded-For</c>/<c>X-Forwarded-Proto</c> from the proxy, so the app sees
/// the user's address and scheme. Only the proxy can reach the app's port (compose network, port not published).
/// Added by a startup filter, so it runs first: WebApplication puts its own authentication/authorization middleware ahead of
/// anything Program.cs adds, and the login redirect they make would otherwise say http:// behind an HTTPS proxy.</item>
/// </list>
/// </summary>
public static class ContainerHosting
{
    public static IServiceCollection AddContainerHosting(this IServiceCollection services, IConfiguration configuration)
    {
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
            services.AddDataProtection().SetApplicationName("Lockte").PersistKeysToFileSystem(new DirectoryInfo(keysPath));

        if (configuration.GetValue("ReverseProxy:Enabled", false))
        {
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.ForwardLimit = 1;
                options.KnownIPNetworks.Clear(); // the proxy's address on the compose network is not fixed
                options.KnownProxies.Clear();
            });
            services.AddTransient<IStartupFilter, ForwardedHeadersFirst>();
        }
        return services;
    }

    private sealed class ForwardedHeadersFirst : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.UseForwardedHeaders();
            next(app);
        };
    }
}
