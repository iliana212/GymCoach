using GymCoach.Application;
using GymCoach.Application.Routines;
using GymCoach.Domain.Routines;
using System.Globalization;

namespace GymCoach.API.Endpoints
{
	public static class RoutinesEndpoints
	{
		public static void MapRoutinesEndpoints(this WebApplication app)
		{
			app.MapPost("/api/routines/generate", async (GenerateRoutineBody body, CreateRoutineUseCase useCase, CancellationToken ct) =>
				Results.Ok(await useCase.ExecuteAsync(
					new(body.Goal, body.DaysPerWeek, body.Level, body.Equipment ?? [], CurrentLanguage()), ct)))
				.RequireRateLimiting(ApiRateLimiting.Ai);

			app.MapGet("/api/routines", async (IRoutineRepository repo, CancellationToken ct) =>
				Results.Ok(await repo.ListAsync(ct)));

			app.MapGet("/api/routines/{id:guid}", async (Guid id, IRoutineRepository repo, CancellationToken ct) =>
				Results.Ok(await repo.GetAsync(id, ct) ?? throw new RoutineNotFoundException(id)));
		}

		private static string CurrentLanguage()
		{
			return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? "Spanish" : "English";
		}

		record GenerateRoutineBody(TrainingGoal Goal, int DaysPerWeek, string Level, string[]? Equipment);
	}
}
