using BrfOnline.Auth;
using BrfOnline.Data;
using BrfOnline.Services;
using BrfOnline.Services.Api;
using BrfOnline.Views.Shared;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// MVC API Controllers + Interactive Server Razor Views (ShellUI)
builder.Services.AddControllers();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Authentication & Policy-based Authorization (shared across MVC Controllers & Views)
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
builder.Services.AddScoped<SonnerService>();
builder.Services.AddScoped<ISonnerService>(sp => sp.GetRequiredService<SonnerService>());

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Map ASP.NET Core MVC Controllers (/api/*)
app.MapControllers();

// Map Interactive ShellUI Views
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
