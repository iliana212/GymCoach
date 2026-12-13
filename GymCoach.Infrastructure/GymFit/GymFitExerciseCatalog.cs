using GymCoach.Application;
using GymCoach.Application.Exercises;
using Microsoft.Extensions.Caching.Memory;
using System.Net;
using System.Net.Http.Json;

namespace GymCoach.Infrastructure.GymFit
{
	internal sealed class GymFitExerciseCatalog(HttpClient http, IMemoryCache cache) : IExerciseCatalog
	{
		private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(6);

		public async Task<SearchResult> SearchAsync(ExerciseSearchCriteria c, CancellationToken ct)
		{
			var url = BuildUrl("/v2/exercises/search", new()
			{
				["query"] = c.Query,
				["equipment"] = c.Equipment,
				["difficulty"] = c.Difficulty,
				["muscleGroup"] = c.MuscleGroup,
				["limit"] = c.Limit.ToString()
			});

			var dto = await GetCachedAsync<SearchResponseDto>(url, ct);

			return new SearchResult(dto?.Total ?? 0, (dto?.Results ?? []).Select(ToSummary).ToList());
		}

		public async Task<ExerciseDetail?> GetAsync(string idOrSlug, CancellationToken ct)
		{
			var dto = await GetCachedAsync<DetailDto>($"/v2/exercises/{Uri.EscapeDataString(idOrSlug)}", ct);

			return dto is null ? null : new ExerciseDetail(
				dto.Id, dto.Slug, dto.Name, dto.Equipment, dto.Difficulty,
				dto.PrimaryGroups ?? [], dto.SecondaryGroups ?? [],
				(dto.Instructions ?? []).OrderBy(s => s.Order).Select(s => s.Description).ToList(),
				dto.Tips ?? [],
				(dto.Alternatives ?? []).Select(ToSummary).ToList(),
				(dto.Easier ?? []).Select(ToSummary).ToList(),
				(dto.Harder ?? []).Select(ToSummary).ToList()
			);
		}

		private async Task<T?> GetCachedAsync<T>(string url, CancellationToken ct) where T : class
		{
			if (cache.TryGetValue(url, out T? hit)) return hit;

			using var response = await http.GetAsync(url, ct);
			if (response.StatusCode == HttpStatusCode.NotFound) return null;
			if (response.StatusCode == HttpStatusCode.TooManyRequests)
				throw new CatalogRateLimitedException(response.Headers.RetryAfter?.Delta);

			if (response.StatusCode == HttpStatusCode.BadRequest)
			{
				var body = await response.Content.ReadAsStringAsync(ct);
				throw new CatalogRequestException($"GymFit rejected the request ({url}): {body}");
			}
			response.EnsureSuccessStatusCode();

			var value = await response.Content.ReadFromJsonAsync<T>(ct);
			cache.Set(url, value, CacheTtl);

			return value;
		}

		private static string BuildUrl(string path, Dictionary<string, string?> query)
		{
			var parts = query.Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
				.Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value!)}");

			return $"{path}?{string.Join("&", parts)}";
		}

		private static ExerciseSummary ToSummary(SummaryDto d) =>
			new(d.Id, d.Slug, d.Name, d.Equipment, d.Difficulty, d.PrimaryGroups ?? []);
	}
}
