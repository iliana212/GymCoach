using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace GymCoach.Tests.Configuration
{
	// File.Exists ignores upper and lower case on Windows and macOS, but Linux (GitHub Actions, Docker) does not.
	// These tests check that every path that points at a project or a Dockerfile uses the exact case.
	public class RepositoryPathTests
	{
		private static readonly string Root = FindRoot();

		private static string FindRoot()
		{
			var directory = new DirectoryInfo(AppContext.BaseDirectory);

			while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "GymCoach.slnx")))
				directory = directory.Parent;

			Assert.True(directory is not null, "GymCoach.slnx was not found above the test output folder");

			return directory!.FullName;
		}

		private static bool ExistsWithExactCase(string baseDirectory, string relativePath)
		{
			var current = baseDirectory;

			foreach (var segment in relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries))
			{
				if (segment == "..")
				{
					current = Directory.GetParent(current)?.FullName ?? current;
					continue;
				}

				if (segment == ".") continue;

				var found = Directory.EnumerateFileSystemEntries(current).Any(e => Path.GetFileName(e) == segment);
				if (!found) return false;

				current = Path.Combine(current, segment);
			}

			return true;
		}

		private static IEnumerable<string> Projects() =>
			Directory.EnumerateFiles(Root, "*.csproj", SearchOption.AllDirectories)
				.Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
					&& !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

		[Fact]
		public void Solution_projects_exist_with_exact_case()
		{
			var paths = XDocument.Load(Path.Combine(Root, "GymCoach.slnx")).Descendants("Project")
				.Select(p => (string)p.Attribute("Path")!).ToList();

			Assert.NotEmpty(paths);
			Assert.All(paths, path => Assert.True(ExistsWithExactCase(Root, path), $"Solution: '{path}' does not exist with that exact case"));
		}

		[Fact]
		public void Project_references_exist_with_exact_case()
		{
			Assert.All(Projects(), project =>
			{
				var references = XDocument.Load(project).Descendants("ProjectReference")
					.Select(r => (string)r.Attribute("Include")!);

				Assert.All(references, reference => Assert.True(
					ExistsWithExactCase(Path.GetDirectoryName(project)!, reference),
					$"{Path.GetFileName(project)}: '{reference}' does not exist with that exact case"));
			});
		}

		[Fact]
		public void Compose_dockerfiles_exist_with_exact_case()
		{
			var compose = File.ReadAllText(Path.Combine(Root, "docker-compose.yml"));
			var dockerfiles = Regex.Matches(compose, @"dockerfile:\s*(\S+)").Select(m => m.Groups[1].Value).ToList();

			Assert.NotEmpty(dockerfiles);
			Assert.All(dockerfiles, path => Assert.True(ExistsWithExactCase(Root, path), $"compose: '{path}' does not exist with that exact case"));
		}

		[Fact]
		public void Dockerfile_copies_exist_with_exact_case()
		{
			var dockerfiles = Directory.EnumerateFiles(Root, "Dockerfile", SearchOption.AllDirectories)
				.Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).ToList();

			Assert.NotEmpty(dockerfiles);
			Assert.All(dockerfiles, dockerfile =>
			{
				var copies = Regex.Matches(File.ReadAllText(dockerfile), @"^COPY\s+(\S+\.csproj)\s", RegexOptions.Multiline)
					.Select(m => m.Groups[1].Value);

				Assert.All(copies, path => Assert.True(ExistsWithExactCase(Root, path),
					$"{Path.GetRelativePath(Root, dockerfile)}: COPY '{path}' does not exist with that exact case"));
			});
		}
	}
}
