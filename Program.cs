using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using TaskManagerApi.Contracts;
using TaskManagerApi.Data;
using TaskManagerApi.Services;

// bootstrap file into os env variables
if (File.Exists(".env"))
{
    DotNetEnv.Env.Load();
}

// Build IConfiguration pipeline
IConfiguration config = new ConfigurationBuilder()
    .AddEnvironmentVariables()
    .Build();

var builder = WebApplication.CreateBuilder(args);

// Read mocked variables, shows production style setup
string environment =  config["ASPNETCORE_ENVIRONMENT"] ?? "Production";
bool isDashboardEnabled = config.GetValue<bool>("ENABLE_NEW_DASHBOARD");

Console.WriteLine($"Current Env: {environment}");
Console.WriteLine($"Dashboard Enabled: {isDashboardEnabled}");

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Register services
builder.Services.AddScoped<ITokenService, TokenService>();

// Configure In-Memory DB for easy testing and development
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("TaskManagerDb"));

// load file 
DotNetEnv.Env.Load();

// fetch secret from env variables
var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER");
var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE");

if (string.IsNullOrEmpty(jwtSecret))
{
    throw new InvalidOperationException("JWT_SECRET environment variable is not set in env file");
}

var key = Encoding.ASCII.GetBytes(jwtSecret);

// configure authentication
builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            RoleClaimType = "role"
        });


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    
    // Maps interactive UI Scalar at /scalar/v1
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();



app.Run();