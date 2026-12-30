using GymCoach.API;
using GymCoach.API.Endpoints;
using GymCoach.Application;
using GymCoach.Infrastructure;
using GymCoach.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.ConfigureHttpJsonOptions(o =>
	o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

// --- Authentication: Keycloak issues the tokens, the API only validates them ---
var authority = builder.Configuration["Authentication:Authority"]
	?? throw new InvalidOperationException("Set Authentication:Authority (the URL of the Keycloak realm).");
var audience = builder.Configuration["Authentication:Audience"] ?? "gymcoach-api";
var requireHttps = builder.Configuration.GetValue("Authentication:RequireHttpsMetadata",
	authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase));   // an http authority (local Keycloak) is accepted as is

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(o =>
	{
		o.MapInboundClaims = false;   // "sub" stays "sub"
		o.Authority = authority;
		o.Audience = audience;
		o.RequireHttpsMetadata = requireHttps;
		o.TokenValidationParameters.NameClaimType = "preferred_username";
	});

// Everything requires a signed-in user unless an endpoint says otherwise
builder.Services.AddAuthorizationBuilder()
	.SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddOpenApi();

builder.Services.AddHealthChecks()
	.AddCheck<DatabaseHealthCheck>("postgres", tags: ["ready"]);

builder.Services.AddApiRateLimiting(builder.Configuration);

builder.Services.AddLocalization(o => o.ResourcesPath = "Resources");
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseRequestLocalization(o => o
	.SetDefaultCulture("en")
	.AddSupportedCultures("en", "es")
	.AddSupportedUICultures("en", "es"));

app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseRateLimiter();   // after authentication: the counter is per person
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
	app.MapOpenApi().AllowAnonymous();
	app.MapScalarApiReference(options =>
	{
		options.WithTitle("GymCoach API").WithTheme(ScalarTheme.Elysiajs);
	}).AllowAnonymous();
}

// Migrations on startup: on by default in Development; elsewhere only if Database:MigrateOnStartup=true
if (app.Configuration.GetValue("Database:MigrateOnStartup", app.Environment.IsDevelopment()))
{
	using var scope = app.Services.CreateScope();
	scope.ServiceProvider.GetRequiredService<GymCoachDbContext>().Database.Migrate();
}

// /health: the process answers (liveness). /health/ready: it can also reach PostgreSQL (Redis is optional).
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();

app.MapExercisesEndpoints();
app.MapRoutinesEndpoints();
app.MapCoachEndpoints();
app.MapSessionsEndpoints();

app.Run();
