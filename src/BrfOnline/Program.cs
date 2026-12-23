using BrfOnline.Auth;
using BrfOnline.Components;
using BrfOnline.Data;
using BrfOnline.Entities;
using BrfOnline.Services;
using BrfOnline.Services.Brf;
using BrfOnline.Services.Login;
using BrfOnline.Services.MasterData;
using BrfOnline.Services.RatePriorities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(connectionString), ServiceLifetime.Scoped);

// MVC API Controllers + Interactive Server Razor Components (ShellUI)
builder.Services.AddControllers();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Authentication & Policy-based Authorization (shared across MVC Controllers & Blazor Components)
builder.Services.AddAuthentication(MockAuthHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, MockAuthHandler>(MockAuthHandler.SchemeName, null);

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in Permissions.All)
    {
        options.AddPolicy(permission, policy =>
            policy.RequireClaim(Permissions.ClaimType, permission));
    }

    options.AddPolicy("BrfReadAny", policy =>
        policy.RequireAssertion(ctx =>
            ctx.User.HasClaim(Permissions.ClaimType, Permissions.BrfReadAll) ||
            ctx.User.HasClaim(Permissions.ClaimType, Permissions.BrfReadOwn)));
});

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<MockAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<MockAuthenticationStateProvider>());

// Domain Store & Services
builder.Services.AddSingleton<BrfStore>();
builder.Services.AddScoped<IBrfApiClient, MockBrfApiClient>();
builder.Services.AddScoped<IPasswordHasher<UsersAuth>, PasswordHasher<UsersAuth>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IRolesService, RolesService>();
builder.Services.AddScoped<IDepartmentsService, DepartmentsService>();
builder.Services.AddScoped<IUsersService, UsersService>();
builder.Services.AddScoped<IRatePrioritiesService, RatePrioritiesService>();
builder.Services.AddScoped<SonnerService>();
builder.Services.AddScoped<ISonnerService>(sp => sp.GetRequiredService<SonnerService>());

var app = builder.Build();

if (args.Contains("--seed", StringComparer.OrdinalIgnoreCase))
{
    var ok = await DbSeeder.SeedAsync(app.Services);
    if (!ok)
    {
        Environment.ExitCode = 1;
    }
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();

// Pastikan response error kosong dari endpoint /api/* (401, 403, 404, 405) tetap mengembalikan JSON
app.UseStatusCodePages(async statusCodeContext =>
{
    var httpContext = statusCodeContext.HttpContext;
    if (!httpContext.Request.Path.StartsWithSegments("/api"))
    {
        return;
    }

    var status = httpContext.Response.StatusCode;
    var message = status switch
    {
        StatusCodes.Status401Unauthorized => "Autentikasi diperlukan.",
        StatusCodes.Status403Forbidden => "Anda tidak memiliki izin untuk mengakses resource ini.",
        StatusCodes.Status404NotFound => "Endpoint tidak ditemukan.",
        StatusCodes.Status405MethodNotAllowed => "Metode HTTP tidak diizinkan.",
        _ => "Terjadi kesalahan pada permintaan."
    };

    httpContext.Response.ContentType = "application/json; charset=utf-8";
    await httpContext.Response.WriteAsJsonAsync(new
    {
        status,
        message,
        errors = (object?)null
    });
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Map ASP.NET Core MVC Controllers (/api/*)
app.MapControllers();

// Fallback 404 JSON untuk route /api/* yang tidak terdaftar
app.MapFallback("/api/{**slug}", () => Results.NotFound(new
{
    status = StatusCodes.Status404NotFound,
    message = "Endpoint tidak ditemukan.",
    errors = (object?)null
}));

// Map Interactive Blazor Components (ShellUI)
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
