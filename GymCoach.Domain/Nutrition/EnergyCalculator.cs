namespace GymCoach.Domain.Nutrition
{
	public enum Sex { Male, Female }
	public enum ActivityLevel { Sedentary, LightlyActive, Active, VeryActive }

	public static class EnergyCalculator
	{
		public static int Bmr(double weightKg, double heightCm, int age, Sex sex)
		{
			Validate(weightKg, heightCm, age);
			var bmr = 10 * weightKg + 6.25 * heightCm - 5 * age + (sex == Sex.Male ? 5 : -161);
			return (int)Math.Round(bmr);
		}

		public static int Tdee(double weightKg, double heightCm, int age, Sex sex, ActivityLevel level)
		{
			var factor = level switch
			{
				ActivityLevel.Sedentary => 1.375,
				ActivityLevel.LightlyActive => 1.56,
				ActivityLevel.Active => 1.64,
				ActivityLevel.VeryActive => 1.82,
				_ => throw new ArgumentOutOfRangeException(nameof(level))
			};
			return (int)Math.Round(Bmr(weightKg, heightCm, age, sex) * factor);
		}

		private static void Validate(double weightKg, double heightCm, int age)
		{
			if (weightKg is < 20 or > 400) throw new ArgumentOutOfRangeException(nameof(weightKg), "Peso fuera de rango (20-400 kg).");
			if (heightCm is < 80 or > 260) throw new ArgumentOutOfRangeException(nameof(heightCm), "Estatura fuera de rango (80-260 cm).");
			if (age is < 14 or > 100) throw new ArgumentOutOfRangeException(nameof(age), "Edad fuera de rango (14-100).");
		}
	}
}
