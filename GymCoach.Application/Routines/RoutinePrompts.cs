using GymCoach.Application.Exercises;
using System.Text;

namespace GymCoach.Application.Routines
{
	internal static class RoutinePrompts
	{
		public const string System = """
        You are a personal trainer. You design weekly workout routines using ONLY the exercises from the list you receive.
        Rules:
        - Use ONLY slugs from the list. Never invent exercises or slugs.
        - Generate exactly the requested number of days, with 4 to 6 exercises per day, and never repeat an exercise within the same day.
        - Split by number of days: 2 or 3 days = full body; 4 days = upper/lower; 5 or 6 days = push/pull/legs.
        - Put compound exercises (squat, row, press, push-up) first, with fewer reps and longer rest, and isolation exercises (raises, curls) last, with more reps and shorter rest, always within the ranges for the goal.
        - Sets, reps and rest by goal:
          Strength: 3-5 sets of 3-6 reps, rest 120-180 s.
          Hypertrophy: 3-4 sets of 8-12 reps, rest 60-90 s.
          FatLoss and GeneralFitness: 2-3 sets of 10-15 reps, rest 30-60 s.
        - Exercises held for time (plank, wall sit, dead hang) use durationSeconds (20-60) and null for repsMin and repsMax. All other exercises use repsMin and repsMax and null for durationSeconds.
        - Write the routine name and each day name in the language requested by the user. Slugs must stay exactly as in the list.
        - Reply ONLY with JSON, no extra text or code blocks, in this exact format:
        {"name":"...","days":[{"name":"...","exercises":[{"slug":"...","sets":3,"repsMin":8,"repsMax":12,"durationSeconds":null,"restSeconds":90}]}]}
        """;

		public static string BuildUser(GenerateRoutineRequest r, IEnumerable<ExerciseSummary> candidates)
		{
			var sb = new StringBuilder();
			sb.AppendLine($"Goal: {r.Goal}. Days per week: {r.DaysPerWeek}. Level: {r.Level}. Language for the routine and day names: {r.Language}.");
			sb.AppendLine("Allowed exercises (slug | name | equipment | muscles):");

			foreach (var e in candidates)
				sb.AppendLine($"{e.Slug} | {e.Name} | {e.Equipment} | {string.Join(", ", e.PrimaryGroups)}");

			return sb.ToString();
		}
	}
}
