using GymCoach.Domain.Sessions;

namespace GymCoach.Tests.Application.Sessions
{
	public class SessionRulesTests
	{
		private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

		private static WorkoutSession Session(params LoggedSet[] sets) => new(Now, null, null, null, sets);

		[Fact]
		public void Valid_session_has_no_errors() =>
			Assert.Empty(SessionRules.Validate(Session(
				new LoggedSet("push-up", 1, 10, null, null),
				new LoggedSet("plank", 1, null, 45, null)), Now));

		[Fact]
		public void Future_date_is_rejected() =>
			Assert.Contains(SessionRules.Validate(
				Session(new LoggedSet("push-up", 1, 10, null, null)) with { PerformedAt = Now.AddDays(1) }, Now),
				e => e.Contains("future"));

		[Fact]
		public void Set_with_reps_and_duration_is_rejected() =>
			Assert.Contains(SessionRules.Validate(Session(new LoggedSet("plank", 1, 10, 45, null)), Now),
				e => e.Contains("either reps"));

		[Fact]
		public void Empty_session_is_rejected() =>
			Assert.NotEmpty(SessionRules.Validate(Session(), Now));

		[Theory]
		[InlineData(-1)]
		[InlineData(501)]
		public void Weight_out_of_range_is_rejected(int kg) =>
			Assert.Contains(SessionRules.Validate(Session(new LoggedSet("push-up", 1, 10, null, kg)), Now),
				e => e.Contains("weightKg"));
	}
}