using Grpc.Core;
using SmartFleet.Telemetry;
namespace SmartFleet.Telemetry.Services
{
    public class TelemetryServiceImpl  : Telemetry.TelemetryBase
    {
        public override async Task StreamTelemetry(
       IAsyncStreamReader<TelemetryData> requestStream,
       IServerStreamWriter<TelemetryAck> responseStream,
       ServerCallContext context)
        {
            await foreach (var item in requestStream.ReadAllAsync())
            {
                Console.WriteLine($"Telemetry from {item.VehicleId}: speed={item.Speed}, fuel={item.FuelLevel}");
                await responseStream.WriteAsync(new TelemetryAck
                {
                    Message = $"Received telemetry from {item.VehicleId}"
                });
            }
        }
    }
}
