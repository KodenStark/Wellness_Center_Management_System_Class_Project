using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Wellness_Center_Management_System_Class_Project.Components;
using Wellness_Center_Management_System_Class_Project.Data;
using Wellness_Center_Management_System_Class_Project.Models;
using Wellness_Center_Management_System_Class_Project.Services;
using Microsoft.AspNetCore.Authentication;
using Wellness_Center_Management_System_Class_Project.Security;



var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddScoped<TenantContext>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler, TenantCircuitHandler>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<BookingCancellationService>();
builder.Services.AddSingleton<IMessageSender, ConsoleMessageSender>();
builder.Services.AddScoped<CheckInService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<IClaimsTransformation, RoleClaimsTransformation>();
builder.Services.AddScoped<BusinessRegistrationService>();
builder.Services.AddScoped<BusinessSettingsService>();

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("WmsDb")), ServiceLifetime.Scoped);

builder.Services.AddIdentity<UserAccount, IdentityRole<Guid>>(options =>
{
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 3;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options => options.LoginPath = "/login");
builder.Services.AddWmsPolicies();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await DevSeeder.SeedAsync(scope.ServiceProvider);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapPost("/account/login", async (HttpContext http, SignInManager<UserAccount> signIn, UserManager<UserAccount> users, AppDbContext db) =>
{
    var form = await http.Request.ReadFormAsync();
    var email = form["email"].ToString();
    var password = form["password"].ToString();

    var user = await users.FindByEmailAsync(email);
    if (user is null)
    {
        await LogFailedSignIn(db, email, null, "unknown email");
        return Results.Redirect("/login?error=invalid");
    }

    var result = await signIn.PasswordSignInAsync(user, password, isPersistent: false, lockoutOnFailure: true);

    if (result.IsLockedOut)
    {
        await LogFailedSignIn(db, email, user, "account locked");
        return Results.Redirect("/login?error=locked");
    }

    if (result.RequiresTwoFactor)
        return Results.Redirect("/login-2fa");

    if (!result.Succeeded)
    {
        await LogFailedSignIn(db, email, user, "wrong password");
        return Results.Redirect("/login?error=invalid");
    }

    user.LastSignIn = DateTime.UtcNow;
    await users.UpdateAsync(user);

    var privileged = user.Role is Enums.UserRole.Owner
        or Enums.UserRole.Manager
        or Enums.UserRole.RegionalManager;

    if (privileged && !user.TwoFactorEnabled)
        return Results.Redirect("/mfa/setup");

    return Results.Redirect("/");
});

app.MapPost("/account/login-2fa", async (HttpContext http, SignInManager<UserAccount> signIn, AppDbContext db) =>
{
    var form = await http.Request.ReadFormAsync();
    var code = form["code"].ToString().Replace(" ", "").Replace("-", "");

    var pending = await signIn.GetTwoFactorAuthenticationUserAsync();
    var result = await signIn.TwoFactorAuthenticatorSignInAsync(code, isPersistent: false, rememberClient: false);

    if (result.IsLockedOut)
    {
        await LogFailedSignIn(db, pending?.Email ?? "unknown", pending, "locked during two-factor check");
        return Results.Redirect("/login?error=locked");
    }

    if (!result.Succeeded)
    {
        await LogFailedSignIn(db, pending?.Email ?? "unknown", pending, "wrong two-factor code");
        return Results.Redirect("/login-2fa?error=invalid");
    }

    return Results.Redirect("/");
});

static async Task LogFailedSignIn(AppDbContext db, string email, UserAccount? user, string reason)
{
    db.AuditLogEntries.Add(new AuditLogEntry
    {
        BusinessId = user?.BusinessID,
        ActorAccountId = user?.Id,
        ActorEmail = email,
        Action = $"SignInFailed: {reason}",
        ObjectType = "UserAccount",
        ObjectId = user?.Id,
        AtUtc = DateTime.UtcNow
    });
    await db.SaveChangesAsync();
}

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<UserAccount>>();

    if (await users.FindByEmailAsync("test@wms.local") is null)
    {
        var testUser = new UserAccount
        {
            UserName = "test@wms.local",
            Email = "test@wms.local",
            Role = Enums.UserRole.Owner
        };
        await users.CreateAsync(testUser, "Password123!");
    }
}

app.MapPost("/account/register", async (HttpContext http, BusinessRegistrationService registration, SignInManager<UserAccount> signIn) =>
{
    var form = await http.Request.ReadFormAsync();
    string Field(string name) => form[name].ToString().Trim();

    try
    {
        if (!Enum.TryParse(Field("role"), out Enums.UserRole role))
            throw new RegistrationException("Choose your position from the list.");

        var account = await registration.RegisterAsync(new RegistrationRequest(
            LegalName: Field("legalName"),
            DisplayName: Field("displayName"),
            TimeZone: Field("timeZone"),
            LocationName: Field("locationName"),
            Address: Field("address"),
            Hours: Field("hours"),
            FirstName: Field("firstName"),
            LastName: Field("lastName"),
            Email: Field("email"),
            Password: form["password"].ToString(),
            Role: role));

        await signIn.SignInAsync(account, isPersistent: false);

        var privileged = account.Role is Enums.UserRole.Owner
            or Enums.UserRole.Manager
            or Enums.UserRole.RegionalManager;

        return Results.Redirect(privileged ? "/mfa/setup" : "/");
    }
    catch (RegistrationException ex)
    {
        return Results.Redirect($"/business/register?error={Uri.EscapeDataString(ex.Message)}");
    }
});

app.MapPost("/account/logout", async (SignInManager<UserAccount> signIn) =>
{
    await signIn.SignOutAsync();
    return Results.Redirect("/login");
});

app.Run();