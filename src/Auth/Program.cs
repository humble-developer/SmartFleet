using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// JWT secret
var jwtSecret = builder.Configuration["JWT_SECRET"] ?? "SuperSecretKey12345";

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SmartFleet Auth API", Version = "v1" });

    // Add JWT security for Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer {token}'"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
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
            new string[]{}
        }
    });
});

// JWT auth validation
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
builder.Services.AddAuthorization();
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SmartFleet Auth API v1");
    c.RoutePrefix = string.Empty; // Swagger UI at root
});

app.UseAuthentication();
app.UseAuthorization();


// ----------------------
// TOKEN ENDPOINT
// ----------------------
app.MapPost("/token", (LoginRequest login) =>
{
    // Fake user check (replace with DB check later)
    if (login.Username == "admin" && login.Password == "1234")
    {
        return Results.Ok(new { token = GenerateJwtToken(login.Username, "Admin", jwtSecret) });
    }
    else if (login.Username == "dispatcher" && login.Password == "1234")
    {
        return Results.Ok(new { token = GenerateJwtToken(login.Username, "Dispatcher", jwtSecret) });
    }
    else if (login.Username == "driver" && login.Password == "1234")
    {
        return Results.Ok(new { token = GenerateJwtToken(login.Username, "Driver", jwtSecret) });
    }

    return Results.Unauthorized();
});

app.Run();


// ----------------------
// Helper Methods
// ----------------------
string GenerateJwtToken(string username, string role, string secret)
{
    var claims = new List<Claim>
    {
        new Claim(JwtRegisteredClaimNames.Sub, username),
        new Claim("role", role)   //  IMPORTANT
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        claims: claims,
        expires: DateTime.UtcNow.AddHours(24),
        signingCredentials: creds
    );

    return new JwtSecurityTokenHandler().WriteToken(token);
}


// ----------------------
// DTOs
// ----------------------
public record LoginRequest(string Username, string Password);
