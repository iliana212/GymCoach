using GymCoach.Application;
using ModelContextProtocol;

namespace GymCoach.MCP.Tools
{
	// The SDK hides exception messages unless they are McpException. Application errors are
	// translated so the model can read them and correct itself. English, like the tool descriptions.
	internal static class ToolErrors
	{
		public static async Task<T> RunAsync<T>(Func<Task<T>> action)
		{
			try
			{
				return await action();
			}
			catch (AppException ex)
			{
				throw new McpException(Describe(ex));
			}
		}

		private static string Describe(AppException ex) => ex switch
		{
			RoutineNotFoundException => $"Routine '{ex.Args[0]}' does not exist. Call list_routines to get valid ids.",
			InvalidSessionException s => $"Invalid session: {string.Join(" ", s.Errors)}",
			InvalidExerciseFilterException f => $"Invalid value '{f.Value}' for '{f.Field}'. Allowed values: {f.Allowed}.",
			UnauthenticatedException => "Not authenticated. The access token is missing or invalid.",
			CatalogRateLimitedException => "The exercise catalog rate limit was reached. Try again later.",
			CatalogRequestException => "The exercise catalog rejected the request.",
			_ => $"The operation failed ({ex.Code})."
		};
	}
}
