using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Domain.Entities;

public class UserExerciseProgress
{
    public int UserId { get; private set; }
    public int ExerciseId { get; private set; }
    public Exercise Exercise { get; private set; }
    public ChessBoard CurrentBoard { get; private set; }
    public int CurrentMoveIndex { get; private set; }
    public int AttemptsCount { get; private set; }
    public ExerciseProgressStatus Status { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    protected UserExerciseProgress()
    {
        Exercise = null!;
        CurrentBoard = null!;
    }

    public static UserExerciseProgress Restore(
        int userId,
        Exercise exercise,
        ChessBoard currentBoard,
        int attemptsCount,
        ExerciseProgressStatus status,
        DateTime startedAt,
        DateTime? completedAt,
        int currentMoveIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        ArgumentNullException.ThrowIfNull(currentBoard);

        if (attemptsCount < 1)
            throw new ArgumentOutOfRangeException(nameof(attemptsCount));

        if (currentMoveIndex < 0 || currentMoveIndex > exercise.Solution.Count)
            throw new ArgumentOutOfRangeException(nameof(currentMoveIndex));

        return new UserExerciseProgress
        {
            UserId = userId,
            ExerciseId = exercise.Id,
            Exercise = exercise,
            CurrentBoard = currentBoard,
            CurrentMoveIndex = currentMoveIndex,
            AttemptsCount = attemptsCount,
            Status = status,
            StartedAt = startedAt,
            CompletedAt = completedAt
        };
    }

    public UserExerciseProgress(int userId, Exercise exercise)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        UserId = userId;
        Exercise = exercise;
        ExerciseId = exercise.Id;
        CurrentBoard = new ChessBoard(exercise.StartPosition);
        CurrentMoveIndex = 0;
        AttemptsCount = 1;
        Status = ExerciseProgressStatus.InProgress;
        StartedAt = DateTime.UtcNow;
    }

    public void AdvanceMove()
    {
        if (CurrentMoveIndex >= Exercise.Solution.Count)
            throw new InvalidOperationException("The exercise solution is already completed.");

        CurrentMoveIndex++;
    }

    public void StartNewAttempt()
    {
        CurrentBoard = new ChessBoard(Exercise.StartPosition);
        CurrentMoveIndex = 0;
        AttemptsCount++;
        Status = ExerciseProgressStatus.InProgress;
        CompletedAt = null;
    }

    public void Complete()
    {
        if (Status == ExerciseProgressStatus.Completed)
            return;

        Status = ExerciseProgressStatus.Completed;
        CompletedAt = DateTime.UtcNow;
    }
}
