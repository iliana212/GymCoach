namespace GymCoach.Application.Sessions
{
	public sealed record LastExercisePerformance(Guid SessionId, DateTimeOffset PerformedAt,
		IReadOnlyList<ExerciseHistoryEntry> Sets);

	public sealed class GetLastExercisePerformanceUseCase(ISessionRepository sessions)
	{
		// A session holds at most 100 sets, so this always covers the latest one completely
		private const int MaxSetsPerSession = 100;

		public async Task<LastExercisePerformance?> ExecuteAsync(string slug, CancellationToken ct)
		{
			// Newest first
			var history = await sessions.GetExerciseHistoryAsync(slug, MaxSetsPerSession, ct);
			if (history.Count == 0) return null;

			var latest = history[0];
			var sets = history.Where(e => e.SessionId == latest.SessionId).OrderBy(e => e.SetNumber).ToList();

			return new LastExercisePerformance(latest.SessionId, latest.PerformedAt, sets);
		}
	}
}
