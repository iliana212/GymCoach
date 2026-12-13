namespace GymCoach.Application.Exercises
{
	public sealed record ExerciseSummary(string Id, string? Slug, string Name, string? Equipment,
		string? Difficulty, IReadOnlyList<string> PrimaryGroups);

	public sealed record ExerciseDetail(string Id, string? Slug, string Name, string? Equipment,
		string? Difficulty, IReadOnlyList<string> PrimaryGroups, IReadOnlyList<string> SecondaryGroups,
		IReadOnlyList<string> Instructions, IReadOnlyList<string> Tips,
		IReadOnlyList<ExerciseSummary> Alternatives, IReadOnlyList<ExerciseSummary> Easier,
		IReadOnlyList<ExerciseSummary> Harder);

	public sealed record ExerciseSearchCriteria(string? Query, string? Equipment,
		string? Difficulty, string? MuscleGroup, int Limit = 20);

	public sealed record SearchResult(int Total, IReadOnlyList<ExerciseSummary> Items);
}
