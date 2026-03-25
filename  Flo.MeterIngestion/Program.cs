using Flo.MeterIngestion.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddAppOpenTelemetry(builder.Configuration, builder.Logging);
builder.Services.AddConsumer(builder.Configuration);

var app = builder.Build();

app.MapHealthChecks("/healthz");
app.MapGet("/", () =>"flo.meter-ingestion");

app.Run();
