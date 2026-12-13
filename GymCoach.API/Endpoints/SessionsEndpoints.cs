using GymCoach.Application;
using GymCoach.Application.Sessions;
using GymCoach.Domain.Sessions;

namespace GymCoach.API.Endpoints
{
	public static class SessionsEndpoints
	{
		public static void MapSessionsEndpoints(this WebApplication app)
		{
			app.MapPost("/api/sessions", async (LogSessionBody body, LogSessionUseCase useCase, CancellationToken ct) =>
			{
				var stored = await useCase.ExecuteAsync(
					new(body.PerformedAt, body.RoutineId, body.DayNumber, body.Notes, body.Sets ?? []), ct);
				return Results.Created($"/api/sessions/{stored.Id}", stored);
			});

			app.MapGet("/api/sessions", async (int? take, ISessionRepository repo, CancellationToken ct) =>
				Results.Ok(await repo.ListAsync(Math.Clamp(take ?? 20, 1, 100), ct)));

			app.MapGet("/api/sessions/{id:guid}", async (Guid id, ISessionRepository repo, CancellationToken ct) =>
				Results.Ok(await repo.GetAsync(id, ct) ?? throw new SessionNotFoundException(id)));
		}

		record LogSessionBody(DateTimeOffset? PerformedAt, Guid? RoutineId, int? DayNumber, string? Notes, List<LoggedSet>? Sets);
	}
}
