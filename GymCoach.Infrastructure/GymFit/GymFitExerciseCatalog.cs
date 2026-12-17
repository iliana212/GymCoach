using GymCoach.Application;
using GymCoach.Application.Exercises;
using Microsoft.Extensions.Caching.Hybrid;
using System.Net;
using System.Net.Http.Json;

namespace GymCoach.Infrastructure.GymFit
{
	internal sealed class GymFitExerciseCatalog(HttpClient http, HybridCache cache) : IExerciseCatalog
	{
		// Change the version when the DTOs change: Redis entries survive restarts and deployments
		private const string KeyPrefix = "gymfit:v1:";

		private static readonly HybridCacheEntryOptions CacheOptions = new()
		{
			Expiration = TimeSpan.FromHours(6),             // Redis
			LocalCacheExpiration = TimeSpan.FromMinutes(30) // memory of each process
		};

		// HybridCache also caches null, so "not found" travels as an exception to stay out of the cache
		private sealed class NotFoundInCatalog : Exception;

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
			try
			{
				// Concurrent requests for the same key share a single call to GymFit
				return await cache.GetOrCreateAsync(KeyPrefix + url,
					async token => await FetchAsync<T>(url, token), CacheOptions, cancellationToken: ct);
			}
			catch (NotFoundInCatalog)
			{
				return null;
			}
		}

		private async Task<T> FetchAsync<T>(string url, CancellationToken ct) where T : class
		{
			using var response = await http.GetAsync(url, ct);
			if (response.StatusCode == HttpStatusCode.NotFound) throw new NotFoundInCatalog();
			if (response.StatusCode == HttpStatusCode.TooManyRequests)
				throw new CatalogRateLimitedException(response.Headers.RetryAfter?.Delta);

			if (response.StatusCode == HttpStatusCode.BadRequest)
			{
				var body = await response.Content.ReadAsStringAsync(ct);
				throw new CatalogRequestException($"GymFit rejected the request ({url}): {body}");
			}
			response.EnsureSuccessStatusCode();

			return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new NotFoundInCatalog();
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
