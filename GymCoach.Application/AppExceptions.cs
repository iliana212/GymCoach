namespace GymCoach.Application
{
	public abstract class AppException(string code, params object[] args) : Exception(code)
	{
		public string Code { get; } = code;
		public object[] Args { get; } = args;
	}

	public sealed class InvalidExerciseFilterException(string field, string value, string allowed) : AppException("invalid_filter", field, value, allowed)
	{
		public string Field { get; } = field;
		public string Value { get; } = value;
		public string Allowed { get; } = allowed;
	}

	public sealed class InvalidRoutineRequestException(string field, int min, int max) : AppException("invalid_range", field, min, max);

	public sealed class NotEnoughExercisesException() : AppException("not_enough_exercises");

	public sealed class RoutineGenerationException(IReadOnlyList<string> errors) : AppException("routine_generation_failed")
	{
		public IReadOnlyList<string> Errors { get; } = errors;
	}

	public sealed class CatalogRateLimitedException(TimeSpan? retryAfter) : AppException("catalog_rate_limited")
	{
		public TimeSpan? RetryAfter { get; } = retryAfter;
	}

	public sealed class CatalogRequestException(string detail) : AppException("catalog_request_rejected")
	{
		public string Detail { get; } = detail;
	}

	public sealed class RoutineNotFoundException(Guid id) : AppException("routine_not_found", id);

	public sealed class SessionNotFoundException(Guid id) : AppException("session_not_found", id);

	public sealed class UnauthenticatedException() : AppException("unauthenticated");

	public sealed class InvalidSessionException(IReadOnlyList<string> errors) : AppException("invalid_session")
	{
		public IReadOnlyList<string> Errors { get; } = errors;
	}
}
