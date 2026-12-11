namespace CheckmateAcademy.Application.DTOs.Responses.Exercises;

public record SolveExerciseResponse
{
    public string Fen { get; init; } = string.Empty;
    public bool IsCorrect { get; init; }
    public bool IsCompleted { get; init; }
    public int ReceivedPoints { get; init; }
    public string Message { get; init; } = string.Empty;
}
