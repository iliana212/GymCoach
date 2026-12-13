using GymCoach.Domain.Exercises;

namespace GymCoach.Application.Exercises;

public sealed class SearchExercisesUseCase(IExerciseCatalog catalog)
{
	public async Task<SearchResult> ExecuteAsync(ExerciseSearchCriteria c, CancellationToken ct)
	{
		var normalized = c with
		{
			Equipment = NormalizeList(c.Equipment, ExerciseFilters.Equipment, "equipment"),
			Difficulty = Normalize(c.Difficulty, ExerciseFilters.Difficulties, "difficulty"),
			MuscleGroup = Normalize(c.MuscleGroup, ExerciseFilters.MuscleGroups, "muscleGroup"),
			Limit = Math.Clamp(c.Limit, 1, 50)
		};
		return await catalog.SearchAsync(normalized, ct);
	}

	private static string? Normalize(string? value, IReadOnlyDictionary<string, string> allowed, string field)
	{
		if (string.IsNullOrWhiteSpace(value)) return null;
		if (ExerciseFilters.TryNormalize(allowed, value, out var canonical)) return canonical;
		throw new InvalidExerciseFilterException(field, value, string.Join(", ", ExerciseFilters.AllowedValues(allowed)));
	}

	// equipment acepta varios valores separados por coma
	private static string? NormalizeList(string? value, IReadOnlyDictionary<string, string> allowed, string field)
	{
		if (string.IsNullOrWhiteSpace(value)) return null;
		var items = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Select(v => Normalize(v, allowed, field)!);

		return string.Join(",", items);
	}
}