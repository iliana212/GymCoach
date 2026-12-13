using GymCoach.Application.Exercises;
using GymCoach.Application.Sessions;

namespace GymCoach.API.Endpoints
{
	public static class ExercisesEndpoints
	{
		public static void MapExercisesEndpoints(this WebApplication app)
		{
			app.MapGet("/api/exercises/search", async (string? query, string? equipment, string? difficulty,
				string? muscleGroup, int? limit, SearchExercisesUseCase useCase, CancellationToken ct) =>
				Results.Ok(await useCase.ExecuteAsync(new(query, equipment, difficulty, muscleGroup, limit ?? 20), ct)));

			app.MapGet("/api/exercises/{idOrSlug}", async (string idOrSlug, IExerciseCatalog catalog, CancellationToken ct) =>
				await catalog.GetAsync(idOrSlug, ct) is { } exercise ? Results.Ok(exercise) : Results.NotFound());

			app.MapGet("/api/exercises/history/{slug}", async (string slug, int? take, ISessionRepository repo, CancellationToken ct) =>
				Results.Ok(await repo.GetExerciseHistoryAsync(slug, Math.Clamp(take ?? 20, 1, 100), ct)));
		}
	}
}
