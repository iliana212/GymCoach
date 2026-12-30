using GymCoach.Application.Coach;
using Microsoft.Extensions.AI;
using System.Globalization;

namespace GymCoach.API.Endpoints
{
	public static class CoachEndpoints
	{
		public static void MapCoachEndpoints(this WebApplication app)
		{
			app.MapPost("/api/coach/chat", async (ChatRequest req, IChatClient chat, CoachTools tools, CancellationToken ct) =>
			{
				var messages = new List<ChatMessage>
				{
					new(ChatRole.System, CoachPrompts.For(CurrentLanguage())),
					new(ChatRole.User, req.Message)
				};
				var response = await chat.GetResponseAsync(messages, new ChatOptions { Tools = tools.AsAITools() }, ct);
				var toolCalls = response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>()
					.Select(c => new { c.Name, c.Arguments });

				return Results.Ok(new { reply = response.Text, toolCalls });
			}).RequireRateLimiting(ApiRateLimiting.Ai);


			app.MapGet("/api/coach/ping", async (IChatClient chat, CancellationToken ct) =>
			{
				var r = await chat.GetResponseAsync("Di hola en una frase", cancellationToken: ct);
				return Results.Ok(r.Text);
			}).RequireRateLimiting(ApiRateLimiting.Ai);
		}

		private static string CurrentLanguage()
		{
			return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? "Spanish" : "English";
		}

		record ChatRequest(string Message);
	}
}
