using Flo.MeterIngestion.Application;
using Flo.MeterIngestion.Infrastructure;
using Flo.MeterIngestion.Worker.Extensions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddHealthChecks();
builder.Services.AddAppOpenTelemetry(builder.Configuration, builder.Logging);

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddConsumer(builder.Configuration);

var app = builder.Build();

app.MapHealthChecks("/healthz");
app.MapGet("/", () => "flo.meter-ingestion");

app.Run();
