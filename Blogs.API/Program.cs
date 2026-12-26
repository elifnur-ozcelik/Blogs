using System.Text;
using Blogs.APP.Domain;
using CORE.Authentication.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<DbContext, BlogsDb>(
    optionsAction: options => options.UseSqlite(
        builder.Configuration.GetConnectionString(nameof(BlogsDb))));

foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
{
    builder.Services.AddMediatR(
        config => config.RegisterServicesFromAssemblies(assembly));
}


builder.Services.AddScoped<IJwtAuthService, JwtAuthService>();

builder.Configuration["SecurityKey"] =
"blogs_microservices_security_key_2026=";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(config =>
{

config.TokenValidationParameters = new TokenValidationParameters
{

IssuerSigningKey = new SymmetricSecurityKey(
Encoding.UTF8.GetBytes(
builder.Configuration["SecurityKey"] ?? string.Empty)),
ValidIssuer = builder.Configuration["Issuer"],
ValidAudience = builder.Configuration["Audience"],

ValidateIssuer = true,
ValidateAudience = true,
ValidateIssuerSigningKey = true,
ValidateLifetime = true
};
});

builder.Services.AddSwaggerGen(c =>
{

c.SwaggerDoc("v1", new OpenApiInfo
{
Title = "Blogs API",
Version = "v1"
});

c.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme,

new OpenApiSecurityScheme
{
Name = "Authorization",
Type = SecuritySchemeType.ApiKey,
Scheme = JwtBearerDefaults.AuthenticationScheme,
BearerFormat = "JWT",
In = ParameterLocation.Header,
Description = """
JWT Authorization header using the Bearer scheme.
Enter your JWT as: "Bearer jwt"
Example: "Bearer a1b2c3"
"""
});

c.AddSecurityRequirement(new OpenApiSecurityRequirement
{
{
new OpenApiSecurityScheme
{
Reference = new OpenApiReference
{
Type = ReferenceType.SecurityScheme,
Id = JwtBearerDefaults.AuthenticationScheme
}
},
Array.Empty<string>()
}
});
});


// CORS (Cross-Origin Resource Sharing)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(builder => builder
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
