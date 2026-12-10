using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Rym.Server.Data;
using Rym.Server.Features.Auth.Services;
using Rym.Server.Features.Reports.Data;
using Rym.Server.Features.Reports.Services;
using Rym.Server.Features.Security.Services;
using Rym.Server.Identity;
using Rym.Server.Infrastructure.Email;
using Rym.Server.Middleware;
using Rym.Server.Options;

namespace Rym.Server.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRymOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations();
        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations();

        return services;
    }

    public static IServiceCollection AddRymData(this IServiceCollection services)
    {
        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            var databaseOptions = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DatabaseOptions>>().Value;
            options.UseSqlServer(databaseOptions.ConnectionString);
        });

        return services;
    }

    public static IServiceCollection AddRymIdentity(this IServiceCollection services)
    {
        services
            .AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false;
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/login";
            options.AccessDeniedPath = "/login";
            options.Cookie.Name = "Rym.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.Events.OnRedirectToLogin = context =>
            {
                if (RequestPathConventions.IsApiRequest(context.Request))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                if (RequestPathConventions.IsApiRequest(context.Request))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy => policy.RequireRole(AppRoles.Admin));
            options.AddPolicy(AppPermissions.UsersManage, policy =>
                policy.RequireClaim(AppPermissions.ClaimType, AppPermissions.UsersManage));
            options.AddPolicy(AppPermissions.ReportsEventsAccess, policy =>
                policy.RequireClaim(AppPermissions.ClaimType, AppPermissions.ReportsEventsAccess));
            options.AddPolicy(AppPermissions.ReportsEventsDownload, policy =>
                policy.RequireClaim(AppPermissions.ClaimType, AppPermissions.ReportsEventsDownload));
            options.AddPolicy(AppPermissions.PreferencesManageOwn, policy =>
                policy.RequireClaim(AppPermissions.ClaimType, AppPermissions.PreferencesManageOwn));
        });

        return services;
    }

    public static IServiceCollection AddRymFeatureServices(this IServiceCollection services)
    {
        services.AddSingleton<OrderNumberNormalizer>();
        services.AddSingleton<IReportExcelGenerator, ClosedXmlReportExcelGenerator>();
        services.AddScoped<IEventReportRepository, SqlEventReportRepository>();
        services.AddScoped<IReportFileService, ReportFileService>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IdentitySeedService>();
        services.AddScoped<AdminCommandRunner>();
        services.AddScoped<AuthService>();
        services.AddScoped<RoleAdministrationService>();
        services.AddScoped<UserAdministrationService>();

        return services;
    }
}
