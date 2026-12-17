using GymCoach.Application.Coach;
using GymCoach.Application.Exercises;
using GymCoach.Application.Routines;
using GymCoach.Application.Sessions;
using Microsoft.Extensions.DependencyInjection;

namespace GymCoach.Application
{
	public static class DependencyInjection
	{
		public static IServiceCollection AddApplicationServices(this IServiceCollection services)
		{
			services.AddScoped<SearchExercisesUseCase>();
			services.AddScoped<CoachTools>();
			services.AddScoped<GenerateRoutineUseCase>();
			services.AddScoped<CreateRoutineUseCase>();
			services.AddScoped<LogSessionUseCase>();
			services.AddScoped<GetLastExercisePerformanceUseCase>();
			services.AddSingleton(TimeProvider.System);

			return services;
		}
	}
}
