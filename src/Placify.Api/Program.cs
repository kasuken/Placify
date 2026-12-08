using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

// Rendered images are small; cap the in-memory cache at 64 MB (entry size = byte length).
builder.Services.AddMemoryCache(o => o.SizeLimit = 64 * 1024 * 1024);

builder.Build().Run();
