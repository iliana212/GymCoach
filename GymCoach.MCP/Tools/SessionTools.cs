using GymCoach.Application.Sessions;
using GymCoach.Domain.Sessions;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace GymCoach.Mcp.Tools
{
	public sealed record SetInput(
		[property: Description("Exact exercise slug, for example 'goblet-squat-dumbbell'")] string ExerciseSlug,
		[property: Description("Set number within that exercise, starting at 1")] int SetNumber,
		[property: Description("Repetitions. Send either reps or durationSeconds, never both")] int? Reps = null,
		[property: Description("Duration in seconds, for timed exercises such as planks")] int? DurationSeconds = null,
		[property: Description("Weight in kilograms. Omit for bodyweight")] decimal? WeightKg = null);

	[McpServerToolType]
	public sealed class SessionTools(
		LogSessionUseCase logSession,
		GetLastExercisePerformanceUseCase lastPerformance,
		ISessionRepository sessions)
	{
		[McpServerTool(Name = "log_session", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
		[Description("Saves a workout session that the user actually performed. Do not guess reps or weights: ask the user. Calling it twice saves two sessions.")]
		public Task<StoredSession> LogSession(
			[Description("All the sets performed, one item per set")] IReadOnlyList<SetInput> sets,
			[Description("Routine id, if the session followed a saved routine")] Guid? routineId = null,
			[Description("Day of the routine (1 = first day). Requires routineId")] int? dayNumber = null,
			[Description("Free notes, up to 500 characters")] string? notes = null,
			[Description("ISO 8601 date and time with offset. Omit if the session was just now")] DateTimeOffset? performedAt = null,
			CancellationToken ct = default) =>
			ToolErrors.RunAsync(() => logSession.ExecuteAsync(
				new(performedAt, routineId, dayNumber, notes,
					sets.Select(s => new LoggedSet(s.ExerciseSlug, s.SetNumber, s.Reps, s.DurationSeconds, s.WeightKg)).ToList()),
				ct));

		[McpServerTool(Name = "get_exercise_history", ReadOnly = true, OpenWorld = false)]
		[Description("Returns the logged sets of one exercise, newest first. Use it to see progress over time.")]
		public Task<IReadOnlyList<ExerciseHistoryEntry>> GetExerciseHistory(
			[Description("Exact exercise slug")] string slug,
			[Description("Maximum number of sets to return (1-100)")] int take = 20,
			CancellationToken ct = default) =>
			sessions.GetExerciseHistoryAsync(slug, Math.Clamp(take, 1, 100), ct);

		[McpServerTool(Name = "get_last_exercise_performance", ReadOnly = true, OpenWorld = false)]
		[Description("Answers 'what did I do last time?': all the sets of the most recent session that included the exercise.")]
		public async Task<object> GetLastExercisePerformance(
			[Description("Exact exercise slug")] string slug,
			CancellationToken ct = default) =>
			await lastPerformance.ExecuteAsync(slug, ct) is { } last
				? last
				: $"There are no logged sets for '{slug}'.";
	}
}
