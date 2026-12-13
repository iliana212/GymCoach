using GymCoach.Application.Exercises;
using GymCoach.Domain.Routines;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace GymCoach.Application.Routines
{
	public sealed class GenerateRoutineUseCase(SearchExercisesUseCase search, IChatClient chat)
	{
		private static readonly string[] Groups =
			["Chest", "Lats", "Shoulders", "Quadriceps", "Hamstrings", "Glutes", "Biceps", "Triceps", "Abs"];

		private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

		public async Task<Routine> ExecuteAsync(GenerateRoutineRequest req, CancellationToken ct)
		{
			if (req.DaysPerWeek is < 2 or > 6)
				throw new InvalidRoutineRequestException("daysPerWeek", 2, 6);

			// 1. El código reúne los candidatos reales (sin modelo)
			var equipment = req.Equipment.Count == 0 ? null : string.Join(",", req.Equipment);
			var results = await Task.WhenAll(Groups.Select(g =>
				search.ExecuteAsync(new(null, equipment, req.Level, g, 6), ct)));

			var candidates = results.SelectMany(r => r.Items)
				.Where(e => e.Slug is not null)
				.DistinctBy(e => e.Slug)
				.ToDictionary(e => e.Slug!);

			if (candidates.Count < 6)
				throw new NotEnoughExercisesException();

			// 2. El modelo solo elige y organiza; 3. el código valida, con un reintento
			var messages = new List<ChatMessage>
			{
				new(ChatRole.System, RoutinePrompts.System),
				new(ChatRole.User, RoutinePrompts.BuildUser(req, candidates.Values))
			};

			var options = new ChatOptions { ResponseFormat = ChatResponseFormat.Json, Temperature = 0.3f };

			IReadOnlyList<string> errors = [];
			for (var attempt = 0; attempt < 2; attempt++)
			{
				var response = await chat.GetResponseAsync(messages, options, ct);
				var (routine, errs) = TryBuild(response.Text, req.DaysPerWeek, candidates);
				if (routine is not null) return routine;

				errors = errs;
				messages.Add(new ChatMessage(ChatRole.Assistant, response.Text));
				messages.Add(new ChatMessage(ChatRole.User,
					"The routine has these problems. Fix them and return the complete JSON:\n- " + string.Join("\n- ", errs)));
			}
			throw new RoutineGenerationException(errors);
		}

		private static (Routine? Routine, IReadOnlyList<string> Errors) TryBuild(
			string text, int days, Dictionary<string, ExerciseSummary> candidates)
		{
			RoutineDraft? draft;
			try { draft = JsonSerializer.Deserialize<RoutineDraft>(ExtractJson(text), Json); }
			catch (JsonException) { return (null, ["The response is not valid JSON in the requested format."]); }

			if (draft?.Days is null) return (null, ["The 'days' list is missing."]);

			var errors = new List<string>();
			var routineDays = new List<RoutineDay>();
			foreach (var day in draft.Days)
			{
				var exercises = new List<RoutineExercise>();
				foreach (var ex in day.Exercises ?? [])
				{
					if (ex.Slug is null || !candidates.TryGetValue(ex.Slug, out var known))
					{
						errors.Add($"The slug '{ex.Slug}' is not in the list of allowed exercises.");
						continue;
					}
					// El nombre sale del catálogo, nunca del modelo
					exercises.Add(new(known.Slug!, known.Name, ex.Sets, ex.RepsMin, ex.RepsMax, ex.RestSeconds, ex.DurationSeconds));
				}
				routineDays.Add(new(day.Name ?? "Day", exercises));
			}

			var routine = new Routine(draft.Name ?? "Routine", routineDays);
			errors.AddRange(RoutineRules.Validate(routine, days));

			return errors.Count == 0 ? (routine, errors) : (null, errors);
		}

		// Tolera bloques ```json ... ``` o texto alrededor
		private static string ExtractJson(string text)
		{
			var start = text.IndexOf('{');
			var end = text.LastIndexOf('}');
			return start >= 0 && end > start ? text[start..(end + 1)] : text;
		}
	}
}
