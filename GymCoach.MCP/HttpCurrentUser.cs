using GymCoach.Application;

namespace GymCoach.MCP
{
	// Streamable HTTP: the user is the one in the access token
	public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
	{
		public Guid UserId => UserClaims.GetUserId(accessor.HttpContext?.User) ?? throw new UnauthenticatedException();
	}

	// stdio: the client starts the server as its own process, so the user comes from configuration
	public sealed record ConfiguredCurrentUser(Guid UserId) : ICurrentUser;
}
