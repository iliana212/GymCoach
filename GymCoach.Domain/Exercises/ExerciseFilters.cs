using System.Globalization;
using System.Text;

namespace GymCoach.Domain.Exercises
{
	public static class ExerciseFilters
	{
		public static readonly IReadOnlyDictionary<string, string> Equipment = Canonical(
		["Barbell", "Dumbbell", "Machine", "Bodyweight", "Kettlebell", "ResistanceBand", "BattleRope",
		 "MedicineBall", "BosuBall", "PowerSled", "SmithMachine", "StabilityBall", "TrapBar", "Stepper",
		 "WheelRoller", "Towel", "Landmine", "Cable", "Bench", "Box", "EzBar", "ParallelBars", "PullUpBar",
		 "Rings", "Rope", "Sledgehammer", "Stick", "SuspensionTrainer", "Weighted", "Chair", "FoamRoller",
		 "PreacherBench", "Hurdle", "Block"],
		("Mancuerna", "Dumbbell"), ("Mancuernas", "Dumbbell"), ("Barra", "Barbell"),
		("Máquina", "Machine"), ("Polea", "Cable"), ("Poleas", "Cable"),
		("Peso corporal", "Bodyweight"), ("Sin equipo", "Bodyweight"), ("Pesa rusa", "Kettlebell"),
		("Banda elástica", "ResistanceBand"), ("Banda de resistencia", "ResistanceBand"),
		("Banco", "Bench"), ("Barra EZ", "EzBar"), ("Barra de dominadas", "PullUpBar"),
		("Balón medicinal", "MedicineBall"), ("Rueda abdominal", "WheelRoller"),
		("Rodillo de espuma", "FoamRoller"), ("Cuerda", "Rope"), ("Silla", "Chair"));

		public static readonly IReadOnlyDictionary<string, string> Difficulties = Canonical(
			["Beginner", "Intermediate", "Advanced"],
			("Principiante", "Beginner"), ("Intermedio", "Intermediate"), ("Avanzado", "Advanced"));

		public static readonly IReadOnlyDictionary<string, string> MuscleGroups = Canonical(
			["Abs", "Adductors", "Biceps", "Calves", "Chest", "Forearms", "Glutes", "Hamstrings", "Hip flexors",
			 "Lats", "Lower back", "Neck", "Obliques", "Quadriceps", "Rotator cuff", "Serratus", "Shoulders",
			 "Tibialis", "Trapezius", "Triceps", "Upper back"],
			("Abdomen", "Abs"), ("Abdominales", "Abs"), ("Aductores", "Adductors"), ("Bíceps", "Biceps"),
			("Pantorrillas", "Calves"), ("Gemelos", "Calves"), ("Pecho", "Chest"), ("Antebrazos", "Forearms"),
			("Glúteos", "Glutes"), ("Isquiotibiales", "Hamstrings"), ("Femorales", "Hamstrings"),
			("Flexores de cadera", "Hip flexors"), ("Dorsales", "Lats"), ("Espalda baja", "Lower back"),
			("Lumbar", "Lower back"), ("Cuello", "Neck"), ("Oblicuos", "Obliques"),
			("Cuádriceps", "Quadriceps"), ("Manguito rotador", "Rotator cuff"), ("Hombros", "Shoulders"),
			("Trapecio", "Trapezius"), ("Tríceps", "Triceps"), ("Espalda alta", "Upper back"));

		/// <summary>Convierte un valor (en inglés o en español, con o sin acentos) al valor que espera GymFit.</summary>
		public static bool TryNormalize(IReadOnlyDictionary<string, string> allowed, string? value, out string canonical)
		{
			canonical = "";
			return !string.IsNullOrWhiteSpace(value)
				&& allowed.TryGetValue(StripAccents(value.Trim()), out canonical!);
		}

		public static IEnumerable<string> AllowedValues(IReadOnlyDictionary<string, string> allowed) =>
			allowed.Values.Distinct();

		private static Dictionary<string, string> Canonical(string[] values, params (string Alias, string Canonical)[] aliases)
		{
			var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (var v in values)
				map[StripAccents(v)] = v;

			foreach (var (alias, canonical) in aliases)
				map[StripAccents(alias)] = canonical;

			return map;
		}

		private static string StripAccents(string text)
		{
			var sb = new StringBuilder(text.Length);
			foreach (var c in text.Normalize(NormalizationForm.FormD))
				if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
					sb.Append(c);

			return sb.ToString().Normalize(NormalizationForm.FormC);
		}
	}
}
