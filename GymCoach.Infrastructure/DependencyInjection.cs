using GymCoach.Application.Exercises;
using GymCoach.Application.Routines;
using GymCoach.Application.Sessions;
using GymCoach.Infrastructure.AI;
using GymCoach.Infrastructure.GymFit;
using GymCoach.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OpenAI;
using System.ClientModel;

namespace GymCoach.Infrastructure
{
	public static class DependencyInjection
	{
		public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
		{
			services.Configure<GymFitOptions>(config.GetSection("GymFit"));

			// Without a Redis connection string the cache works in memory only
			var redis = config.GetConnectionString("Redis");
			if (!string.IsNullOrWhiteSpace(redis))
			{
				services.AddStackExchangeRedisCache(o =>
				{
					o.Configuration = redis;
					o.InstanceName = "gymcoach:";
				});
			}
			services.AddHybridCache();
			
			services.AddHttpClient<IExerciseCatalog, GymFitExerciseCatalog>((sp, http) =>
			{
				var o = sp.GetRequiredService<IOptions<GymFitOptions>>().Value;
				http.BaseAddress = new Uri(o.BaseUrl);
				http.DefaultRequestHeaders.Add("X-API-Key", o.ApiKey);
			});


			services.AddDbContext<GymCoachDbContext>(o => o.UseNpgsql(config.GetConnectionString("Postgres")));
			services.AddScoped<IRoutineRepository, RoutineRepository>();
			services.AddScoped<ISessionRepository, SessionRepository>();


			services.Configure<OllamaOptions>(config.GetSection("Ollama"));

			services.AddSingleton<IChatClient>(sp =>
			{
				var provider = config["Ai:Provider"] ?? "Groq";
				IChatClient inner = provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase)
					? CreateOllama(sp.GetRequiredService<IOptions<OllamaOptions>>().Value)
					: CreateOpenAiCompatible(config.GetSection(provider));

				return inner.AsBuilder().UseFunctionInvocation().Build();
			});

			return services;
		}

		static IChatClient CreateOllama(OllamaOptions o)
		{
			var http = new HttpClient { BaseAddress = new Uri(o.Endpoint), Timeout = TimeSpan.FromMinutes(5) };
			return new OllamaApiClient(http, o.Model);
		}

		static IChatClient CreateOpenAiCompatible(IConfigurationSection section)
		{
			var client = new OpenAIClient(new ApiKeyCredential(section["ApiKey"]!),
				new OpenAIClientOptions { Endpoint = new Uri(section["Endpoint"]!) });

			return client.GetChatClient(section["Model"]!).AsIChatClient();
		}
	}
}
