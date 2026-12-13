using GymCoach.Application.Routines;
using GymCoach.Domain.Routines;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GymCoach.Infrastructure.Persistence
{
	internal sealed class RoutineRepository(GymCoachDbContext db) : IRoutineRepository
	{
		private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

		public async Task<StoredRoutine> AddAsync(Routine routine, CancellationToken ct)
		{
			var entity = new RoutineEntity
			{
				Id = Guid.NewGuid(),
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
			var e = await db.Routines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
			return e is null ? null : ToStored(e);
		}

		public async Task<IReadOnlyList<StoredRoutine>> ListAsync(CancellationToken ct)
		{
			var list = await db.Routines.AsNoTracking()
				.OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync(ct);

			return list.Select(ToStored).ToList();
		}

		private static StoredRoutine ToStored(RoutineEntity e) =>
			new(e.Id, e.CreatedAt, JsonSerializer.Deserialize<Routine>(e.Content, Json)!);
	}
}
