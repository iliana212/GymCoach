using GymCoach.Application.Routines;
using GymCoach.Domain.Sessions;

namespace GymCoach.Application.Sessions
{
	public sealed class LogSessionUseCase(ISessionRepository sessions, IRoutineRepository routines, TimeProvider clock)
	{
		public async Task<StoredSession> ExecuteAsync(LogSessionRequest req, CancellationToken ct)
		{
			var now = clock.GetUtcNow();
			var session = new WorkoutSession(req.PerformedAt ?? now, req.RoutineId, req.DayNumber, req.Notes, req.Sets);

			var errors = SessionRules.Validate(session, now);
			if (errors.Count > 0) throw new InvalidSessionException(errors);

			if (req.RoutineId is { } routineId && await routines.GetAsync(routineId, ct) is null)
				throw new RoutineNotFoundException(routineId);

			return await sessions.AddAsync(session, ct);
		}
	}
}
