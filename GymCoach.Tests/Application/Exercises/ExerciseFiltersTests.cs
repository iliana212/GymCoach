using GymCoach.Domain.Exercises;

namespace GymCoach.Tests.Application.Exercises
{
	public class ExerciseFiltersTests
	{
		[Theory]
		[InlineData("Mancuernas", "Dumbbell")]
		[InlineData("máquina", "Machine")]
		[InlineData("PESO CORPORAL", "Bodyweight")]
		[InlineData("dumbbell", "Dumbbell")]
		public void Equipment_aliases_resolve_to_canonical_value(string input, string expected)
		{
			Assert.True(ExerciseFilters.TryNormalize(ExerciseFilters.Equipment, input, out var canonical));
			Assert.Equal(expected, canonical);
		}

		[Theory]
		[InlineData("Principiante", "Beginner")]
		[InlineData("intermedio", "Intermediate")]
		public void Difficulty_aliases_resolve_to_canonical_value(string input, string expected)
		{
			Assert.True(ExerciseFilters.TryNormalize(ExerciseFilters.Difficulties, input, out var canonical));
			Assert.Equal(expected, canonical);
		}

		[Theory]
		[InlineData("Glúteos", "Glutes")]
		[InlineData("gluteos", "Glutes")]
		[InlineData("Espalda baja", "Lower back")]
		public void Muscle_aliases_ignore_accents(string input, string expected)
		{
			Assert.True(ExerciseFilters.TryNormalize(ExerciseFilters.MuscleGroups, input, out var canonical));
			Assert.Equal(expected, canonical);
		}

		[Fact]
		public void Unknown_value_is_not_accepted() =>
			Assert.False(ExerciseFilters.TryNormalize(ExerciseFilters.Difficulties, "experto", out _));
	}
}
