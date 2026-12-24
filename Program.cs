using System.Net.NetworkInformation;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Pharma_Track.Data;
using Pharma_Track.Models;
using Pharma_Track.Repositories;
using Pharma_Track.Repositories.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Pharma_Track.Repositories.Cached;
using Pharma_Track.Middleware;
using Pharma_Track.Hubs;
using Pharma_Track.Services;

namespace Pharma_Track
{
    public class Program
    {
        static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;

                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })

 .AddRoles<IdentityRole>()
 .AddEntityFrameworkStores<ApplicationDbContext>();
            builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);
            builder.Services.AddControllersWithViews();
            builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();
            builder.Services.AddMemoryCache();

            // The real repositories are registered by their own class.
            // The interface then resolves to the caching wrapper around the real one.
            builder.Services.AddScoped<CategoryRepository>();
            builder.Services.AddScoped<ICategoryRepository>(sp => new CachedCategoryRepository(
                sp.GetRequiredService<CategoryRepository>(),
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<ILogger<CachedCategoryRepository>>()));

            builder.Services.AddScoped<SupplierRepository>();
            builder.Services.AddScoped<ISupplierRepository>(sp => new CachedSupplierRepository(
                sp.GetRequiredService<SupplierRepository>(),
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<ILogger<CachedSupplierRepository>>()));

            builder.Services.AddScoped<MedicineRepository>();
            builder.Services.AddScoped<IMedicineRepository>(sp => new CachedMedicineRepository(
                sp.GetRequiredService<MedicineRepository>(),
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<ILogger<CachedMedicineRepository>>()));
            builder.Services.AddScoped<IPurchaseRepository, PurchaseRepository>();
            builder.Services.AddScoped<IStockRepository, StockRepository>();
            builder.Services.AddScoped<ISaleRepository, SaleRepository>();
            builder.Services.AddScoped<IAlertRepository, AlertRepository>();
            builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
            builder.Services.AddSignalR();
            builder.Services.AddScoped<ILiveUpdateService, LiveUpdateService>();
            var redisConnection = builder.Configuration["Redis:ConnectionString"];
            if (!string.IsNullOrWhiteSpace(redisConnection))
            {
                // Shared store: survives an app restart and can be shared by several servers
                builder.Services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = redisConnection;
                    options.InstanceName = "PharmaTrack:";
                });
            }
            else
            {
                builder.Services.AddDistributedMemoryCache();   // fallback when Redis is not configured
            }
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromHours(2);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });
            var app = builder.Build();
            app.Logger.LogInformation("Session and distributed cache store: {Store}",
    string.IsNullOrWhiteSpace(redisConnection) ? "in-memory" : "Redis");
            using (var scope = app.Services.CreateScope())
            {
                await DbSeeder.SeedAsync(scope.ServiceProvider);
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseRequestTiming();   // custom class-based middleware

            // Inline middleware: add protective headers to every response
            app.Use(async (context, next) =>
            {
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
                context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                await next();
            });

            app.UseRouting();
            app.UseSession();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapRazorPages()
               .WithStaticAssets();
            app.MapHub<PharmacyHub>("/hubs/pharmacy");
            app.Run();
        }
    }
}
