using System.Security.Claims;

namespace GymCoach.Application
{
	// Who is making the request. The API reads it from the access token; the MCP server from the token or, over stdio, from configuration.
	public interface ICurrentUser
	{
		Guid UserId { get; }
	}

	public static class UserClaims
	{
		// "sub" is the id of the user in Keycloak, also when the person signs in with Google
		public const string UserId = "sub";

		public static Guid? GetUserId(ClaimsPrincipal? principal)
		{
			var value = principal?.FindFirst(UserId)?.Value ?? principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

			return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
		}
	}
}
