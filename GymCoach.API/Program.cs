using GymCoach.API;
using GymCoach.API.Endpoints;
using GymCoach.Application;
using GymCoach.Infrastructure;
using GymCoach.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.ConfigureHttpJsonOptions(o =>
	o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddOpenApi();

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

app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
	app.MapScalarApiReference(options =>
	{
		options.WithTitle("GymCoach API").WithTheme(ScalarTheme.Elysiajs);
	});
}

if (app.Environment.IsDevelopment())
{
	using var scope = app.Services.CreateScope();
	scope.ServiceProvider.GetRequiredService<GymCoachDbContext>().Database.Migrate();
}

app.MapExercisesEndpoints();
app.MapRoutinesEndpoints();
app.MapCoachEndpoints();
app.MapSessionsEndpoints();

app.Run();
