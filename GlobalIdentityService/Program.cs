
using GlobalIdentityService.Authorization;
using GlobalIdentityService.Data;
using GlobalIdentityService.Models;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace GlobalIdentityService
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var connectionString = builder.Configuration.GetConnectionString("Identity");

            var services = builder.Services;

            services.AddControllersWithViews();
            services.AddProblemDetails();
            services.AddHttpContextAccessor();

            services.AddSwaggerGen(options =>
            {
                options.EnableAnnotations();
            });

            services.AddDbContext<IdentityDbContext>(options => options.UseNpgsql(connectionString));
            services.AddDbContext<OpenIddictDbContext>(options =>
            {
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__EFMigrationsHistory","openiddict");
                });
                options.UseOpenIddict();
            });

            services.AddScoped<RequestContext>();
            services.AddScoped<UserSecurityAuditService>();
            services.AddScoped<RoleSecurityAuditService>();
            services.AddExceptionHandler<GlobalExceptionHandler>();
            services.AddScoped<ApplicationService>();
            services.AddScoped<UserService>();
            services.AddScoped<PrivilegeService>();
            services.AddScoped<RoleService>();
            services.AddScoped<PermissionService>();
            services.AddScoped<CredentialsService>();
            services.AddScoped<IAuthorizationHandler, PrivilegeAuthorizationHandler>();
            services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.Cookie.Name = "Identity.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.LoginPath = "/account/login";
                    options.ExpireTimeSpan = TimeSpan.FromDays(1);
                    options.SlidingExpiration = true;
                });
            services.AddAuthorization();

            services.AddOpenIddict().AddCore(options =>
            {
                options.UseEntityFrameworkCore().UseDbContext<OpenIddictDbContext>();
            }).AddServer(options =>
            {
                options.SetAuthorizationEndpointUris("connect/authorize");
                options.SetTokenEndpointUris("connect/token");

                options.AllowAuthorizationCodeFlow();
                options.AllowRefreshTokenFlow();
                options.RequireProofKeyForCodeExchange();

                options.SetAccessTokenLifetime(TimeSpan.FromMinutes(15));
                options.SetRefreshTokenLifetime(TimeSpan.FromDays(30));
                options.SetAuthorizationCodeLifetime(TimeSpan.FromMinutes(2));
                options.SetIdentityTokenLifetime(TimeSpan.FromMinutes(15));

                options.AddDevelopmentEncryptionCertificate();
                options.AddDevelopmentSigningCertificate();

                options.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough();
            });

            var app = builder.Build();

            await OpenIddictSeeder.SeedAsync(app.Services);

            app.UseExceptionHandler();
            app.UseStatusCodePages();

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSwagger();
            app.UseSwaggerUI();

            app.MapControllers();

            app.RunAsync();
        }
    }
}
