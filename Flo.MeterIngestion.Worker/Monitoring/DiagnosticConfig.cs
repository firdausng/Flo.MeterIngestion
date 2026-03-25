using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Flo.MeterIngestion.Worker.Monitoring;

public static class DiagnosticsConfig
{
    public const string ServiceName = "MeterIngestion";
    public static Meter Meter = new(ServiceName);
    public static Counter<long> MeterCount = Meter.CreateCounter<long>("meter.count");
    public static ActivitySource Source = new ActivitySource(ServiceName);
}