using GymCoach.Domain.Routines;

namespace GymCoach.Application.Routines
{
	public sealed record StoredRoutine(Guid Id, DateTimeOffset CreatedAt, Routine Routine);

	public interface IRoutineRepository
	{
		Task<StoredRoutine> AddAsync(Routine routine, CancellationToken ct);
		Task<StoredRoutine?> GetAsync(Guid id, CancellationToken ct);
		Task<IReadOnlyList<StoredRoutine>> ListAsync(CancellationToken ct);
	}
}
