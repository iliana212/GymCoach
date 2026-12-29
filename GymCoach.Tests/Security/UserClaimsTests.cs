using GymCoach.Application;
using GymCoach.MCP;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace GymCoach.Tests.Security
{
	public class UserClaimsTests
	{
		private static ClaimsPrincipal With(string type, string value) =>
			new(new ClaimsIdentity([new Claim(type, value)], "test"));

		[Fact]
		public void Reads_the_sub_claim()
		{
			var id = Guid.NewGuid();

			Assert.Equal(id, UserClaims.GetUserId(With("sub", id.ToString())));
		}

		[Fact]
		public void Accepts_the_mapped_name_identifier_claim()
		{
			var id = Guid.NewGuid();

			Assert.Equal(id, UserClaims.GetUserId(With(ClaimTypes.NameIdentifier, id.ToString())));
		}

		[Theory]
		[InlineData("not-a-guid")]
		[InlineData("00000000-0000-0000-0000-000000000000")]
		public void Invalid_or_empty_ids_are_not_a_user(string value)
		{
			Assert.Null(UserClaims.GetUserId(With("sub", value)));
		}

		[Fact]
		public void No_principal_is_not_a_user()
		{
			Assert.Null(UserClaims.GetUserId(null));
		}

		[Fact]
		public void Http_user_comes_from_the_request_principal()
		{
			var id = Guid.NewGuid();
			var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = With("sub", id.ToString()) } };

			Assert.Equal(id, new HttpCurrentUser(accessor).UserId);
		}

		[Fact]
		public void Http_user_without_a_token_is_unauthenticated()
		{
			var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };

			Assert.Throws<UnauthenticatedException>(() => new HttpCurrentUser(accessor).UserId);
		}
	}
}
