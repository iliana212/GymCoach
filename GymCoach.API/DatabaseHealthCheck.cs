using GymCoach.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GymCoach.API
{
	internal sealed class DatabaseHealthCheck(GymCoachDbContext db) : IHealthCheck
	{
		public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default) =>
			await db.Database.CanConnectAsync(ct)
				? HealthCheckResult.Healthy()
				: HealthCheckResult.Unhealthy("PostgreSQL is not reachable.");
	}
}
