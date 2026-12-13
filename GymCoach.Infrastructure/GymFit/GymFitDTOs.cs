namespace GymCoach.Infrastructure.GymFit
{
	internal sealed record SearchResponseDto(int Total, List<SummaryDto>? Results);

	internal sealed record SummaryDto(string Id, string? Slug, string Name, string? Equipment, string? Difficulty, List<string>? PrimaryGroups);
	
	internal sealed record StepDto(int Order, string Description);
	
	internal sealed record DetailDto(string Id, string? Slug, string Name, string? Equipment,
		string? Difficulty, List<string>? PrimaryGroups, List<string>? SecondaryGroups,
		List<StepDto>? Instructions, List<string>? Tips, List<SummaryDto>? Alternatives,
		List<SummaryDto>? Easier, List<SummaryDto>? Harder);
}
