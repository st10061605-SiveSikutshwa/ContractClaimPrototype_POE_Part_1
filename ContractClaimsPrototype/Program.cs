using System.Net.Http;
using ContractClaimsPrototype.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------
// DEV-ONLY: Register a named HttpClient that bypasses TLS validation.
// Keep this inside the IsDevelopment() guard so it never runs in production.
// -----------------------------
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHttpClient("noVerify")
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            // WARNING: Accepts any server certificate. DEV ONLY.
            ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        });
}

// -----------------------------
// Application services
// -----------------------------
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<FakeDataService>(); // in-memory prototype data

var app = builder.Build();

// -----------------------------
// HTTP pipeline
// -----------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
