using Rym.Server.Configuration;
using Rym.Server.Features.Auth.Endpoints;
using Rym.Server.Features.Reports.Endpoints;
using Rym.Server.Features.Security.Endpoints;
using Rym.Server.Features.Shared.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService(options => options.ServiceName = "RYM Server");

builder.Services.AddRymOptions(builder.Configuration);
builder.Services.AddRymData();
builder.Services.AddRymIdentity();
builder.Services.AddRymFeatureServices();

var app = builder.Build();

if (await app.RunRymStartupTasksAsync(args))
{
    return;
}

app.UseRymPipeline();

app.MapHealthEndpoints();
app.MapSpaEndpoints();
app.MapAuthEndpoints();
app.MapSecurityEndpoints();
app.MapReportEndpoints();

app.Run();
