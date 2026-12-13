using GymCoach.Domain.Routines;

namespace GymCoach.Tests.Application.Routines
{
	public class RoutineRulesTests
	{
		private static Routine Single(RoutineExercise e) => new("R",
		[new RoutineDay("D", [e, e with { Slug = "b" }, e with { Slug = "c" }])]);

		[Fact]
		public void Sets_out_of_range_is_reported() =>
			Assert.Contains(RoutineRules.Validate(Single(new("a", "A", 9, 8, 12, 90)), 1), e => e.Contains("sets"));

		[Fact]
		public void Reps_min_greater_than_max_is_reported() =>
			Assert.Contains(RoutineRules.Validate(Single(new("a", "A", 3, 12, 8, 90)), 1), e => e.Contains("reps"));

		[Fact]
		public void Wrong_number_of_days_is_reported() =>
			Assert.Contains(RoutineRules.Validate(Single(new("a", "A", 3, 8, 12, 90)), 3), e => e.Contains("days"));

		[Fact]
		public void Timed_exercise_without_reps_is_valid() =>
			Assert.Empty(RoutineRules.Validate(Single(new("a", "A", 3, null, null, 60, 45)), 1));

		[Fact]
		public void Exercise_with_reps_and_duration_is_reported() =>
			Assert.Contains(RoutineRules.Validate(Single(new("a", "A", 3, 8, 12, 60, 45)), 1), e => e.Contains("either reps"));

		[Fact]
		public void Exercise_with_neither_reps_nor_duration_is_reported() =>
			Assert.Contains(RoutineRules.Validate(Single(new("a", "A", 3, null, null, 60)), 1), e => e.Contains("either reps"));
	}
}
