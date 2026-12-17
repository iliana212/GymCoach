using GymCoach.Application;
using GymCoach.Application.Exercises;
using GymCoach.Infrastructure.GymFit;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace GymCoach.Tests.Infrastructure.GymFit
{
	public class GymFitExerciseCatalogTests
	{
		private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
		{
			public int Calls;
			protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
			{ Calls++; return Task.FromResult(respond()); }
		}

		// Stands in for Redis; "Broken" simulates a server that is down
		private sealed class FakeDistributedCache(bool broken = false) : IDistributedCache
		{
			private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> _data = new();
			public readonly TaskCompletionSource Written = new(TaskCreationOptions.RunContinuationsAsynchronously);

			public byte[]? Get(string key)
			{
				if (broken) throw new InvalidOperationException("Redis is down");
				return _data.GetValueOrDefault(key);
			}
			public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
			{
				if (broken) throw new InvalidOperationException("Redis is down");
				_data[key] = value;
				Written.TrySetResult();
			}
			public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));
			public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
			{ Set(key, value, options); return Task.CompletedTask; }
			public void Refresh(string key) { }
			public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
			public void Remove(string key) => _data.TryRemove(key, out _);
			public Task RemoveAsync(string key, CancellationToken token = default) { Remove(key); return Task.CompletedTask; }
		}

		// Each call builds its own memory cache, like a process that has just started
		private static GymFitExerciseCatalog Create(StubHandler handler, IDistributedCache? distributed = null)
		{
			var services = new ServiceCollection();
			if (distributed is not null) services.AddSingleton(distributed);
			services.AddHybridCache();

			return new(new HttpClient(handler) { BaseAddress = new Uri("https://test.local") },
				services.BuildServiceProvider().GetRequiredService<HybridCache>());
		}

		private static HttpResponseMessage Json(string json) =>
			new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

		private static readonly ExerciseSearchCriteria Search = new("squat", null, null, null, 20);

		[Fact]
		public async Task Maps_search_response()
		{
			var handler = new StubHandler(() => Json(
				"""{"total":1,"count":1,"results":[{"id":"1","slug":"squat-barbell","name":"Squat (Barbell)","equipment":"Barbell","difficulty":"Intermediate","primaryGroups":["Quadriceps"]}]}"""));

			var result = await Create(handler).SearchAsync(Search, default);

			Assert.Equal(1, result.Total);
			Assert.Equal("Squat (Barbell)", result.Items[0].Name);
			Assert.Equal("Quadriceps", result.Items[0].PrimaryGroups[0]);
		}

		[Fact]
		public async Task NotFound_returns_null()
		{
			var handler = new StubHandler(() => new HttpResponseMessage(HttpStatusCode.NotFound));
			Assert.Null(await Create(handler).GetAsync("nope", default));
		}

		[Fact]
		public async Task TooManyRequests_throws_with_retry_after()
		{
			var handler = new StubHandler(() =>
			{
				var r = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
				r.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
				return r;
			});

			var ex = await Assert.ThrowsAsync<CatalogRateLimitedException>(() =>
				Create(handler).SearchAsync(Search, default));
			Assert.Equal(TimeSpan.FromSeconds(30), ex.RetryAfter);
		}

		[Fact]
		public async Task BadRequest_throws_with_response_body()
		{
			var handler = new StubHandler(() => new HttpResponseMessage(HttpStatusCode.BadRequest)
			{ Content = new StringContent("""{"code":"validation_failed"}""") });

			var ex = await Assert.ThrowsAsync<CatalogRequestException>(() =>
				Create(handler).SearchAsync(Search, default));
			Assert.Contains("validation_failed", ex.Detail);
		}

		[Fact]
		public async Task Repeated_search_hits_the_cache()
		{
			var handler = new StubHandler(() => Json("""{"total":0,"results":[]}"""));
			var catalog = Create(handler);

			await catalog.SearchAsync(Search, default);
			await catalog.SearchAsync(Search, default);

			Assert.Equal(1, handler.Calls);
		}

		[Fact]
		public async Task Cache_survives_a_restart()
		{
			var handler = new StubHandler(() => Json(
				"""{"total":1,"results":[{"id":"1","slug":"squat-barbell","name":"Squat (Barbell)","primaryGroups":["Quadriceps"]}]}"""));
			var redis = new FakeDistributedCache();

			await Create(handler, redis).SearchAsync(Search, default);
			await redis.Written.Task.WaitAsync(TimeSpan.FromSeconds(5));
			var result = await Create(handler, redis).SearchAsync(Search, default);

			Assert.Equal(1, handler.Calls);
			Assert.Equal("Quadriceps", result.Items[0].PrimaryGroups[0]);
		}

		[Fact]
		public async Task Broken_distributed_cache_does_not_break_the_search()
		{
			var handler = new StubHandler(() => Json("""{"total":0,"results":[]}"""));

			var result = await Create(handler, new FakeDistributedCache(broken: true)).SearchAsync(Search, default);

			Assert.Equal(0, result.Total);
		}

		[Fact]
		public async Task NotFound_is_not_cached()
		{
			var handler = new StubHandler(() => new HttpResponseMessage(HttpStatusCode.NotFound));
			var catalog = Create(handler);

			await catalog.GetAsync("nope", default);
			await catalog.GetAsync("nope", default);

			Assert.Equal(2, handler.Calls);
		}
	}
}
