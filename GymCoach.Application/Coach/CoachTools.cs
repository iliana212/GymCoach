using GymCoach.Application.Exercises;
using GymCoach.Domain.Nutrition;
using Microsoft.Extensions.AI;
using System.ComponentModel;

namespace GymCoach.Application.Coach
{
	public sealed class CoachTools(SearchExercisesUseCase search, IExerciseCatalog catalog)
	{
		public IList<AITool> AsAITools() =>
		[
			AIFunctionFactory.Create(SearchExercises, "search_exercises"),
			AIFunctionFactory.Create(GetExerciseOptions, "get_exercise_options"),
			AIFunctionFactory.Create(CalculateTdee, "calculate_tdee")
		];

		[Description("Searches real exercises in the catalog. Returns name, slug, equipment, difficulty and muscle groups. Always use this tool before recommending exercises.")]
		public async Task<object> SearchExercises(
			[Description("Search text IN ENGLISH, for example 'squat' or 'bench press'. Optional.")] string? query = null,
			[Description("Equipment, one or several separated by comma. Examples: Bodyweight, Dumbbell, Barbell, Machine, Cable, Kettlebell, ResistanceBand")] string? equipment = null,
			[Description("Beginner, Intermediate or Advanced")] string? difficulty = null,
			[Description("Muscle group IN ENGLISH. Examples: Chest, Quadriceps, Glutes, Hamstrings, Lats, Shoulders, Biceps, Triceps, Abs")] string? muscleGroup = null,
			CancellationToken ct = default)
		{
			try
			{
				var result = await search.ExecuteAsync(new(query, equipment, difficulty, muscleGroup, Limit: 8), ct);
				return result.Items.Select(e => new
				{
					e.Name,
					e.Slug,
					e.Equipment,
					e.Difficulty,
					Muscles = e.PrimaryGroups
				});
			}
			catch (InvalidExerciseFilterException ex)
			{
				return $"Error: invalid value '{ex.Value}' for '{ex.Field}'. Allowed values: {ex.Allowed}.";
			}
		}

		[Description("Given an exercise slug, returns alternatives (same muscles), easier versions and harder versions.")]
		public async Task<object> GetExerciseOptions(
			[Description("Exact slug returned by search_exercises, for example 'bench-press-barbell'")] string slug,
			CancellationToken ct = default)
		{
			var detail = await catalog.GetAsync(slug, ct);
			if (detail is null) return $"Error: no exercise exists with slug '{slug}'. Search first with search_exercises.";

			static object Brief(ExerciseSummary e) => new { e.Name, e.Slug, e.Equipment, e.Difficulty };
			return new
			{
				detail.Name,
				detail.Slug,
				Alternatives = detail.Alternatives.Take(5).Select(Brief),
				Easier = detail.Easier.Take(3).Select(Brief),
				Harder = detail.Harder.Take(3).Select(Brief)
			};
		}

		[Description("Calculates total daily energy expenditure (TDEE) and basal metabolic rate (BMR) in kcal.")]
		public string CalculateTdee(
			[Description("Weight in kilograms")] double weightKg,
			[Description("Height in centimeters")] double heightCm,
			[Description("Age in years")] int age,
			[Description("'male' or 'female'")] string sex,
			[Description("'sedentary', 'lightlyActive', 'active' or 'veryActive'")] string activityLevel)
		{
			if (!Enum.TryParse<Sex>(sex, true, out var s))
				return "Error: sex must be 'male' or 'female'.";
			if (!Enum.TryParse<ActivityLevel>(activityLevel, true, out var a))
				return "Error: activityLevel must be 'sedentary', 'lightlyActive', 'active' or 'veryActive'.";
			try
			{
				return $"BMR: {EnergyCalculator.Bmr(weightKg, heightCm, age, s)} kcal, " +
					   $"TDEE: {EnergyCalculator.Tdee(weightKg, heightCm, age, s, a)} kcal.";
			}
			catch (ArgumentOutOfRangeException ex) { return $"Error: {ex.Message}"; }
		}
	}
}
