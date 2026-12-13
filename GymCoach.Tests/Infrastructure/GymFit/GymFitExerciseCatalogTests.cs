using GymCoach.Application;
using GymCoach.Application.Exercises;
using GymCoach.Infrastructure.GymFit;
using Microsoft.Extensions.Caching.Memory;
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

		private static GymFitExerciseCatalog Create(StubHandler handler) =>
			new(new HttpClient(handler) { BaseAddress = new Uri("https://test.local") },
				new MemoryCache(new MemoryCacheOptions()));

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
	}
}
