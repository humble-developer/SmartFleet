using Microsoft.EntityFrameworkCore;
using Serilog;
using Dapper;
using Microsoft.EntityFrameworkCore.SqlServer;
using Microsoft.Data.SqlClient;
using System.Data;
using Grpc.Net.Client;
using SmartFleet.Telemetry;
using SmartFleet.Telemetry.Services;
/**/
  

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, lc) => lc.WriteTo.Console());
var writeConn = builder.Configuration.GetConnectionString("WriteConnection");
var readConn = builder.Configuration.GetConnectionString("ReadConnection");

builder.Services.AddDbContext<TripWriteDb>(opt =>
    opt.UseSqlServer(writeConn ?? "Server=LAPTOP-PL9LR717\\MSSQLSERVER01;Database=TripWriteDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"));

builder.Services.AddSingleton<Func<string, IDbConnection>>(sp =>
    connStr => new SqlConnection(connStr));

//added by bv

//builder.Services.AddSingleton(sp =>
//{
//    // gRPC channel to Telemetry service
//    var channel = GrpcChannel.ForAddress("https://localhost:5003");
//    return new TelemetryService.TelemetryServiceClient(channel);
//});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
// Write model - create trips (idempotent)
app.MapPost("/trips", async (TripCreateModel model, TripWriteDb db, HttpRequest req) =>
{
    var idempotency = req.Headers["Idempotency-Key"].FirstOrDefault();
    if (!string.IsNullOrEmpty(idempotency) && !SmartFleet.Common.IdempotencyStore.TryAdd(idempotency, TimeSpan.FromMinutes(5)))
        return Results.Conflict("Duplicate request.");

    var trip = new Trip { Id = Guid.NewGuid(), DriverId = model.DriverId, VehicleId = model.VehicleId, Route = model.Route, Status = "Scheduled" };
    db.Trips.Add(trip);
    await db.SaveChangesAsync();

    using var conn = new SqlConnection (readConn);//added by bv
    //await conn.ExecuteAsync("INSERT INTO trip_read (id, driverid, vehicleid, route, status) VALUES (@Id, @DriverId, @VehicleId, @Route, @Status)",
    //    new { trip.Id, trip.DriverId, trip.VehicleId, trip.Route, trip.Status });
    //var telemetryClient = app.Services.GetRequiredService<TelemetryService.TelemetryServiceClient>();

    //// Send telemetry (initial status = Scheduled)
    //var telemetryRequest = new TelemetryRequest
    //{
    //    TripId = trip.Id.ToString(),
    //    VehicleId = trip.VehicleId.ToString(),
    //    Latitude = "0.0", // optional: set from GPS device
    //    Longitude = "0.0",
    //    Status = trip.Status
    //};

    //var telemetryResponse = await telemetryClient.RecordTelemetryAsync(telemetryRequest);
    //if (!telemetryResponse.Success)
    //{
    //    Console.WriteLine($"Telemetry failed for Trip {trip.Id}");
    //}

    return Results.Created($"/trips/{trip.Id}", trip);
});

// Read model - optimized queries
app.MapGet("/trips", async (string? status, Func<string, IDbConnection> connFactory) =>
{
     using var conn = connFactory(readConn);
    var sql = "SELECT id, driverid as DriverId, vehicleid as VehicleId, route, status FROM trip_read";
    if (!string.IsNullOrEmpty(status)) sql += " WHERE status = @status";
    var res = await conn.QueryAsync<TripReadModel>(sql, new { status });
    return Results.Ok(res);
});


// Update trip - change route or status
app.MapPut("/trips/{id}", async (Guid id, TripUpdateModel update, TripWriteDb db) =>
{
    var trip = await db.Trips.FindAsync(id);

    if (trip is null)
        return Results.NotFound($"Trip {id} not found");

    // Update fields
   
    trip.Route = update.Route;
    trip.Status = update.Status;
    await db.SaveChangesAsync();
    //var telemetryClient = app.Services.GetRequiredService<TelemetryService.TelemetryServiceClient>();

    //await telemetryClient.RecordTelemetryAsync(new TelemetryRequest
    //{
    //    TripId = trip.Id.ToString(),
    //    VehicleId = trip.VehicleId.ToString(),
    //    Latitude = "12.9716", // sample
    //    Longitude = "77.5946",
    //    Status = trip.Status
    //});
    return Results.Ok(trip);
}); 

app.Run();

public class TripCreateModel
{
    public Guid DriverId { get; set; }
    public Guid VehicleId { get; set; }
    public string Route { get; set; } = "";
    public string status { get; set; } = "";
}

public class Trip
{
    public Guid Id { get; set; }
    public Guid DriverId { get; set; }
    public Guid VehicleId { get; set; }
    public string Route { get; set; } = "";
    public string Status { get; set; } = "";
}

public class TripReadModel
{
    public Guid Id { get; set; }
    public Guid DriverId { get; set; }
    public Guid VehicleId { get; set; }
    public string Route { get; set; } = "";
    public string Status { get; set; } = "";
}
public class TripUpdateModel
{
    public string? Route { get; set; }
   

    public string Status { get; set; } = "";
}

public class TripWriteDb : DbContext
{
    public TripWriteDb(DbContextOptions<TripWriteDb> options) : base(options) { }
    public DbSet<Trip> Trips => Set<Trip>();
}

