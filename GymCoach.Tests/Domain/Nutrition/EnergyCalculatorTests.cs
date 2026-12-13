using GymCoach.Domain.Nutrition;

namespace GymCoach.Tests.Domain.Nutrition
{
	public class EnergyCalculatorTests
	{
		[Fact]
		public void Tdee_matches_gymfit_example() =>
		Assert.Equal(2927, EnergyCalculator.Tdee(78, 180, 25, Sex.Male, ActivityLevel.Active));

		[Theory]
		[InlineData(10, 170, 30)]
		[InlineData(70, 170, 5)]
		public void Out_of_range_input_throws(double w, double h, int age) =>
			Assert.Throws<ArgumentOutOfRangeException>(() => EnergyCalculator.Bmr(w, h, age, Sex.Male));
	}
}
