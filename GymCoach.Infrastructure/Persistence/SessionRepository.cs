using GymCoach.Application;
using GymCoach.Application.Sessions;
using GymCoach.Domain.Sessions;
using Microsoft.EntityFrameworkCore;

namespace GymCoach.Infrastructure.Persistence
{
	internal sealed class SessionRepository(GymCoachDbContext db, ICurrentUser user) : ISessionRepository
	{
		public async Task<StoredSession> AddAsync(WorkoutSession s, CancellationToken ct)
		{
			var entity = new SessionEntity
			{
				Id = Guid.NewGuid(),
				UserId = user.UserId,
				PerformedAt = s.PerformedAt.ToUniversalTime(),   // Npgsql solo acepta offset 0 en timestamptz
				RoutineId = s.RoutineId,
				DayNumber = s.DayNumber,
				Notes = s.Notes,
				Sets = s.Sets.Select((x, i) => new LoggedSetEntity
				{
					Id = Guid.NewGuid(),
					Position = i,
					ExerciseSlug = x.ExerciseSlug,
					SetNumber = x.SetNumber,
					Reps = x.Reps,
					DurationSeconds = x.DurationSeconds,
					WeightKg = x.WeightKg
				}).ToList()
			};

			db.Sessions.Add(entity);
			await db.SaveChangesAsync(ct);

			return new StoredSession(entity.Id, s);
		}

		public async Task<StoredSession?> GetAsync(Guid id, CancellationToken ct)
		{
			var userId = user.UserId;
			var e = await db.Sessions.AsNoTracking().Include(x => x.Sets)
				.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
			return e is null ? null : ToStored(e);
		}

		public async Task<IReadOnlyList<StoredSession>> ListAsync(int take, CancellationToken ct)
		{
			var userId = user.UserId;
			var list = await db.Sessions.AsNoTracking().Include(x => x.Sets).Where(x => x.UserId == userId)
				.OrderByDescending(x => x.PerformedAt).Take(take).ToListAsync(ct);

			return list.Select(ToStored).ToList();
		}

		public async Task<IReadOnlyList<ExerciseHistoryEntry>> GetExerciseHistoryAsync(string slug, int take, CancellationToken ct)
		{
			var userId = user.UserId;

			return await db.LoggedSets.AsNoTracking()
				.Where(x => x.ExerciseSlug == slug)
				.Join(db.Sessions.Where(s => s.UserId == userId), set => set.SessionId, s => s.Id, (set, s) => new { set, s.PerformedAt })
				.OrderByDescending(x => x.PerformedAt).ThenBy(x => x.set.SetNumber)
				.Take(take)
				.Select(x => new ExerciseHistoryEntry(x.set.SessionId, x.PerformedAt, x.set.SetNumber,
					x.set.Reps, x.set.DurationSeconds, x.set.WeightKg))
				.ToListAsync(ct);
		}

		private static StoredSession ToStored(SessionEntity e) =>
			new(e.Id, new WorkoutSession(e.PerformedAt, e.RoutineId, e.DayNumber, e.Notes,
				e.Sets.OrderBy(s => s.Position)
					.Select(s => new LoggedSet(s.ExerciseSlug, s.SetNumber, s.Reps, s.DurationSeconds, s.WeightKg))
					.ToList()));
	}
}
