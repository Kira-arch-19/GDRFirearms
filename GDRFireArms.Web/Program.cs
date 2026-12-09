using GDRFireArms.Infrastructure;
using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Application;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);
GDRFireArms.Web.Security.GdrProduction.Configure(builder);

builder.Services.AddControllersWithViews(o => o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("StaffOnly", policy =>
        policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Employee));
});
builder.Services.AddApplication();

builder.Services.AddInfrastructure(
    builder.Configuration);
builder.Services.Configure<
    Microsoft.AspNetCore.Identity.SecurityStampValidatorOptions>(
    options =>
    {
        options.ValidationInterval = TimeSpan.Zero;
    });

builder.Services.Configure<
    Microsoft.AspNetCore.Http.Features.FormOptions>(
    options =>
    {
        options.MultipartBodyLengthLimit = 55L * 1024 * 1024;
    });

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 55L * 1024 * 1024;
});

GDRFireArms.Web.Security.GdrMfaConfiguration.AddGdrMfa(builder.Services);

var app = builder.Build();
GDRFireArms.Web.Security.GdrProduction.Apply(app);
if (args.Contains("--gdr-migrate=true", StringComparer.Ordinal) || args.Contains("--gdr-bootstrap=true", StringComparer.Ordinal))
{
    await using (app)
        Environment.ExitCode = await GDRFireArms.Web.Maintenance.GdrReleaseChecks.DatabaseAsync(app.Services, args.Contains("--gdr-bootstrap=true", StringComparer.Ordinal));
    return;
}

// Local CLI only. Never routed as an HTTP action.
var vaultCommand = args.SingleOrDefault(a => a.StartsWith("--gdr-vault=", StringComparison.Ordinal));
if (vaultCommand is not null)
{
    await using (app)
        Environment.ExitCode = await GDRFireArms.Web.Maintenance.GdrVaultMaintenance.RunAsync(app.Services, vaultCommand[12..]);
    return;
}
// Do not start with a missing or invalid encryption key.
GDRFireArms.Infrastructure.Security.GdrVault.EnsureKey();

// GDR: synthetic archive fixture; explicit local process argument only.
if (args.Contains("--seed-demo=true", StringComparer.Ordinal))
{
    await using (app)
        Environment.ExitCode = await GDRFireArms.Web.Maintenance.GdrDemoSeed.RunAsync(app.Services, app.Environment);
    return;
}


// Explicit process argument only: not a configuration setting or HTTP endpoint.
if (args.Contains("--mfa-emergency-recovery=true", StringComparer.Ordinal))
{
    await using (app)
    {
        Environment.ExitCode = await GDRFireArms.Web.Maintenance.MfaEmergencyRecovery.RunAsync(app.Services, app.Environment.EnvironmentName);
    }
    return;
}

// Local maintenance command; never exposed as a web endpoint.
var pdfRebuildMode = builder.Configuration["regenerate-archive-pdfs"];
if (pdfRebuildMode is not null)
{
    if (!app.Environment.IsDevelopment() || pdfRebuildMode is not ("preview" or "apply"))
        throw new InvalidOperationException("Comando consentito solo in Development: preview oppure apply.");
    Environment.ExitCode = await GDRFireArms.Web.Maintenance.ArchivePdfRebuild.RunAsync(app.Services, pdfRebuildMode == "apply");
    return;
}
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseMiddleware<GDRFireArms.Web.Middleware.GdrSecurityHeaders>();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseRateLimiter();
app.UseMiddleware<GDRFireArms.Web.Middleware.GdrMfaGate>();
app.UseMiddleware<GDRFireArms.Web.Middleware.AuditLogMiddleware>();

app.UseAuthorization();
app.UseMiddleware<GDRFireArms.Web.Middleware.GdrReadAudit>();

app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "Admin/{controller=Dashboard}/{action=Index}/{id?}")
    .RequireAuthorization("StaffOnly");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

if (args.Contains("--gdr-check-auth=true", StringComparer.Ordinal))
{
    await using (app)
        Environment.ExitCode = await GDRFireArms.Web.Maintenance.GdrReleaseChecks.CheckAuthorizationAsync(app);
    return;
}
await IdentitySeeder.SeedAsync(app.Services);

app.Run();



