namespace CheckmateAcademy.Application.DataModels;

public record UserExerciseProgressData
{
    public int UserId { get; set; }
    public int ExerciseId { get; set; }

    public List<PieceSetupData> CurrentBoard { get; set; } = [];

    public ChessPositionData CurrentPosition { get; set; } = new();

    public string? LastMoveSan { get; set; }

    public int AttemptsCount { get; set; }
    public string Status { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int CurrentMoveIndex { get; set; }
}


