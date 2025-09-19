using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.EntityFrameworkCore;
using Serilog;


var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, lc) => lc.WriteTo.Console());

builder.Services.AddDbContext<DriverDbContext>(opt =>
    opt.UseSqlServer("Server=LAPTOP-PL9LR717\\MSSQLSERVER01;Database=DriverDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True"));

//builder.Configuration.GetConnectionString("Driver")));

//builder.Services.AddControllers();

// Register Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();




//builder.Services.AddDbContext<DriverDbContext>(opt =>
//    opt.UseSqlServer("Server=LAPTOP-PL9LR717\\MSSQLSERVER01;Database=DriverDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;"));

  
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/drivers", async (DriverDbContext db) => await db.Drivers.ToListAsync());
app.MapPost("/drivers", async (Driver driver, DriverDbContext db) =>
{
    db.Drivers.Add(driver);
    await db.SaveChangesAsync();
    return Results.Created($"/drivers/{driver.Id}", driver);
});

app.Run();

public class Driver
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string LicenseNumber { get; set; } = "";
}

public class DriverDbContext : DbContext
{
    public DriverDbContext(DbContextOptions<DriverDbContext> options) : base(options) { }
    public DbSet<Driver> Drivers => Set<Driver>();
}
