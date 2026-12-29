using GymCoach.Application;
using GymCoach.Domain.Routines;
using GymCoach.Domain.Sessions;
using GymCoach.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GymCoach.Tests.Infrastructure.Persistence
{
	// Each person only sees their own data. These tests use the in-memory provider: they check the
	// filters of the repositories, not PostgreSQL (that comes with the Testcontainers tests).
	public class UserIsolationTests
	{
		private sealed record FakeUser(Guid UserId) : ICurrentUser;

		private static readonly Guid Ana = Guid.NewGuid();
		private static readonly Guid Beto = Guid.NewGuid();

		private static readonly Routine SomeRoutine = new("Test", [new RoutineDay("A", [])]);
		private static readonly LoggedSet[] OneSet = [new("push-up", 1, 10, null, null)];

		private static GymCoachDbContext NewDb() => new(new DbContextOptionsBuilder<GymCoachDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

		private static WorkoutSession SomeSession() => new(DateTimeOffset.UtcNow, null, null, null, OneSet);

		[Fact]
		public async Task A_routine_is_saved_with_its_owner()
		{
			using var db = NewDb();

			await new RoutineRepository(db, new FakeUser(Ana)).AddAsync(SomeRoutine, default);

			Assert.Equal(Ana, db.Routines.Single().UserId);
		}

		[Fact]
		public async Task Someone_elses_routine_looks_like_it_does_not_exist()
		{
			using var db = NewDb();
			var stored = await new RoutineRepository(db, new FakeUser(Ana)).AddAsync(SomeRoutine, default);
			var beto = new RoutineRepository(db, new FakeUser(Beto));

			Assert.Null(await beto.GetAsync(stored.Id, default));
			Assert.Empty(await beto.ListAsync(default));
			Assert.NotNull(await new RoutineRepository(db, new FakeUser(Ana)).GetAsync(stored.Id, default));
		}

		[Fact]
		public async Task Someone_elses_session_and_history_are_invisible()
		{
			using var db = NewDb();
			var stored = await new SessionRepository(db, new FakeUser(Ana)).AddAsync(SomeSession(), default);
			var ana = new SessionRepository(db, new FakeUser(Ana));
			var beto = new SessionRepository(db, new FakeUser(Beto));

			Assert.Equal(Ana, db.Sessions.Single().UserId);

			Assert.NotNull(await ana.GetAsync(stored.Id, default));
			Assert.Single(await ana.ListAsync(10, default));
			Assert.Single(await ana.GetExerciseHistoryAsync("push-up", 10, default));

			Assert.Null(await beto.GetAsync(stored.Id, default));
			Assert.Empty(await beto.ListAsync(10, default));
			Assert.Empty(await beto.GetExerciseHistoryAsync("push-up", 10, default));
		}
	}
}
