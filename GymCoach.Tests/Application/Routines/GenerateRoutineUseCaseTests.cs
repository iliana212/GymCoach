using GymCoach.Application;
using GymCoach.Application.Exercises;
using GymCoach.Application.Routines;
using GymCoach.Domain.Routines;
using Microsoft.Extensions.AI;

namespace GymCoach.Tests.Application.Routines
{
	public class GenerateRoutineUseCaseTests
	{
		private sealed class FakeCatalog(IReadOnlyList<ExerciseSummary> items) : IExerciseCatalog
		{
			public Task<SearchResult> SearchAsync(ExerciseSearchCriteria c, CancellationToken ct) =>
				Task.FromResult(new SearchResult(items.Count, items));
			public Task<ExerciseDetail?> GetAsync(string id, CancellationToken ct) => Task.FromResult<ExerciseDetail?>(null);
		}

		private sealed class FakeChat(params string[] replies) : IChatClient
		{
			private readonly Queue<string> _replies = new(replies);
			public int Calls;
			public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken ct = default)
			{ Calls++; return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, _replies.Dequeue()))); }
			public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken ct = default) => throw new NotSupportedException();
			public object? GetService(Type serviceType, object? serviceKey = null) => null;
			public void Dispose() { }
		}

		private static readonly List<ExerciseSummary> Catalog = Enumerable.Range(1, 6)
			.Select(i => new ExerciseSummary($"id{i}", $"ex-{i}", $"Exercise {i}", "Dumbbell", "Beginner", ["Chest"]))
			.ToList();

		private static readonly GenerateRoutineRequest Request = new(TrainingGoal.Hypertrophy, 2, "Beginner", ["Dumbbell"]);

		private static string Day(params string[] slugs) =>
			$$"""{"name":"Día","exercises":[{{string.Join(",", slugs.Select(s =>
				$$"""{"slug":"{{s}}","sets":3,"repsMin":8,"repsMax":12,"restSeconds":90}"""))}}]}""";

		private static string Routine(params string[] days) =>
			$$"""{"name":"Rutina","days":[{{string.Join(",", days)}}]}""";

		private static GenerateRoutineUseCase Create(IChatClient chat) =>
			new(new SearchExercisesUseCase(new FakeCatalog(Catalog)), chat);

		[Fact]
		public async Task Valid_response_returns_routine_with_catalog_names()
		{
			var chat = new FakeChat(Routine(Day("ex-1", "ex-2", "ex-3"), Day("ex-4", "ex-5", "ex-6")));

			var routine = await Create(chat).ExecuteAsync(Request, default);

			Assert.Equal(2, routine.Days.Count);
			Assert.Equal("Exercise 1", routine.Days[0].Exercises[0].Name);
			Assert.Equal(1, chat.Calls);
		}

		[Fact]
		public async Task Invented_slug_triggers_one_retry_and_then_succeeds()
		{
			var chat = new FakeChat(
				Routine(Day("ex-1", "ex-2", "inventado"), Day("ex-4", "ex-5", "ex-6")),
				Routine(Day("ex-1", "ex-2", "ex-3"), Day("ex-4", "ex-5", "ex-6")));

			var routine = await Create(chat).ExecuteAsync(Request, default);

			Assert.Equal(2, chat.Calls);
			Assert.Equal(2, routine.Days.Count);
		}

		[Fact]
		public async Task Still_invalid_after_retry_throws_with_errors()
		{
			var bad = Routine(Day("ex-1", "ex-2", "inventado"), Day("ex-4", "ex-5", "ex-6"));
			var chat = new FakeChat(bad, bad);

			var ex = await Assert.ThrowsAsync<RoutineGenerationException>(() =>
				Create(chat).ExecuteAsync(Request, default));

			Assert.Equal(2, chat.Calls);
			Assert.Contains(ex.Errors, e => e.Contains("inventado"));
		}

		[Fact]
		public async Task Timed_exercise_is_accepted()
		{
			var timed = """{"slug":"ex-3","sets":3,"repsMin":null,"repsMax":null,"durationSeconds":45,"restSeconds":60}""";
			var day1 = """{"name":"Día","exercises":[{"slug":"ex-1","sets":3,"repsMin":8,"repsMax":12,"restSeconds":90},{"slug":"ex-2","sets":3,"repsMin":8,"repsMax":12,"restSeconds":90},""" + timed + "]}";
			var chat = new FakeChat(Routine(day1, Day("ex-4", "ex-5", "ex-6")));

			var routine = await Create(chat).ExecuteAsync(Request, default);

			Assert.Equal(45, routine.Days[0].Exercises[2].DurationSeconds);
		}

		[Fact]
		public async Task Json_inside_code_fence_is_accepted()
		{
			var json = Routine(Day("ex-1", "ex-2", "ex-3"), Day("ex-4", "ex-5", "ex-6"));
			var chat = new FakeChat($"```json\n{json}\n```");

			var routine = await Create(chat).ExecuteAsync(Request, default);

			Assert.Equal(2, routine.Days.Count);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(7)]
		public async Task Days_out_of_range_are_rejected(int days)
		{
			await Assert.ThrowsAsync<InvalidRoutineRequestException>(() =>
				Create(new FakeChat()).ExecuteAsync(Request with { DaysPerWeek = days }, default));
		}
	}
}
