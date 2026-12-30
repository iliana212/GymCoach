using GymCoach.Application;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using System.Globalization;
using System.Threading.RateLimiting;

namespace GymCoach.API
{
	internal static class ApiRateLimiting
	{
		// Policy for the endpoints that call the language model (they are slow and use the quota of the AI provider)
		public const string Ai = "ai";

		public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration config)
		{
			var general = config.GetValue("RateLimiting:RequestsPerMinute", 120);
			var ai = config.GetValue("RateLimiting:AiRequestsPerMinute", 10);

			return services.AddRateLimiter(o =>
			{
				o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

				o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
					RateLimitPartition.GetFixedWindowLimiter(KeyOf(ctx), _ => PerMinute(general)));

				o.AddPolicy(Ai, ctx =>
					RateLimitPartition.GetFixedWindowLimiter(KeyOf(ctx), _ => PerMinute(ai)));

				o.OnRejected = async (context, ct) =>
				{
					var http = context.HttpContext;

					if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
						http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

					var localizer = http.RequestServices.GetRequiredService<IStringLocalizer<ApiMessages>>();

					await http.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
					{
						HttpContext = http,
						ProblemDetails =
						{
							Status = StatusCodes.Status429TooManyRequests,
							Detail = localizer["rate_limited"].Value,
							Extensions = { ["code"] = "rate_limited" }
						}
					});
				};
			});
		}

		// One counter per person (the "sub" of the token); anonymous requests share the counter of their IP address
		private static string KeyOf(HttpContext ctx) =>
			UserClaims.GetUserId(ctx.User)?.ToString() ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous";

		private static FixedWindowRateLimiterOptions PerMinute(int permits) =>
			new() { PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 };
	}
}
