namespace GymCoach.Application.Routines
{
	public sealed class CreateRoutineUseCase(GenerateRoutineUseCase generate, IRoutineRepository repository)
	{
		public async Task<StoredRoutine> ExecuteAsync(GenerateRoutineRequest request, CancellationToken ct)
		{
			var routine = await generate.ExecuteAsync(request, ct);
			return await repository.AddAsync(routine, ct);
		}
	}
}
