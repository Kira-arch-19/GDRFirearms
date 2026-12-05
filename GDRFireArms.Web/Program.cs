using GDRFireArms.Infrastructure;
using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Application;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddInfrastructure(
    builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("StaffOnly", policy =>
        policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Employee));
});
builder.Services.AddApplication();
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "Admin/{controller=Dashboard}/{action=Index}/{id?}")
    .RequireAuthorization("StaffOnly");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Attivare dopo aver applicato la prima migrazione.
// await IdentitySeeder.SeedAsync(app.Services);

app.Run();