using GymCoach.Application.Exercises;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace GymCoach.Mcp.Tools
{
	[McpServerToolType]
	public sealed class ExerciseTools(SearchExercisesUseCase search)
	{
		[McpServerTool(Name = "search_exercises", ReadOnly = true, OpenWorld = true)]
		[Description("Searches the real exercise catalog. Use it to find the exact slug of an exercise before logging it or reading its history.")]
		public Task<SearchResult> SearchExercises(
			[Description("Search text IN ENGLISH, for example 'squat'")] string? query = null,
			[Description("Equipment, one or several separated by comma, for example 'Dumbbell,Bodyweight'")] string? equipment = null,
			[Description("Muscle group, for example 'Chest' or 'Quadriceps'")] string? muscleGroup = null,
			CancellationToken ct = default) =>
			ToolErrors.RunAsync(() => search.ExecuteAsync(new(query, equipment, null, muscleGroup, Limit: 8), ct));
	}
}
