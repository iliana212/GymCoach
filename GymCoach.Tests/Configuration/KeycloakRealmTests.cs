using System.Text.Json;
using System.Text.RegularExpressions;

namespace GymCoach.Tests.Configuration
{
	// Tests that watch the configuration: the realm that Keycloak imports, the compose file and .env.example
	public class KeycloakRealmTests
	{
		private static string RepoFile(params string[] path)
		{
			var directory = new DirectoryInfo(AppContext.BaseDirectory);

			while (directory is not null && !File.Exists(Path.Combine(path.Prepend(directory.FullName).ToArray())))
				directory = directory.Parent;

			Assert.True(directory is not null, $"{Path.Combine(path)} was not found above the test output folder");

			return Path.Combine(path.Prepend(directory!.FullName).ToArray());
		}

		private static readonly JsonElement Realm = JsonDocument.Parse(File.ReadAllText(RepoFile("keycloak", "realm-gymcoach.json"))).RootElement.Clone();

		private static JsonElement Client() =>
			Realm.GetProperty("clients").EnumerateArray().Single(c => c.GetProperty("clientId").GetString() == "gymcoach-api");

		private static IEnumerable<JsonElement> Users() => Realm.GetProperty("users").EnumerateArray();

		[Fact]
		public void Realm_is_named_gymcoach_and_the_default_role_matches()
		{
			Assert.Equal("gymcoach", Realm.GetProperty("realm").GetString());
			Assert.Equal("default-roles-gymcoach", Realm.GetProperty("defaultRole").GetProperty("name").GetString());
			Assert.All(Users(), u => Assert.Contains("default-roles-gymcoach",
				u.GetProperty("realmRoles").EnumerateArray().Select(r => r.GetString())));
		}

		[Fact]
		public void Client_requires_pkce_and_has_no_wildcard_origins_or_redirects()
		{
			var client = Client();
			var origins = client.GetProperty("webOrigins").EnumerateArray().Select(x => x.GetString()).ToList();
			var redirects = client.GetProperty("redirectUris").EnumerateArray().Select(x => x.GetString()).ToList();

			Assert.Equal("S256", client.GetProperty("attributes").GetProperty("pkce.code.challenge.method").GetString());
			Assert.DoesNotContain("*", origins);
			Assert.DoesNotContain("*", redirects);
			Assert.NotEmpty(redirects);
		}

		[Fact]
		public void Client_puts_the_api_audience_in_the_token()
		{
			var mappers = Client().GetProperty("protocolMappers").EnumerateArray().Select(m => m.GetProperty("config")).ToList();

			Assert.Contains(mappers, c => c.TryGetProperty("included.client.audience", out var aud) && aud.GetString() == "gymcoach-api");
		}

		[Fact]
		public void There_are_two_demo_users_with_a_permanent_password()
		{
			var users = Users().ToList();

			Assert.Equal(2, users.Count);
			Assert.All(users, user =>
			{
				Assert.True(Guid.TryParse(user.GetProperty("id").GetString(), out _));
				Assert.True(user.GetProperty("enabled").GetBoolean());

				var credential = Assert.Single(user.GetProperty("credentials").EnumerateArray());
				Assert.Equal("password", credential.GetProperty("type").GetString());
				Assert.False(credential.GetProperty("temporary").GetBoolean());
			});
		}

		[Fact]
		public void Compose_and_the_realm_agree_on_the_realm_name()
		{
			var compose = File.ReadAllText(RepoFile("docker-compose.yml"));

			Assert.Contains("realms/gymcoach", compose);
			Assert.DoesNotContain("realms/AppuntaMed", compose);
		}

		[Fact]
		public void Env_example_documents_every_variable_of_the_compose()
		{
			var compose = File.ReadAllText(RepoFile("docker-compose.yml"));
			var example = File.ReadAllText(RepoFile(".env.example"));

			var used = Regex.Matches(compose, @"\$\{([A-Z][A-Z0-9_]*)").Select(m => m.Groups[1].Value).Distinct();

			Assert.All(used, name => Assert.Contains(name, example));
		}
	}
}
