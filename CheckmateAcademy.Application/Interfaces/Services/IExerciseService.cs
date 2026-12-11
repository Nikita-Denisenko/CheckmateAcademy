using CheckmateAcademy.Application.DTOs.Requests.Exercises;
using CheckmateAcademy.Application.DTOs.Responses.Exercises;

namespace CheckmateAcademy.Application.Interfaces.Services;

public interface IExerciseService
{
    Task<SolveExerciseResponse> SolveExerciseAsync(
        SolveExerciseRequest request,
        CancellationToken ct);
}
