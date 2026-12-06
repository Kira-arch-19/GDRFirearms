using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;

namespace GDRFireArms.Web.Security;

public static class GdrProduction
{
    public static bool IsContainer => Environment.GetEnvironmentVariable("GDR_CONTAINER") == "1";

    public static void Configure(WebApplicationBuilder builder)
    {
        if (!IsContainer) return;
        if (!builder.Environment.IsProduction())
            throw new InvalidOperationException("Il container deve usare Production.");
        builder.Configuration.AddKeyPerFile("/run/gdr-config", optional: false);
        var proxy = IPAddress.Parse(builder.Configuration["Security:ProxyAddress"] ?? throw new InvalidOperationException("Proxy non configurato."));
        var hosts = builder.Configuration["AllowedHosts"];
        if (string.IsNullOrWhiteSpace(hosts) || hosts.Contains('*'))
            throw new InvalidOperationException("AllowedHosts deve indicare i domini effettivi.");
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.ForwardLimit = 1;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
            o.KnownProxies.Add(proxy);
        });
        // Directory persistente su volume cifrato, accessibile soltanto all'utente del servizio.
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo("/var/lib/gdr/keys"))
            .SetApplicationName("GDRFirearms.Production");
        builder.Services.AddHttpsRedirection(o => o.HttpsPort = 443);
        // La produzione containerizzata non può disattivare l'obbligo MFA via un file di configurazione.
        builder.Configuration["Security:RequireAdminMfa"] = "true";
    }

    public static void Apply(WebApplication app)
    {
        if (IsContainer) app.UseForwardedHeaders();
    }
}
