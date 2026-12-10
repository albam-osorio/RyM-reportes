using Rym.Server.Features.Security.Services;
using Rym.Server.Middleware;

namespace Rym.Server.Configuration;

public static class WebApplicationExtensions
{
    public static async Task<bool> RunRymStartupTasksAsync(this WebApplication app, string[] args)
    {
        using var scope = app.Services.CreateScope();
        if (args.Length > 0 && string.Equals(args[0], "admin", StringComparison.OrdinalIgnoreCase))
        {
            var runner = scope.ServiceProvider.GetRequiredService<AdminCommandRunner>();
            Environment.ExitCode = await runner.RunAsync(args, CancellationToken.None);
            return true;
        }

        await scope.ServiceProvider.GetRequiredService<IdentitySeedService>().InitializeAsync(CancellationToken.None);
        return false;
    }

    public static WebApplication UseRymPipeline(this WebApplication app)
    {
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseForcePasswordChange();
        app.UseAuthorization();

        return app;
    }
}
