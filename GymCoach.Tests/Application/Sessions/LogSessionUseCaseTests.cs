using GymCoach.Application;
using GymCoach.Application.Routines;
using GymCoach.Application.Sessions;
using GymCoach.Domain.Routines;
using GymCoach.Domain.Sessions;

namespace GymCoach.Tests.Application.Sessions
{
	public class LogSessionUseCaseTests
	{
		private sealed class FakeSessions : ISessionRepository
		{
			public int Saved;
			public Task<StoredSession> AddAsync(WorkoutSession s, CancellationToken ct)
			{ Saved++; return Task.FromResult(new StoredSession(Guid.NewGuid(), s)); }
			public Task<StoredSession?> GetAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
			public Task<IReadOnlyList<StoredSession>> ListAsync(int take, CancellationToken ct) => throw new NotSupportedException();
			public Task<IReadOnlyList<ExerciseHistoryEntry>> GetExerciseHistoryAsync(string slug, int take, CancellationToken ct) => throw new NotSupportedException();
		}

		private sealed class FakeRoutines(Routine? existing) : IRoutineRepository
		{
			public Task<StoredRoutine?> GetAsync(Guid id, CancellationToken ct) =>
				Task.FromResult(existing is null ? null : new StoredRoutine(id, DateTimeOffset.UtcNow, existing));
			public Task<StoredRoutine> AddAsync(Routine r, CancellationToken ct) => throw new NotSupportedException();
			public Task<IReadOnlyList<StoredRoutine>> ListAsync(CancellationToken ct) => throw new NotSupportedException();
		}

		private static readonly LoggedSet[] OneSet = [new("push-up", 1, 10, null, null)];

		private static LogSessionUseCase Create(FakeSessions sessions, Routine? routine = null) =>
			new(sessions, new FakeRoutines(routine), TimeProvider.System);

		[Fact]
		public async Task Valid_session_is_saved_and_defaults_to_now()
		{
			var sessions = new FakeSessions();

			var stored = await Create(sessions).ExecuteAsync(new(null, null, null, null, OneSet), default);

			Assert.Equal(1, sessions.Saved);
			Assert.InRange((DateTimeOffset.UtcNow - stored.Session.PerformedAt).TotalSeconds, -5, 5);
		}

		[Fact]
		public async Task Unknown_routine_is_rejected_and_nothing_is_saved()
		{
			var sessions = new FakeSessions();

			await Assert.ThrowsAsync<RoutineNotFoundException>(() =>
				Create(sessions, routine: null).ExecuteAsync(new(null, Guid.NewGuid(), 1, null, OneSet), default));

			Assert.Equal(0, sessions.Saved);
		}

		[Fact]
		public async Task Invalid_session_throws_with_errors()
		{
			var ex = await Assert.ThrowsAsync<InvalidSessionException>(() =>
				Create(new FakeSessions()).ExecuteAsync(new(null, null, null, null, []), default));

			Assert.NotEmpty(ex.Errors);
		}
	}
}
