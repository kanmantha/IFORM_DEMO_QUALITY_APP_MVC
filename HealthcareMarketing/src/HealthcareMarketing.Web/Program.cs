using HealthcareMarketing.Web.Components;
using HealthcareMarketing.Web.Services;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var configuredApiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5101";

// Render supplies private service addresses as "host:port" via hostport.
if (!configuredApiBaseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
    !configuredApiBaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
{
    configuredApiBaseUrl = $"http://{configuredApiBaseUrl}";
}

var apiBaseUrl = configuredApiBaseUrl;
builder.Services.AddHttpClient("Api", client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<JsBridge>();

var app = builder.Build();

var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
