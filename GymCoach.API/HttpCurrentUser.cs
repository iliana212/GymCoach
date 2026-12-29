using GymCoach.Application;

namespace GymCoach.API
{
	internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
	{
		public Guid UserId => UserClaims.GetUserId(accessor.HttpContext?.User) ?? throw new UnauthenticatedException();
	}
}
