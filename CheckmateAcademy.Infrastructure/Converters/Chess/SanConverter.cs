
using System.Text;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Infrastructure.Converters.Chess;

public static class SanConverter
{
    public static string ToSan(
        Move move,
        ChessBoard board,
        string? suffix = null)
    {
        ArgumentNullException.ThrowIfNull(move);
        ArgumentNullException.ThrowIfNull(board);

        var piece = board.GetPieceAt(move.From);

        if (piece is null)
            throw new InvalidOperationException(
                $"No piece found at {move.From}.");

        if (move.Type == MoveType.Castling)
        {
            return move.To.Column > move.From.Column
                ? "O-O"
                : "O-O-O";
        }

        var capturedPiece = board.GetPieceAt(move.To);

        bool isCapture = capturedPiece is not null ||
            move.Type == MoveType.EnPassant;

        var notation = new StringBuilder();

        notation.Append(GetPieceSymbol(piece));

        if (piece is Pawn && isCapture)
            notation.Append((char)('a' + move.From.Column - 1));

        if (piece is not Pawn)
            AppendDisambiguation(notation, move, piece, board);

        if (isCapture)
            notation.Append('x');

        notation.Append(FenConverter.ToSquare(move.To));

        if (move.Promotion.HasValue)
        {
            notation.Append('=');
            notation.Append(GetPieceSymbol(move.Promotion.Value));
        }

        if (!string.IsNullOrWhiteSpace(suffix))
        {
            if (suffix is not ("+" or "#"))
                throw new ArgumentException(
                    "Suffix must be '+' or '#'.",
                    nameof(suffix));

            notation.Append(suffix);
        }

        return notation.ToString();
    }

    public static string ToRussianNotation(string san)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(san);

        if (san.StartsWith("O-O", StringComparison.Ordinal))
            return san;

        string russianSymbol = san[0] switch
        {
            'K' => "Кр",
            'Q' => "Ф",
            'R' => "Л",
            'B' => "С",
            'N' => "К",
            _ => string.Empty
        };

        if (russianSymbol.Length == 0)
            return san;

        return russianSymbol + san[1..];
    }

    private static void AppendDisambiguation(
        StringBuilder notation,
        Move move,
        Piece movingPiece,
        ChessBoard board)
    {
        var alternatives = board.GetLegalMoves()
            .Where(candidate =>
                candidate.From != move.From &&
                candidate.To == move.To)
            .Select(candidate => board.GetPieceAt(candidate.From))
            .Where(piece =>
                piece is not null &&
                piece.GetType() == movingPiece.GetType() &&
                piece.Color == movingPiece.Color)
            .ToList();

        if (alternatives.Count == 0)
            return;

        bool sameFileExists = alternatives.Any(piece =>
            piece!.Position.Column == move.From.Column);

        bool sameRankExists = alternatives.Any(piece =>
            piece!.Position.Row == move.From.Row);

        if (!sameFileExists)
        {
            notation.Append(
                (char)('a' + move.From.Column - 1));
        }
        else if (!sameRankExists)
        {
            notation.Append(9 - move.From.Row);
        }
        else
        {
            notation.Append(
                (char)('a' + move.From.Column - 1));

            notation.Append(9 - move.From.Row);
        }
    }

    private static string GetPieceSymbol(Piece piece)
    {
        return piece switch
        {
            King => "K",
            Queen => "Q",
            Rook => "R",
            Bishop => "B",
            Knight => "N",
            Pawn => string.Empty,
            _ => throw new ArgumentOutOfRangeException(nameof(piece))
        };
    }

    private static string GetPieceSymbol(PieceType pieceType)
    {
        return pieceType switch
        {
            PieceType.Queen => "Q",
            PieceType.Rook => "R",
            PieceType.Bishop => "B",
            PieceType.Knight => "N",
            _ => throw new ArgumentOutOfRangeException(nameof(pieceType))
        };
    }
}
