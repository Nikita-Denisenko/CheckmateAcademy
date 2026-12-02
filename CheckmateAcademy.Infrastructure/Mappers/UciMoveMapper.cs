
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class UciMoveMapper
{
    public static Move? ToDomain(string uciMove, ChessBoard board)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uciMove);
        ArgumentNullException.ThrowIfNull(board);

        if (uciMove is "0000" or "(none)")
            return null;

        if (uciMove.Length is not (4 or 5))
        {
            throw new ArgumentException(
                "Invalid UCI move format.",
                nameof(uciMove));
        }

        char fromFile = uciMove[0];
        char fromRank = uciMove[1];
        char toFile = uciMove[2];
        char toRank = uciMove[3];

        if (fromFile is < 'a' or > 'h' ||
            toFile is < 'a' or > 'h' ||
            fromRank is < '1' or > '8' ||
            toRank is < '1' or > '8')
        {
            throw new ArgumentException(
                "Invalid UCI move coordinates.",
                nameof(uciMove));
        }

        var from = new BoardPosition(
            8 - (fromRank - '0'),
            fromFile - 'a' + 1);

        var to = new BoardPosition(
            8 - (toRank - '0'),
            toFile - 'a' + 1);

        Piece? piece = board.GetPieceAt(from);

        if (piece is null)
        {
            throw new InvalidOperationException(
                "No piece exists at the UCI move origin.");
        }

        if (piece.Color != board.Position.SideToMove)
        {
            throw new InvalidOperationException(
                "The UCI move belongs to the wrong side.");
        }

        PieceType? promotion = null;

        if (uciMove.Length == 5)
        {
            promotion = char.ToLowerInvariant(uciMove[4]) switch
            {
                'q' => PieceType.Queen,
                'r' => PieceType.Rook,
                'b' => PieceType.Bishop,
                'n' => PieceType.Knight,
                _ => throw new ArgumentException(
                    "Invalid UCI promotion piece.",
                    nameof(uciMove))
            };
        }

        MoveType moveType = MoveType.Normal;

        if (piece is King && Math.Abs(from.Column - to.Column) == 2)
        {
            moveType = MoveType.Castling;
        }
        else if (
            piece is Pawn &&
            from.Column != to.Column &&
            board.GetPieceAt(to) is null &&
            board.Position.EnPassantTarget == to)
        {
            moveType = MoveType.EnPassant;
        }

        return new Move(from, to, moveType, promotion);
    }
}

