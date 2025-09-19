using Microsoft.EntityFrameworkCore;
using Serilog;
using Dapper;

using Microsoft.EntityFrameworkCore.SqlServer;
using Microsoft.Data.SqlClient;
using System.Data;
using Grpc.Net.Client;

using SmartFleet.Telemetry;
using SmartFleet.Telemetry.Services;
//doubt

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, lc) => lc.WriteTo.Console());
builder.Services.AddDbContext<TripWriteDb>(opt =>
    opt.UseSqlServer(builder.Configuration.
    GetConnectionString("WriteConnection") ?? "Server=LAPTOP-PL9LR717\\MSSQLSERVER01;Database=TripWriteDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"));

builder.Services.AddSingleton<Func<string, IDbConnection>>(sp =>
    connStr => new SqlConnection(connStr));

//adde by bv
//builder.Services.AddSingleton(sp =>
//{
//    // gRPC channel pointing to SmartFleet.Telemetry service
//    var channel = GrpcChannel.ForAddress("https://localhost:5001");
//    return new TelemetryServiceImpl.TelemetryServiceClient(channel);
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

    // Also write a read-model projection into a read database (simplified)
    var readConn = builder.Configuration.
    GetConnectionString("ReadConnection") ?? "Server=LAPTOP-PL9LR717\\MSSQLSERVER01;Database=TripReadDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";
    //var readConn = builder.Configuration.GetConnectionString("ReadConnection") ?? "Server=localhost;Database=TripReadDb;User Id=sa;Password=Your_password123;TrustServerCertificate=True;";
    //  using var conn = new NpgsqlConnection(readConn);
    using var conn = new SqlConnection (readConn);//added by bv
    await conn.ExecuteAsync("INSERT INTO trip_read (id, driverid, vehicleid, route, status) VALUES (@Id, @DriverId, @VehicleId, @Route, @Status)",
        new { trip.Id, trip.DriverId, trip.VehicleId, trip.Route, trip.Status });

    return Results.Created($"/trips/{trip.Id}", trip);
});

// Read model - optimized queries
app.MapGet("/trips", async (string? status, Func<string, IDbConnection> connFactory) =>
{
    var readConn = builder.Configuration.
    GetConnectionString("ReadConnection") ?? "Server=LAPTOP-PL9LR717\\MSSQLSERVER01;Database=TripReadDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";
    using var conn = connFactory(readConn);
    var sql = "SELECT id, driverid as DriverId, vehicleid as VehicleId, route, status FROM trip_read";
    if (!string.IsNullOrEmpty(status)) sql += " WHERE status = @status";
    var res = await conn.QueryAsync<TripReadModel>(sql, new { status });
    return Results.Ok(res);
});

app.Run();

public class TripCreateModel
{
    public Guid DriverId { get; set; }
    public Guid VehicleId { get; set; }
    public string Route { get; set; } = "";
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

public class TripWriteDb : DbContext
{
    public TripWriteDb(DbContextOptions<TripWriteDb> options) : base(options) { }
    public DbSet<Trip> Trips => Set<Trip>();
}
