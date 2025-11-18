using System.Net.Http;
using ContractClaimsPrototype.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------
// Database Context (EF Core)
// -----------------------------
builder.Services.AddDbContext<CmcsDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql =>
        {
            // Optional: resiliency for transient DB startup issues
            sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(5), null);
        }
    )
);

// -----------------------------
// DEV-ONLY: Allow HTTP client ignoring SSL for local testing
// -----------------------------
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHttpClient("noVerify")
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            // ⚠️ DEV ONLY: disables SSL verification
            ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        });
}

// -----------------------------
// MVC Services
// -----------------------------
builder.Services.AddControllersWithViews();

var app = builder.Build();

// -----------------------------
// ✅ DEV-HELPER: create DB & apply migrations automatically
// -----------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CmcsDbContext>();
    db.Database.Migrate();   // <-- this line creates CMCS_Part2 if missing
}

// -----------------------------
// HTTP Pipeline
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
