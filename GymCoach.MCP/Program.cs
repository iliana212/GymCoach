using GymCoach.Application;
using GymCoach.Infrastructure;
using GymCoach.Mcp.Tools;
using ModelContextProtocol.Protocol;

// Two transports, same tools:
//   (default)  Streamable HTTP on /mcp   -> docker compose, VS Code, MCP Inspector
//   --stdio    standard input/output     -> clients that launch the server as a process
if (args.Contains("--stdio"))
{
	var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
	{
		Args = args.Where(a => a != "--stdio").ToArray(),
		ContentRootPath = AppContext.BaseDirectory // the client decides the working directory
	});

	// stdout is reserved for protocol messages: every log goes to stderr
	builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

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

	AddGymCoachMcp(builder.Services, builder.Configuration).WithHttpTransport();

	var app = builder.Build();
	app.MapMcp("/mcp");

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
				"Workout routines and training log of the user. Use exact exercise slugs returned by " +
				"get_routine or search_exercises; never invent them. Dates are in UTC.";
		})
		.WithTools<RoutineTools>()
		.WithTools<SessionTools>()
		.WithTools<ExerciseTools>();
}
