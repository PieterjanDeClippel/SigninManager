using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Keep the console quiet, so the logged cookies stand out.
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);

// A file database, so the user (and their security stamp) survives an app restart.
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite("Data Source=app.db"));
builder.Services.AddIdentity<IdentityUser, IdentityRole>().AddEntityFrameworkStores<AppDbContext>();
builder.Services.AddAuthorization();

var app = builder.Build();

await SeedDemoUser();

app.MapPost("/signin", async (Credentials credentials, HttpContext context,
    UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager) =>
{
    var user = await userManager.FindByNameAsync(credentials.UserName);
    if (user is null || !await userManager.CheckPasswordAsync(user, credentials.Password))
        return Results.Unauthorized();

    await signInManager.SignInAsync(user, isPersistent: false);
    LogSetCookie(context, "SignInAsync");
    return Results.NoContent();
});

app.MapPost("/signout", async (HttpContext context, SignInManager<IdentityUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    LogSetCookie(context, "SignOutAsync");
    return Results.NoContent();
});

// 401 without a valid cookie, otherwise HttpContext.User as JSON.
app.MapGet("/me", (ClaimsPrincipal user) => new
{
    user.Identity!.IsAuthenticated,
    user.Identity.AuthenticationType,
    user.Identity.Name,
    Claims = user.Claims.Select(claim => new { claim.Type, claim.Value }),
}).RequireAuthorization();

app.Run();

// The cookie is a credential: whoever has it is signed in. So never log it outside development.
void LogSetCookie(HttpContext context, string action)
{
    if (app.Environment.IsDevelopment())
        app.Logger.LogInformation("{Action} => Set-Cookie: {SetCookie}", action, context.Response.Headers.SetCookie.ToString());
}

async Task SeedDemoUser()
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    if (await userManager.FindByNameAsync("demo") is not null)
        return;

    var result = await userManager.CreateAsync(new IdentityUser("demo") { Email = "demo@example.com" }, "Passw0rd!");
    if (!result.Succeeded)
        throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
}

record Credentials(string UserName, string Password);

class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<IdentityUser>(options);
