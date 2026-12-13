using GymCoach.Domain.Routines;

namespace GymCoach.Application.Routines
{
	public sealed record GenerateRoutineRequest(TrainingGoal Goal, int DaysPerWeek, string Level,
		IReadOnlyList<string> Equipment, string Language = "English");

	// Lo que el modelo devuelve; nunca se usa directo
	internal sealed record RoutineDraft(string? Name, List<DayDraft>? Days);
	internal sealed record DayDraft(string? Name, List<ExerciseDraft>? Exercises);
	internal sealed record ExerciseDraft(string? Slug, int Sets, int? RepsMin, int? RepsMax, int? DurationSeconds, int RestSeconds);
}
