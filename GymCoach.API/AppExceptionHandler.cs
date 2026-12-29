using GymCoach.Application;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Localization;

namespace GymCoach.API
{
	internal sealed class AppExceptionHandler(IStringLocalizer<ApiMessages> localizer, IProblemDetailsService problems)
	: IExceptionHandler
	{
		public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception exception, CancellationToken ct)
		{
			if (exception is not AppException app) return false;

			var status = app switch
			{
				InvalidExerciseFilterException or InvalidRoutineRequestException or InvalidSessionException
					=> StatusCodes.Status400BadRequest,
				UnauthenticatedException => StatusCodes.Status401Unauthorized,
				RoutineNotFoundException or SessionNotFoundException => StatusCodes.Status404NotFound,
				NotEnoughExercisesException or RoutineGenerationException => StatusCodes.Status422UnprocessableEntity,
				CatalogRequestException => StatusCodes.Status502BadGateway,
				CatalogRateLimitedException => StatusCodes.Status503ServiceUnavailable,
				_ => StatusCodes.Status500InternalServerError
			};

			ctx.Response.StatusCode = status;

			var context = new ProblemDetailsContext
			{
				HttpContext = ctx,
				ProblemDetails =
				{
					Status = status,
					Detail = localizer[app.Code, app.Args].Value,
					Extensions = { ["code"] = app.Code }
				}
			};

			var errors = app switch
			{
				RoutineGenerationException g => g.Errors,
				InvalidSessionException s => s.Errors,
				_ => null
			};
			if (errors is not null) context.ProblemDetails.Extensions["errors"] = errors;

			return await problems.TryWriteAsync(context);
		}
	}
}
