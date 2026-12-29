using GymCoach.Application;
using GymCoach.Application.Routines;
using GymCoach.Domain.Routines;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GymCoach.Infrastructure.Persistence
{
	internal sealed class RoutineRepository(GymCoachDbContext db, ICurrentUser user) : IRoutineRepository
	{
		private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

		public async Task<StoredRoutine> AddAsync(Routine routine, CancellationToken ct)
		{
			var entity = new RoutineEntity
			{
				Id = Guid.NewGuid(),
				UserId = user.UserId,
				CreatedAt = DateTimeOffset.UtcNow,
				Name = routine.Name,
				Content = JsonSerializer.Serialize(routine, Json)
			};
			db.Routines.Add(entity);
			await db.SaveChangesAsync(ct);

			return new StoredRoutine(entity.Id, entity.CreatedAt, routine);
		}

		public async Task<StoredRoutine?> GetAsync(Guid id, CancellationToken ct)
		{
			var userId = user.UserId;
			// Someone else's routine looks exactly like one that does not exist
			var e = await db.Routines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
			return e is null ? null : ToStored(e);
		}

		public async Task<IReadOnlyList<StoredRoutine>> ListAsync(CancellationToken ct)
		{
			var userId = user.UserId;
			var list = await db.Routines.AsNoTracking().Where(x => x.UserId == userId)
				.OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync(ct);

			return list.Select(ToStored).ToList();
		}

		private static StoredRoutine ToStored(RoutineEntity e) =>
			new(e.Id, e.CreatedAt, JsonSerializer.Deserialize<Routine>(e.Content, Json)!);
	}
}
