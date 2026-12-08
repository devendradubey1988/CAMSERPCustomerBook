using CustomerRegistry.Data;
using CustomerRegistry.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddDefaultIdentity<IdentityUser>(o =>
{
    o.SignIn.RequireConfirmedAccount = false;
    o.Password.RequiredLength = 10;
    o.Lockout.MaxFailedAccessAttempts = 5;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<AppDbContext>();

var keyPath = builder.Configuration["DataProtection:KeyPath"];
if (string.IsNullOrWhiteSpace(keyPath)) keyPath = Path.Combine(builder.Environment.ContentRootPath, "keys");
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keyPath))
    .SetApplicationName("CustomerRegistry");
builder.Services.AddSingleton<SecretProtector>();

builder.Services.AddAuthorization(o => o.AddPolicy("AdminOnly", p => p.RequireRole("Admin")));
builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/");
    o.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    o.Conventions.AuthorizeFolder("/Modules", "AdminOnly");
    // Public self-registration is disabled: only admins create users (Admin > Users).
    o.Conventions.AuthorizeAreaPage("Identity", "/Account/Register", "AdminOnly");
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    // Set Database:AutoMigrate=false when you apply the SQL schema script yourself (recommended on IIS/production)
    if (builder.Configuration.GetValue<bool?>("Database:AutoMigrate") ?? true)
        sp.GetRequiredService<AppDbContext>().Database.Migrate();

    var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var r in new[] { "Admin", "User" })
        if (!await roles.RoleExistsAsync(r)) await roles.CreateAsync(new IdentityRole(r));

    var users = sp.GetRequiredService<UserManager<IdentityUser>>();
    var email = builder.Configuration["Seed:AdminEmail"];
    var pwd = builder.Configuration["Seed:AdminPassword"];
    if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(pwd) && !users.Users.Any())
    {
        var admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var res = await users.CreateAsync(admin, pwd);
        if (res.Succeeded) await users.AddToRoleAsync(admin, "Admin");
    }
}

if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
