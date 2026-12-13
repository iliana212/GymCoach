using GymCoach.Domain.Sessions;

namespace GymCoach.Application.Sessions
{
	public sealed record LogSessionRequest(DateTimeOffset? PerformedAt, Guid? RoutineId, int? DayNumber,
	string? Notes, IReadOnlyList<LoggedSet> Sets);

	public sealed record StoredSession(Guid Id, WorkoutSession Session);

	public sealed record ExerciseHistoryEntry(Guid SessionId, DateTimeOffset PerformedAt, int SetNumber,
		int? Reps, int? DurationSeconds, decimal? WeightKg);

	public interface ISessionRepository
	{
		Task<StoredSession> AddAsync(WorkoutSession session, CancellationToken ct);
		Task<StoredSession?> GetAsync(Guid id, CancellationToken ct);
		Task<IReadOnlyList<StoredSession>> ListAsync(int take, CancellationToken ct);
		Task<IReadOnlyList<ExerciseHistoryEntry>> GetExerciseHistoryAsync(string slug, int take, CancellationToken ct);
	}
}
