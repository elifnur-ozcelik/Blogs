using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the IoC container.
// Load the Ocelot configuration file, which defines routes and
// downstream services.
builder.Configuration.AddJsonFile("ocelot.json");

// Register Ocelot services into the DI container.
builder.Services.AddOcelot();

// CORS (Cross-Origin Resource Sharing), so that the frontend can send
// requests to the gateway from the browser.
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

// Must be before Ocelot, since Ocelot answers all of the requests.
app.UseCors();

// Enables Ocelot's middleware to intercept and forward incoming
// HTTP requests.
await app.UseOcelot();

app.Run();
