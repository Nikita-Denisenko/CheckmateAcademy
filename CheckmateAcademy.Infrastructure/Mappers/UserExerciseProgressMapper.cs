using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class UserExerciseProgressMapper
{
    public static UserExerciseProgressData ToData(
        UserExerciseProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        ChessPosition position = progress.CurrentBoard.Position;

        return new UserExerciseProgressData
        {
            UserId = progress.UserId,
            ExerciseId = progress.ExerciseId,

            CurrentBoard = progress.CurrentBoard.Pieces
                .Select(piece => new PieceSetupData
                {
                    Type = piece switch
                    {
                        Pawn => PieceType.Pawn.ToString(),
                        Rook => PieceType.Rook.ToString(),
                        Knight => PieceType.Knight.ToString(),
                        Bishop => PieceType.Bishop.ToString(),
                        Queen => PieceType.Queen.ToString(),
                        King => PieceType.King.ToString(),
                        _ => throw new InvalidOperationException(
                            $"Unsupported chess piece type: {piece.GetType().Name}")
                    },
                    Color = piece.Color.ToString(),
                    Row = piece.Position.Row,
                    Column = piece.Position.Column,
                    HasMoved = piece.HasMoved
                })
                .ToList(),

            CurrentPosition = new ChessPositionData
            {
                SideToMove = position.SideToMove.ToString(),
                CastlingRights = position.CastlingRights.ToString(),
                EnPassantTargetRow = position.EnPassantTarget?.Row,
                EnPassantTargetColumn = position.EnPassantTarget?.Column,
                HalfmoveClock = position.HalfmoveClock,
                FullmoveNumber = position.FullmoveNumber
            },

            LastMoveSan = null,
            AttemptsCount = progress.AttemptsCount,
            CurrentMoveIndex = progress.CurrentMoveIndex,
            Status = progress.Status.ToString(),
            StartedAt = progress.StartedAt,
            CompletedAt = progress.CompletedAt
        };
    }

    public static UserExerciseProgress ToDomain(
        UserExerciseProgressData data,
        Exercise exercise)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(exercise);
        ArgumentNullException.ThrowIfNull(data.CurrentBoard);
        ArgumentNullException.ThrowIfNull(data.CurrentPosition);

        if (data.ExerciseId != exercise.Id)
        {
            throw new ArgumentException(
                "Exercise ID does not match progress data.",
                nameof(exercise));
        }

        List<PieceSetup> pieces = data.CurrentBoard
            .Select(piece => new PieceSetup
            {
                Type = Enum.Parse<PieceType>(
                    piece.Type,
                    ignoreCase: true),

                Color = Enum.Parse<Color>(
                    piece.Color,
                    ignoreCase: true),

                Position = new BoardPosition(
                    piece.Row,
                    piece.Column),

                HasMoved = piece.HasMoved
            })
            .ToList();

        var setup = new ChessBoardSetup(pieces);

        BoardPosition? enPassantTarget = null;

        bool hasEnPassantRow =
            data.CurrentPosition.EnPassantTargetRow.HasValue;

        bool hasEnPassantColumn =
            data.CurrentPosition.EnPassantTargetColumn.HasValue;

        if (hasEnPassantRow != hasEnPassantColumn)
        {
            throw new InvalidOperationException(
                "En passant target must contain both row and column.");
        }

        if (hasEnPassantRow)
        {
            enPassantTarget = new BoardPosition(
                data.CurrentPosition.EnPassantTargetRow!.Value,
                data.CurrentPosition.EnPassantTargetColumn!.Value);
        }

        var position = new ChessPosition(
            Enum.Parse<Color>(
                data.CurrentPosition.SideToMove,
                ignoreCase: true),

            Enum.Parse<CastlingRights>(
                data.CurrentPosition.CastlingRights,
                ignoreCase: true),

            enPassantTarget,
            data.CurrentPosition.HalfmoveClock,
            data.CurrentPosition.FullmoveNumber);

        var board = new ChessBoard(setup, position);

        ExerciseProgressStatus status =
            Enum.Parse<ExerciseProgressStatus>(
                data.Status,
                ignoreCase: true);

        return UserExerciseProgress.Restore(
            data.UserId,
            exercise,
            board,
            data.AttemptsCount,
            status,
            data.StartedAt,
            data.CompletedAt,
            data.CurrentMoveIndex);
    }
}
