using BrfOnline;
using BrfOnline.Auth;
using BrfOnline.Services;
using BrfOnline.Services.Api;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<SonnerService>();
builder.Services.AddScoped<ISonnerService>(sp => sp.GetRequiredService<SonnerService>());

// Auth & Policy-based Authorization
builder.Services.AddScoped<MockAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<MockAuthenticationStateProvider>());
builder.Services.AddAuthorizationCore(options =>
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

// API Client (Mock in-memory di Fase 1; HttpBrfApiClient ditambahkan di Fase 5)
builder.Services.AddScoped<IBrfApiClient, MockBrfApiClient>();

await builder.Build().RunAsync();
