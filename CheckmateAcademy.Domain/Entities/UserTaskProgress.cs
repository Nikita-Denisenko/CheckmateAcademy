
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities
{
    public class UserTaskProgress
    {
        public int UserId { get; private set; }
        public int TaskId { get; private set; }
        public ChessTask Task { get; private set; }
        public ChessBoard CurrentBoard { get; private set; }
        public int AttemptsCount { get; private set; }
        public int CurrentMoveIndex { get; private set; }
        public TaskProgressStatus Status { get; private set; }
        public DateTime? CompletedAt { get; private set; }

        protected UserTaskProgress()
        {
            Task = null!;
            CurrentBoard = null!;
        }

        public UserTaskProgress(int userId, ChessTask task)
        {
            ArgumentNullException.ThrowIfNull(task);

            if (userId <= 0)
                throw new ArgumentOutOfRangeException(nameof(userId));

            UserId = userId;
            TaskId = task.Id;
            Task = task;

            CurrentBoard = CloneBoard(task.StartPosition);

            AttemptsCount = 1;
            CurrentMoveIndex = 0;
            Status = TaskProgressStatus.InProgress;
        }

        public static UserTaskProgress Restore(
            int userId,
            ChessTask task,
            ChessBoard currentBoard,
            int attemptsCount,
            int currentMoveIndex,
            TaskProgressStatus status,
            DateTime? completedAt)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(currentBoard);

            if (userId <= 0)
                throw new ArgumentOutOfRangeException(nameof(userId));

            if (attemptsCount < 1)
                throw new ArgumentOutOfRangeException(nameof(attemptsCount));

            if (currentMoveIndex < 0 || currentMoveIndex > task.Solution.Count)
                throw new ArgumentOutOfRangeException(nameof(currentMoveIndex));

            if (!Enum.IsDefined(status))
                throw new ArgumentOutOfRangeException(nameof(status));

            if (status == TaskProgressStatus.Completed &&
                currentMoveIndex != task.Solution.Count)
            {
                throw new ArgumentException(
                    "Completed progress must contain all solution moves.",
                    nameof(currentMoveIndex));
            }

            return new UserTaskProgress
            {
                UserId = userId,
                TaskId = task.Id,
                Task = task,
                CurrentBoard = currentBoard,
                AttemptsCount = attemptsCount,
                CurrentMoveIndex = currentMoveIndex,
                Status = status,
                CompletedAt = completedAt
            };
        }

        public void StartNewAttempt()
        {
            CurrentBoard = CloneBoard(Task.StartPosition);

            AttemptsCount++;
            CurrentMoveIndex = 0;
            Status = TaskProgressStatus.InProgress;
            CompletedAt = null;
        }

        public void AdvanceMove()
        {
            if (Status == TaskProgressStatus.Completed)
                throw new InvalidOperationException(
                    "Completed task progress cannot be advanced.");

            if (CurrentMoveIndex >= Task.Solution.Count)
                throw new InvalidOperationException(
                    "All solution moves have already been completed.");

            CurrentMoveIndex++;
        }

        public void Complete()
        {
            if (Status == TaskProgressStatus.Completed)
                return;

            if (CurrentMoveIndex != Task.Solution.Count)
                throw new InvalidOperationException(
                    "Task cannot be completed before all solution moves are made.");

            Status = TaskProgressStatus.Completed;
            CompletedAt = DateTime.UtcNow;
        }

        private static ChessBoard CloneBoard(ChessBoard board)
        {
            return new ChessBoard(board.CreateSetup(), board.Position);
        }
    }
}
