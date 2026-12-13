namespace GymCoach.Application.Exercises
{
	public interface IExerciseCatalog
	{
		Task<SearchResult> SearchAsync(ExerciseSearchCriteria criteria, CancellationToken ct);
		Task<ExerciseDetail?> GetAsync(string idOrSlug, CancellationToken ct);
	}
}
