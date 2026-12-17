using GymCoach.Application.Routines;
using GymCoach.Application.Sessions;
using GymCoach.Domain.Routines;
using GymCoach.Domain.Sessions;
using GymCoach.Mcp.Tools;
using ModelContextProtocol;

namespace GymCoach.Tests.Mcp
{
	public class McpToolsTests
	{
		private sealed class FakeSessions(params ExerciseHistoryEntry[] history) : ISessionRepository
		{
			public WorkoutSession? Saved;
			public Task<StoredSession> AddAsync(WorkoutSession s, CancellationToken ct)
			{ Saved = s; return Task.FromResult(new StoredSession(Guid.NewGuid(), s)); }
			public Task<StoredSession?> GetAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
			public Task<IReadOnlyList<StoredSession>> ListAsync(int take, CancellationToken ct) => throw new NotSupportedException();
			public Task<IReadOnlyList<ExerciseHistoryEntry>> GetExerciseHistoryAsync(string slug, int take, CancellationToken ct) =>
				Task.FromResult<IReadOnlyList<ExerciseHistoryEntry>>(history);
		}

		private sealed class FakeRoutines(Routine? existing = null) : IRoutineRepository
		{
			public Task<StoredRoutine?> GetAsync(Guid id, CancellationToken ct) =>
				Task.FromResult(existing is null ? null : new StoredRoutine(id, DateTimeOffset.UtcNow, existing));
			public Task<StoredRoutine> AddAsync(Routine r, CancellationToken ct) => throw new NotSupportedException();
			public Task<IReadOnlyList<StoredRoutine>> ListAsync(CancellationToken ct) => throw new NotSupportedException();
		}

		private static SessionTools Create(FakeSessions sessions) => new(
			new LogSessionUseCase(sessions, new FakeRoutines(), TimeProvider.System),
			new GetLastExercisePerformanceUseCase(sessions),
			sessions);

		[Fact]
		public async Task Log_session_maps_the_sets()
		{
			var sessions = new FakeSessions();

			await Create(sessions).LogSession([new("push-up", 1, Reps: 10)]);

			var set = Assert.Single(sessions.Saved!.Sets);
			Assert.Equal(new LoggedSet("push-up", 1, 10, null, null), set);
		}

		[Fact]
		public async Task Invalid_session_returns_a_readable_error()
		{
			var ex = await Assert.ThrowsAsync<McpException>(() => Create(new FakeSessions()).LogSession([]));

			Assert.Contains("between 1 and 100 sets", ex.Message);
		}

		[Fact]
		public async Task Last_performance_only_includes_the_latest_session()
		{
			var latest = Guid.NewGuid();
			var now = DateTimeOffset.UtcNow;
			var sessions = new FakeSessions(
				new(latest, now, 1, 10, null, 20m),
				new(latest, now, 2, 8, null, 20m),
				new(Guid.NewGuid(), now.AddDays(-7), 1, 12, null, 15m));

			var result = await new GetLastExercisePerformanceUseCase(sessions).ExecuteAsync("push-up", default);

			Assert.Equal(latest, result!.SessionId);
			Assert.Equal(2, result.Sets.Count);
		}

		[Fact]
		public async Task Last_performance_is_null_without_history()
		{
			var result = await new GetLastExercisePerformanceUseCase(new FakeSessions()).ExecuteAsync("push-up", default);

			Assert.Null(result);
		}

		[Fact]
		public async Task Get_routine_numbers_the_days_from_one()
		{
			var routine = new Routine("Test", [new RoutineDay("A", []), new RoutineDay("B", [])]);

			var detail = await new RoutineTools(new FakeRoutines(routine)).GetRoutine(Guid.NewGuid());

			Assert.Equal(new[] { 1, 2 }, detail.Days.Select(d => d.DayNumber));
		}

		[Fact]
		public async Task Unknown_routine_suggests_listing_them()
		{
			var ex = await Assert.ThrowsAsync<McpException>(() =>
				new RoutineTools(new FakeRoutines()).GetRoutine(Guid.NewGuid()));

			Assert.Contains("list_routines", ex.Message);
		}
	}
}
