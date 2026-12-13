namespace GymCoach.Domain.Routines
{
	public static class RoutineRules
	{
		public const int MinExercisesPerDay = 3;
		public const int MaxExercisesPerDay = 8;

		public static IReadOnlyList<string> Validate(Routine routine, int expectedDays)
		{
			var errors = new List<string>();

			if (routine.Days.Count != expectedDays)
				errors.Add($"There must be exactly {expectedDays} days, but there are {routine.Days.Count}.");

			for (var i = 0; i < routine.Days.Count; i++)
			{
				var day = routine.Days[i];
				var label = $"Day {i + 1}";

				if (day.Exercises.Count is < MinExercisesPerDay or > MaxExercisesPerDay)
					errors.Add($"{label}: must have between {MinExercisesPerDay} and {MaxExercisesPerDay} exercises, but has {day.Exercises.Count}.");

				foreach (var dup in day.Exercises.GroupBy(e => e.Slug).Where(g => g.Count() > 1))
					errors.Add($"{label}: exercise '{dup.Key}' is repeated.");

				foreach (var e in day.Exercises)
				{
					var where = $"{label}, {e.Slug}";
					if (e.Sets is < 1 or > 6) errors.Add($"{where}: sets must be between 1 and 6.");
					if (e.RestSeconds is < 15 or > 300) errors.Add($"{where}: rest must be between 15 and 300 seconds.");

					var hasReps = e.RepsMin is not null || e.RepsMax is not null;
					var hasDuration = e.DurationSeconds is not null;

					if (hasReps == hasDuration)
						errors.Add($"{where}: define either reps (repsMin and repsMax) or durationSeconds, not both and not neither.");
					else if (hasDuration)
					{
						if (e.DurationSeconds is < 10 or > 300)
							errors.Add($"{where}: durationSeconds must be between 10 and 300.");
					}
					else if (e.RepsMin is null || e.RepsMax is null || e.RepsMin < 1 || e.RepsMax > 30 || e.RepsMin > e.RepsMax)
						errors.Add($"{where}: reps must be between 1 and 30 and repsMin must not exceed repsMax.");
				}
			}
			return errors;
		}
	}
}
