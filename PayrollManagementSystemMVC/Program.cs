var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Login uses a cookie. Every page requires a signed-in user unless it is marked [AllowAnonymous].
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Cookie.HttpOnly = true;
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Create the users table and the first admin account if needed.
try
{
    PayrollManagementSystemMVC.Services.UserService.Initialize();
}
catch (Exception ex)
{
    Console.WriteLine("User setup failed (is the database reachable?): " + ex.Message);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// No app.UseHttpsRedirection() here: when running behind Railway (or any reverse
// proxy that already terminates HTTPS for us), forcing an internal redirect can
// create an infinite redirect loop. Railway's edge already serves https:// to the
// browser, so this app only needs to speak plain http internally.
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();