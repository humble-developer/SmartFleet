using Microsoft.EntityFrameworkCore;
using Serilog;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models; // needed for Swagger security
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, lc) => lc.WriteTo.Console());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<VehicleDbContext>(opt =>
    opt.UseSqlServer(connectionString));

builder.Services.AddEndpointsApiExplorer();

//  Add Swagger + JWT config
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SmartFleet Vehicle API",
        Version = "v1"
    });

    // JWT security definition
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter 'Bearer {your JWT token}'",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };

    c.AddSecurityDefinition("Bearer", securityScheme);

    var securityRequirement = new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    };

    c.AddSecurityRequirement(securityRequirement);
});

//  JWT secret
var jwtSecret =
    builder.Configuration["JWT_SECRET"] ?? "FallbackSecret";

//Environment.GetEnvironmentVariable("JWT_SECRET") ?? "FallbackSecret";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            RoleClaimType = "role" //  important
        };
    });

//  Authorization policies
builder.Services.AddAuthorization(options =>
{
   // options.AddPolicy("AdminOnly", policy => policy.RequireClaim("role", "Admin", "admin"));
    options.AddPolicy("AdminOnly", policy =>
    policy.RequireClaim("role", new[] { "Admin", "admin" }));
    options.AddPolicy("AdminOrDispatcher", policy => policy.RequireClaim("role", "Admin", "Dispatcher", "admin"));
    options.AddPolicy("DriverOnly", policy => policy.RequireClaim("role", "Driver", "admin"));
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SmartFleet Vehicle API v1");
    c.RoutePrefix = string.Empty; // Swagger UI at root "/"
});

app.UseAuthentication();
app.UseAuthorization();

// Protected endpoints
app.MapGet("/vehicles", async (VehicleDbContext db) =>
{
    return await db.Vehicles.ToListAsync();
}).RequireAuthorization();
//RequireAuthorization("AdminOnly");

app.MapPost("/vehicles", async (Vehicle vehicle, VehicleDbContext db, HttpRequest req) =>
{
    var id = req.Headers["Idempotency-Key"].FirstOrDefault();
    if (!string.IsNullOrEmpty(id) && !SmartFleet.Common.IdempotencyStore.TryAdd(id, TimeSpan.FromMinutes(5)))
        return Results.Conflict("Duplicate request.");

    db.Vehicles.Add(vehicle);
    await db.SaveChangesAsync();
    return Results.Created($"/vehicles/{vehicle.Id}", vehicle);
}).
//RequireAuthorization();
RequireAuthorization();

app.Run();

// --- Models ---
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