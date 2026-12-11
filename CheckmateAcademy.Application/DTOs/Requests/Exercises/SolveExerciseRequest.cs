namespace CheckmateAcademy.Application.DTOs.Requests.Exercises;

public record SolveExerciseRequest
{
    public int ExerciseId { get; init; }
    public string Move { get; init; } = string.Empty;
}
