//using Microsoft.EntityFrameworkCore;
//using Serilog;
////added for auth
//using Microsoft.AspNetCore.Authentication.JwtBearer;
//using Microsoft.IdentityModel.Tokens;
//using System.Text;
////

//var builder = WebApplication.CreateBuilder(args);
//builder.Host.UseSerilog((ctx, lc) => lc.WriteTo.Console());
//builder.Services.AddDbContext<VehicleDbContext>(opt =>
//    opt.UseSqlServer(
//    "Server=LAPTOP-PL9LR717\\MSSQLSERVER01;Database=SmartFleetDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"));

//builder.Services.AddEndpointsApiExplorer();

//builder.Services.AddAuthorization();
//builder.Services.AddSwaggerGen();

//var jwtSecret = builder.Configuration["JWT_SECRET"] ?? "FallbackSecret";

//builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
//    .AddJwtBearer(options =>
//    {
//        options.TokenValidationParameters = new TokenValidationParameters
//        {
//            ValidateIssuer = false,
//            ValidateAudience = false,
//            ValidateIssuerSigningKey = true,
//            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
//        };
//    });

//builder.Services.AddAuthorization();
//var app = builder.Build();

//app.UseSwagger();
//app.UseSwaggerUI();
//app.UseAuthentication();
//app.UseAuthorization();
//app.MapGet("/vehicles", async (VehicleDbContext db) =>
//{
//    return await db.Vehicles.ToListAsync();
//}).RequireAuthorization();

//app.MapPost("/vehicles", async (Vehicle vehicle, VehicleDbContext db, HttpRequest req) =>
//{
//    // idempotency header support
//    var id = req.Headers["Idempotency-Key"].FirstOrDefault();
//    if (!string.IsNullOrEmpty(id) && !SmartFleet.Common.IdempotencyStore.TryAdd(id, TimeSpan.FromMinutes(5)))
//        return Results.Conflict("Duplicate request.");

//    db.Vehicles.Add(vehicle);
//    await db.SaveChangesAsync();
//    return Results.Created($"/vehicles/{vehicle.Id}", vehicle);
//}).RequireAuthorization();

//app.Run();

//public class Vehicle
//{
//    public Guid Id { get; set; } = Guid.NewGuid();
//    public string Registration { get; set; } = "";
//    public string Type { get; set; } = "";
//    public int Capacity { get; set; }
//}

//public class VehicleDbContext : DbContext
//{
//    public VehicleDbContext(DbContextOptions<VehicleDbContext> options) : base(options) { }
//    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
//}

using Microsoft.EntityFrameworkCore;
using Serilog;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, lc) => lc.WriteTo.Console());
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");


builder.Services.AddDbContext<VehicleDbContext>(opt =>
    opt.UseSqlServer(connectionString));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddAuthorization();
builder.Services.AddSwaggerGen();

// Get the JWT secret from configuration. This must be the same as your auth service.
var jwtSecret = builder.Configuration["JWT_SECRET"] ?? "FallbackSecret";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

//builder.Services.AddAuthorization();
builder.Services.AddAuthorization(options =>
{
    // Admins can perform any action
    options.AddPolicy("AdminOnly", policy => policy.RequireClaim("role", "Admin"));

    // Dispatchers can read vehicles
    options.AddPolicy("AdminOrDispatcher", policy => policy.RequireClaim("role", "Admin", "Dispatcher"));

    // Drivers can do a specific action, e.g., update their own vehicle status
    options.AddPolicy("DriverOnly", policy => policy.RequireClaim("role", "Driver"));
});
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();


//app.MapGet("/", () => "Welcome to the Vehicle Microservice!");

app.MapGet("/vehicles", async (VehicleDbContext db) =>
{
    return await db.Vehicles.ToListAsync();
});
    //.RequireAuthorization();

app.MapPost("/vehicles", async (Vehicle vehicle, VehicleDbContext db, HttpRequest req) =>
{
    // Idempotency header support can be added for robustness
    var id = req.Headers["Idempotency-Key"].FirstOrDefault();
    if (!string.IsNullOrEmpty(id) && !SmartFleet.Common.IdempotencyStore.TryAdd(id, TimeSpan.FromMinutes(5)))
        return Results.Conflict("Duplicate request.");

    db.Vehicles.Add(vehicle);
    await db.SaveChangesAsync();
    return Results.Created($"/vehicles/{vehicle.Id}", vehicle);
});//.RequireAuthorization();

app.Run();

public class Vehicle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Registration { get; set; } = "";
    public string Type { get; set; } = "";
    public int Capacity { get; set; }
}

public class VehicleDbContext : DbContext
{
    public VehicleDbContext(DbContextOptions<VehicleDbContext> options) : base(options) { }
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
}
