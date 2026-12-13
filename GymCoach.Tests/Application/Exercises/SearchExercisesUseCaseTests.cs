using GymCoach.Application;
using GymCoach.Application.Exercises;

namespace GymCoach.Tests.Application.Exercises
{
	public class SearchExercisesUseCaseTests
	{
		private sealed class FakeCatalog : IExerciseCatalog
		{
			public ExerciseSearchCriteria? Last;
			public Task<SearchResult> SearchAsync(ExerciseSearchCriteria c, CancellationToken ct)
			{ Last = c; return Task.FromResult(new SearchResult(0, [])); }
			public Task<ExerciseDetail?> GetAsync(string id, CancellationToken ct) =>
				Task.FromResult<ExerciseDetail?>(null);
		}

		private static ExerciseSearchCriteria Criteria(string? equipment = null, string? difficulty = null,
			string? group = null, int limit = 20) => new("rdl", equipment, difficulty, group, limit);

		[Theory]
		[InlineData(0, 1)]
		[InlineData(20, 20)]
		[InlineData(500, 50)]
		public async Task Limit_is_clamped_between_1_and_50(int input, int expected)
		{
			var catalog = new FakeCatalog();
			await new SearchExercisesUseCase(catalog).ExecuteAsync(Criteria(limit: input), default);
			Assert.Equal(expected, catalog.Last!.Limit);
		}

		[Fact]
		public async Task Filters_are_normalized_to_catalog_casing()
		{
			var catalog = new FakeCatalog();
			await new SearchExercisesUseCase(catalog)
				.ExecuteAsync(Criteria("dumbbell, cable", "beginner", "hip flexors"), default);

			Assert.Equal("Dumbbell,Cable", catalog.Last!.Equipment);
			Assert.Equal("Beginner", catalog.Last.Difficulty);
			Assert.Equal("Hip flexors", catalog.Last.MuscleGroup);
		}

		[Fact]
		public async Task Blank_filters_become_null()
		{
			var catalog = new FakeCatalog();
			await new SearchExercisesUseCase(catalog).ExecuteAsync(Criteria("  ", "", null), default);

			Assert.Null(catalog.Last!.Equipment);
			Assert.Null(catalog.Last.Difficulty);
		}

		[Theory]
		[InlineData("string", null, null)]
		[InlineData(null, "expert", null)]
		[InlineData(null, null, "wings")]
		public async Task Invalid_filter_is_rejected_without_calling_the_catalog(
			string? equipment, string? difficulty, string? group)
		{
			var catalog = new FakeCatalog();
			await Assert.ThrowsAsync<InvalidExerciseFilterException>(() =>
				new SearchExercisesUseCase(catalog).ExecuteAsync(Criteria(equipment, difficulty, group), default));
			Assert.Null(catalog.Last);
		}

		[Fact]
		public async Task Spanish_filters_are_translated_before_calling_the_catalog()
		{
			var catalog = new FakeCatalog();
			await new SearchExercisesUseCase(catalog)
				.ExecuteAsync(Criteria("mancuernas, polea", "principiante", "pecho"), default);

			Assert.Equal("Dumbbell,Cable", catalog.Last!.Equipment);
			Assert.Equal("Beginner", catalog.Last.Difficulty);
			Assert.Equal("Chest", catalog.Last.MuscleGroup);
		}
	}
}
