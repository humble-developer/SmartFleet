using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc.WriteTo.Console());

var configuration = builder.Configuration;
// Get the JWT secret from environment or a fallback
var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET") ?? "FallbackSecret";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(jwtSecret)//added by bv
)
            
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication(); 
app.UseAuthorization();
app.MapGet("/", () => "Welcome to the SmartFleet API!");
// Login endpoint: Authenticates a user and issues a JWT
app.MapPost("/token", (UserLogin login) =>
{
    // NOTE: This is a demo. In a real app, validate credentials against a database.
    if (login.Username == "admin" && login.Password == "password")
    {
        var claims = new[]
        {
            new Claim("role", "Admin"),
            new Claim("sub", login.Username)
        };
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

var token = new JwtSecurityToken(
    claims: claims,
    expires: DateTime.UtcNow.AddHours(8),
    signingCredentials: creds
);

var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
return Results.Ok(new { token = tokenString });
    }
    return Results.Unauthorized();
}).AllowAnonymous();

app.Run();

record UserLogin(string Username, string Password);
