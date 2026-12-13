namespace GymCoach.Domain.Sessions
{
	// Cada serie tiene repeticiones o duración. WeightKg es opcional (peso corporal).
	public sealed record LoggedSet(string ExerciseSlug, int SetNumber, int? Reps, int? DurationSeconds, decimal? WeightKg);

	public sealed record WorkoutSession(DateTimeOffset PerformedAt, Guid? RoutineId, int? DayNumber, string? Notes, IReadOnlyList<LoggedSet> Sets);
}
