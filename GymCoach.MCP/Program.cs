using GymCoach.Application;
using GymCoach.Infrastructure;
using GymCoach.MCP;
using GymCoach.MCP.Tools;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using ModelContextProtocol.AspNetCore.Authentication;
using ModelContextProtocol.Protocol;

// Two transports, same tools:
//   (default)  Streamable HTTP on /mcp   -> docker compose, VS Code, MCP Inspector. Requires a Keycloak token.
//   --stdio    standard input/output     -> clients that launch the server as a process. The user is GymCoach:UserId.
if (args.Contains("--stdio"))
{
	var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
	{
		Args = args.Where(a => a != "--stdio").ToArray(),
		ContentRootPath = AppContext.BaseDirectory // the client decides the working directory
	});

	// stdout is reserved for protocol messages: every log goes to stderr
	builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

	if (!Guid.TryParse(builder.Configuration["GymCoach:UserId"], out var userId) || userId == Guid.Empty)
		throw new InvalidOperationException(
			"Set GymCoach__UserId to the id of your Keycloak user (Keycloak admin console > Users > ID).");

	builder.Services.AddSingleton<ICurrentUser>(new ConfiguredCurrentUser(userId));

	AddGymCoachMcp(builder.Services, builder.Configuration).WithStdioServerTransport();

	await builder.Build().RunAsync();
}
else
{
	var builder = WebApplication.CreateBuilder(new WebApplicationOptions
	{
		Args = args,
		ContentRootPath = AppContext.BaseDirectory
	});

	var authority = builder.Configuration["Authentication:Authority"]
		?? throw new InvalidOperationException("Set Authentication:Authority (the URL of the Keycloak realm).");
	var audience = builder.Configuration["Authentication:Audience"] ?? "gymcoach-api";
	// URL of Keycloak as the MCP client sees it (inside Docker, Authority is the internal one)
	var issuer = builder.Configuration["Authentication:Issuer"] ?? authority;
	var requireHttps = builder.Configuration.GetValue("Authentication:RequireHttpsMetadata",
	authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase));   // an http authority (local Keycloak) is accepted as is

	builder.Services.AddAuthentication(o =>
	{
		o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
		o.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
	})
	.AddJwtBearer(o =>
	{
		o.MapInboundClaims = false;
		o.Authority = authority;
		o.Audience = audience;
		o.RequireHttpsMetadata = requireHttps;
		o.TokenValidationParameters.NameClaimType = "preferred_username";
	})
	.AddMcp(o =>
	{
		// Tells MCP clients which authorization server to use (/.well-known/oauth-protected-resource)
		o.ResourceMetadata = new()
		{
			AuthorizationServers = { issuer },
			ScopesSupported = ["openid"]
		};
	});

	builder.Services.AddAuthorization();
	builder.Services.AddHealthChecks();
	builder.Services.AddHttpContextAccessor();
	builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

	AddGymCoachMcp(builder.Services, builder.Configuration).WithHttpTransport();

	var app = builder.Build();

	app.UseAuthentication();
	app.UseAuthorization();
	app.MapHealthChecks("/health");
	app.MapMcp("/mcp").RequireAuthorization();

	await app.RunAsync();
}

static IMcpServerBuilder AddGymCoachMcp(IServiceCollection services, IConfiguration config)
{
	services.AddApplicationServices();
	services.AddInfrastructure(config);

	return services
		.AddMcpServer(o =>
		{
			o.ServerInfo = new Implementation { Name = "gymcoach", Version = "1.0.0" };
			o.ServerInstructions =
				"Workout routines and training log of the signed-in user. Use exact exercise slugs returned by " +
				"get_routine or search_exercises; never invent them. Dates are in UTC.";
		})
		.WithTools<RoutineTools>()
		.WithTools<SessionTools>()
		.WithTools<ExerciseTools>();
}
