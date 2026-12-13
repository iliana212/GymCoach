namespace GymCoach.Domain.Routines
{
	public enum TrainingGoal { Strength, Hypertrophy, FatLoss, GeneralFitness }

	public sealed record RoutineExercise(string Slug, string Name, int Sets, int? RepsMin, int? RepsMax, int RestSeconds, int? DurationSeconds = null);
	public sealed record RoutineDay(string Name, IReadOnlyList<RoutineExercise> Exercises);
	public sealed record Routine(string Name, IReadOnlyList<RoutineDay> Days);
}
