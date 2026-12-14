
using GlobalIdentityService.Authorization;
using GlobalIdentityService.Configuration;
using GlobalIdentityService.Data;
using GlobalIdentityService.Models;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.OpenApi;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using System.Net;

namespace GlobalIdentityService
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var apis = builder.Configuration.GetSection("OAuthApis").Get<Dictionary<string, OAuthApi>>()
                ?? throw new InvalidOperationException("OAuthApis configuration is missing.");

            var connectionString = builder.Configuration.GetConnectionString("Identity");

            var services = builder.Services;

            services.AddControllersWithViews();
            services.AddProblemDetails();
            services.AddHttpContextAccessor();

            services.AddSwaggerGen(options =>
            {
                options.EnableAnnotations();
                options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.OAuth2,
                    Flows = new OpenApiOAuthFlows
                    {
                        AuthorizationCode = new OpenApiOAuthFlow
                        {
                            AuthorizationUrl = new Uri("/connect/authorize", UriKind.Relative),
                            TokenUrl = new Uri("/connect/token", UriKind.Relative),
                            Scopes = new Dictionary<string, string>
                            {
                                { "openid", "User authentication" },
                                { "identity_api", "Access to Identity API" },
                                { "offline_access", "Refresh token access" }
                            }
                        }
                    }
                });

                options.AddSecurityRequirement(document =>
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("oauth2", document)] = ["openid", "identity_api"]
                    });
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
            services.AddScoped<OAuthAuthorizationService>();
            services.AddScoped<OAuthClientService>();
            services.AddScoped<IAuthorizationHandler, PrivilegeAuthorizationHandler>();
            services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
            services.AddSingleton<IReadOnlyDictionary<string, OAuthApi>>(apis);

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
            services.AddAuthorization(options =>
            {
                options.AddPolicy("IdentityApi", policy =>
                {
                    policy.AddAuthenticationSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context => context.User.HasScope("identity_api"));
                });
            });

            services.AddOpenIddict().AddCore(options =>
            {
                options.UseEntityFrameworkCore().UseDbContext<OpenIddictDbContext>();
            }).AddServer(options =>
            {
                if (!builder.Environment.IsDevelopment())
                {
                    options.SetIssuer(new Uri("https://identity.antishelkon.ru/"));
                }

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

                options.RegisterScopes(apis.Values.Select(api => api.Scope).Distinct().ToArray());

                options.Configure(server =>
                {
                    server.CodeChallengeMethods.Remove(OpenIddictConstants.CodeChallengeMethods.Plain);
                });
            }).AddValidation(options =>
            {
                options.UseLocalServer();
                options.AddAudiences("identity_api");
                options.UseAspNetCore();
            });

            if (!builder.Environment.IsDevelopment())
            {
                var proxyAddresses = await Dns.GetHostAddressesAsync("nginx-proxy");

                services.Configure<ForwardedHeadersOptions>(options =>
                {
                    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

                    options.ForwardLimit = 1;

                    foreach (var address in proxyAddresses)
                        options.KnownProxies.Add(address);
                });
            }

            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
                app.UseForwardedHeaders();

            if (app.Environment.IsDevelopment())
                await OpenIddictSeeder.SeedAsync(app.Services);

            app.UseExceptionHandler();
            app.UseStatusCodePages();

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.OAuthClientId(app.Environment.IsDevelopment() ? "identity-swagger" : "identity-swagger-prod");
                options.OAuthAppName("Antishelkon Identity");
                options.OAuthUsePkce();
                options.OAuthScopes("openid", "identity_api", "offline_access");
            });

            app.MapControllers();

            await app.RunAsync();
        }
    }
}
