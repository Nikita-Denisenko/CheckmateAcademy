using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;

namespace CheckmateAcademy.Infrastructure.Mappers
{
    public static class UserTaskProgressMapper
    {
        public static UserTaskProgressData ToData(
            UserTaskProgress progress)
        {
            ArgumentNullException.ThrowIfNull(progress);

            var position = progress.CurrentBoard.Position;

            var fenPosition = new FenPosition(
                progress.CurrentBoard.CreateSetup(),
                position.SideToMove,
                GetCastlingAvailability(position.CastlingRights),
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);

            return new UserTaskProgressData
            {
                UserId = progress.UserId,
                TaskId = progress.TaskId,
                CurrentFen = FenConverter.ToFen(fenPosition),
                Status = progress.Status.ToString(),
                AttemptsCount = progress.AttemptsCount,
                CurrentMoveIndex = progress.CurrentMoveIndex,
                CompletedAt = progress.CompletedAt
            };
        }

        public static UserTaskProgress ToDomain(
            UserTaskProgressData data,
            ChessTask task)
        {
            ArgumentNullException.ThrowIfNull(data);
            ArgumentNullException.ThrowIfNull(task);

            if (data.TaskId != task.Id)
            {
                throw new ArgumentException(
                    "Task ID does not match progress data.",
                    nameof(task));
            }

            var fenPosition = FenConverter.FromFen(data.CurrentFen);

            var castlingRights = GetCastlingRights(
                fenPosition.CastlingAvailability);

            var position = new ChessPosition(
                fenPosition.SideToMove,
                castlingRights,
                fenPosition.EnPassantTarget,
                fenPosition.HalfmoveClock,
                fenPosition.FullmoveNumber);

            var board = new ChessBoard(
                fenPosition.Setup,
                position);

            var status = Enum.Parse<TaskProgressStatus>(
                data.Status,
                true);

            return UserTaskProgress.Restore(
                data.UserId,
                task,
                board,
                data.AttemptsCount,
                data.CurrentMoveIndex,
                status,
                data.CompletedAt);
        }

        private static string GetCastlingAvailability(
            CastlingRights rights)
        {
            var result = new System.Text.StringBuilder();

            if (rights.HasFlag(CastlingRights.WhiteKingSide))
                result.Append('K');

            if (rights.HasFlag(CastlingRights.WhiteQueenSide))
                result.Append('Q');

            if (rights.HasFlag(CastlingRights.BlackKingSide))
                result.Append('k');

            if (rights.HasFlag(CastlingRights.BlackQueenSide))
                result.Append('q');

            return result.Length == 0 ? "-" : result.ToString();
        }

        private static CastlingRights GetCastlingRights(string availability)
        {
            var rights = CastlingRights.None;

            if (availability.Contains('K'))
                rights |= CastlingRights.WhiteKingSide;

            if (availability.Contains('Q'))
                rights |= CastlingRights.WhiteQueenSide;

            if (availability.Contains('k'))
                rights |= CastlingRights.BlackKingSide;

            if (availability.Contains('q'))
                rights |= CastlingRights.BlackQueenSide;

            return rights;
        }
    }
}
