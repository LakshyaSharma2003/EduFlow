using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
//  EduFlow API Gateway (Ocelot)
// =============================================================================
//  Single entry point for the frontend. Reads route config from ocelot.json,
//  forwards requests to the appropriate downstream service on its real port.
//
//  Routes are defined in ocelot.json. This file only wires up the cross-cutting
//  concerns: loading the config, JWT validation, CORS, and the Ocelot pipeline.
// =============================================================================

// --- 1. Load ocelot.json into configuration ---
//  Required as a separate AddJsonFile call — Ocelot does NOT auto-discover this.
//  The file must also be set to "Copy to Output Directory: Copy if newer" in
//  Solution Explorer, otherwise it won't be present at runtime.
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// --- 2. JWT authentication ---
//  Validates incoming JWTs at the gateway using the same signing key as every
//  downstream service. Routes in ocelot.json with AuthenticationOptions require
//  a valid Bearer token; routes without it (e.g. /auth/login, /auth/register)
//  remain public.
//
//  SecretKey here MUST match JwtSettings:SecretKey in every other service's
//  appsettings.json, or tokens issued by M1 won't validate at the gateway.
var jwt = builder.Configuration.GetSection("JwtSettings");
var key = Encoding.UTF8.GetBytes(jwt["SecretKey"]!);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer("Bearer", options =>
    {
        options.RequireHttpsMetadata = false;   // dev only
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ClockSkew = TimeSpan.Zero
        };
    });

// --- 3. CORS — one policy at the edge ---
//  Frontend talks only to the gateway, so CORS lives here, not on every service.
//  Adjust origins when deploying or when running the Angular dev server on a
//  different port.
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins("http://localhost:4200")   // Angular dev server default
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// --- 4. Ocelot ---
builder.Services.AddOcelot(builder.Configuration);

var app = builder.Build();

// --- 5. Pipeline ---
//  Ocelot is TERMINAL middleware — once a request reaches it, Ocelot either
//  routes it to a downstream service or returns 404. Nothing after UseOcelot()
//  runs for matched routes.
app.UseCors("Frontend");
app.UseAuthentication();

await app.UseOcelot();

app.Run();
