using GymCoach.Application;
using GymCoach.Application.Routines;
using GymCoach.Domain.Routines;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace GymCoach.Mcp.Tools
{
	public sealed record RoutineSummary(Guid Id, string Name, DateTimeOffset CreatedAt, IReadOnlyList<string> Days);

	public sealed record NumberedDay(int DayNumber, string Name, IReadOnlyList<RoutineExercise> Exercises);

	public sealed record RoutineDetail(Guid Id, string Name, DateTimeOffset CreatedAt, IReadOnlyList<NumberedDay> Days);

	[McpServerToolType]
	public sealed class RoutineTools(IRoutineRepository routines)
	{
		[McpServerTool(Name = "list_routines", ReadOnly = true, OpenWorld = false)]
		[Description("Lists the saved workout routines, newest first, with the names of their days.")]
		public async Task<IReadOnlyList<RoutineSummary>> ListRoutines(CancellationToken ct = default)
		{
			var list = await routines.ListAsync(ct);

			return list.Select(r => new RoutineSummary(r.Id, r.Routine.Name, r.CreatedAt,
				r.Routine.Days.Select(d => d.Name).ToList())).ToList();
		}

		[McpServerTool(Name = "get_routine", ReadOnly = true, OpenWorld = false)]
		[Description("Returns one routine with the exercises, sets, reps or duration and rest of each day.")]
		public Task<RoutineDetail> GetRoutine(
			[Description("Routine id returned by list_routines")] Guid routineId,
			CancellationToken ct = default) =>
			ToolErrors.RunAsync(async () =>
			{
				var r = await routines.GetAsync(routineId, ct) ?? throw new RoutineNotFoundException(routineId);

				return new RoutineDetail(r.Id, r.Routine.Name, r.CreatedAt,
					r.Routine.Days.Select((d, i) => new NumberedDay(i + 1, d.Name, d.Exercises)).ToList());
			});
	}
}
