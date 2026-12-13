namespace GymCoach.Domain.Sessions
{
	public static class SessionRules
	{
		public static IReadOnlyList<string> Validate(WorkoutSession s, DateTimeOffset now)
		{
			var errors = new List<string>();

			if (s.PerformedAt > now.AddMinutes(5)) errors.Add("The session date cannot be in the future.");
			if (s.DayNumber is not null && s.RoutineId is null) errors.Add("dayNumber requires a routineId.");
			if (s.DayNumber is < 1 or > 6) errors.Add("dayNumber must be between 1 and 6.");
			if (s.Notes is { Length: > 500 }) errors.Add("notes cannot exceed 500 characters.");
			if (s.Sets.Count is < 1 or > 100) errors.Add("A session must have between 1 and 100 sets.");

			for (var i = 0; i < s.Sets.Count; i++)
			{
				var set = s.Sets[i];
				var label = $"Set {i + 1}";

				if (string.IsNullOrWhiteSpace(set.ExerciseSlug)) errors.Add($"{label}: exerciseSlug is required.");
				if (set.SetNumber is < 1 or > 50) errors.Add($"{label}: setNumber must be between 1 and 50.");

				var hasReps = set.Reps is not null;
				var hasDuration = set.DurationSeconds is not null;
				if (hasReps == hasDuration)
					errors.Add($"{label}: define either reps or durationSeconds, not both and not neither.");
				else if (hasReps && set.Reps is < 1 or > 100)
					errors.Add($"{label}: reps must be between 1 and 100.");
				else if (hasDuration && set.DurationSeconds is < 1 or > 3600)
					errors.Add($"{label}: durationSeconds must be between 1 and 3600.");

				if (set.WeightKg is < 0m or > 500m) errors.Add($"{label}: weightKg must be between 0 and 500.");
			}
			return errors;
		}
	}
}
