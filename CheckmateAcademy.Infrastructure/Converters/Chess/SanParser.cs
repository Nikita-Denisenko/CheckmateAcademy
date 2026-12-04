
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Infrastructure.Converters.Chess;

public static class SanParser
{
    public static Move Parse(string san, ChessBoard board)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(san);
        ArgumentNullException.ThrowIfNull(board);

        san = Normalize(san);

        var legalMoves = board.GetLegalMoves();

        var matchingMoves = legalMoves
            .Where(move => Matches(san, move, board))
            .ToList();

        if (matchingMoves.Count == 0)
        {
            throw new FormatException(
                $"No legal move matches SAN notation: {san}.");
        }

        if (matchingMoves.Count > 1)
        {
            throw new FormatException(
                $"SAN notation is ambiguous: {san}.");
        }

        return matchingMoves[0];
    }

    private static bool Matches(
        string san,
        Move move,
        ChessBoard board)
    {
        var piece = board.GetPieceAt(move.From);

        if (piece is null)
            return false;

        if (move.Type == MoveType.Castling)
        {
            string castling = move.To.Column > move.From.Column
                ? "O-O"
                : "O-O-O";

            return san == castling;
        }

        string promotion = string.Empty;

        int promotionIndex = san.LastIndexOf('=');

        if (promotionIndex >= 0)
        {
            promotion = san[(promotionIndex + 1)..];
            san = san[..promotionIndex];

            if (promotion.Length != 1 ||
                promotion[0] is not ('Q' or 'R' or 'B' or 'N'))
            {
                return false;
            }
        }

        if (move.Promotion.HasValue)
        {
            if (promotion != GetPieceSymbol(move.Promotion.Value))
                return false;
        }
        else if (promotion.Length > 0)
        {
            return false;
        }

        string destination = FenConverter.ToSquare(move.To);

        if (!san.EndsWith(destination, StringComparison.Ordinal))
            return false;

        string prefix = san[..^destination.Length];

        bool isCapture = board.GetPieceAt(move.To) is not null ||
                         move.Type == MoveType.EnPassant;

        if (isCapture)
        {
            if (!prefix.Contains('x'))
                return false;

            prefix = prefix.Replace("x", string.Empty);
        }
        else if (prefix.Contains('x'))
        {
            return false;
        }

        string pieceSymbol = GetPieceSymbol(piece);

        if (pieceSymbol.Length > 0)
        {
            if (!prefix.StartsWith(pieceSymbol, StringComparison.Ordinal))
                return false;

            prefix = prefix[pieceSymbol.Length..];
        }

        if (prefix.Length > 0)
        {
            foreach (char character in prefix)
            {
                if (character >= 'a' && character <= 'h')
                {
                    if (move.From.Column != character - 'a' + 1)
                        return false;
                }
                else if (character >= '1' && character <= '8')
                {
                    if (move.From.Row != 9 - (character - '0'))
                        return false;
                }
                else
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static string Normalize(string san)
    {
        san = new string(
            san.Where(character => !char.IsWhiteSpace(character))
                .ToArray())
            .Replace('0', 'O');

        while (san.Length > 0 &&
               (san.EndsWith('+') ||
                san.EndsWith('#') ||
                san.EndsWith('!') ||
                san.EndsWith('?')))
        {
            san = san[..^1];
        }

        return san;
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

    private static string GetPieceSymbol(PieceType type)
    {
        return type switch
        {
            PieceType.Queen => "Q",
            PieceType.Rook => "R",
            PieceType.Bishop => "B",
            PieceType.Knight => "N",
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}
