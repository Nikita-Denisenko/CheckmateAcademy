
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Infrastructure.Converters.Chess;

public static class FenConverter
{
    public static string ToFen(FenPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(position.Setup);

        if (position.HalfmoveClock < 0)
            throw new ArgumentOutOfRangeException(nameof(position.HalfmoveClock));

        if (position.FullmoveNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(position.FullmoveNumber));

        var board = new char[8, 8];

        foreach (var piece in position.Setup.Pieces)
        {
            int row = piece.Position.Row - 1;
            int column = piece.Position.Column - 1;

            if (board[row, column] != '\0')
                throw new ArgumentException("Multiple pieces occupy the same position.");

            board[row, column] = GetFenSymbol(piece.Type, piece.Color);
        }

        var placement = new System.Text.StringBuilder();

        for (int row = 0; row < 8; row++)
        {
            int emptyCount = 0;

            for (int column = 0; column < 8; column++)
            {
                char symbol = board[row, column];

                if (symbol == '\0')
                {
                    emptyCount++;
                    continue;
                }

                if (emptyCount > 0)
                {
                    placement.Append(emptyCount);
                    emptyCount = 0;
                }

                placement.Append(symbol);
            }

            if (emptyCount > 0)
                placement.Append(emptyCount);

            if (row < 7)
                placement.Append('/');
        }

        string activeColor = position.SideToMove == Color.White ? "w" : "b";

        string castling = string.IsNullOrEmpty(position.CastlingAvailability)
            ? "-"
            : position.CastlingAvailability;

        string enPassant = position.EnPassantTarget.HasValue
            ? ToSquare(position.EnPassantTarget.Value)
            : "-";

        return $"{placement} {activeColor} {castling} {enPassant} " +
               $"{position.HalfmoveClock} {position.FullmoveNumber}";
    }

    public static FenPosition FromFen(string fen)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fen);

        string[] fields = fen.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries);

        if (fields.Length != 6)
            throw new FormatException("FEN must contain exactly six fields.");

        var pieces = new List<PieceSetup>();
        string[] ranks = fields[0].Split('/');

        if (ranks.Length != 8)
            throw new FormatException("FEN must contain exactly eight ranks.");

        for (int row = 0; row < 8; row++)
        {
            int column = 0;

            foreach (char symbol in ranks[row])
            {
                if (char.IsDigit(symbol))
                {
                    int emptySquares = symbol - '0';

                    if (emptySquares < 1 || emptySquares > 8)
                        throw new FormatException("Invalid empty-square count in FEN.");

                    column += emptySquares;
                    continue;
                }

                if (column >= 8)
                    throw new FormatException("Invalid rank in FEN.");

                var (type, color) = ParseFenSymbol(symbol);

                pieces.Add(new PieceSetup
                {
                    Type = type,
                    Color = color,
                    Position = new BoardPosition(row + 1, column + 1),
                    HasMoved = true
                });

                column++;
            }

            if (column != 8)
                throw new FormatException("Every FEN rank must contain eight squares.");
        }

        Color sideToMove = fields[1] switch
        {
            "w" => Color.White,
            "b" => Color.Black,
            _ => throw new FormatException("Invalid active color in FEN.")
        };

        ValidateCastlingAvailability(fields[2]);

        BoardPosition? enPassantTarget = fields[3] == "-"
            ? null
            : FromSquare(fields[3]);

        if (!int.TryParse(fields[4], out int halfmoveClock) || halfmoveClock < 0)
            throw new FormatException("Invalid halfmove clock in FEN.");

        if (!int.TryParse(fields[5], out int fullmoveNumber) || fullmoveNumber < 1)
            throw new FormatException("Invalid fullmove number in FEN.");

        return new FenPosition(
            new ChessBoardSetup(pieces),
            sideToMove,
            fields[2],
            enPassantTarget,
            halfmoveClock,
            fullmoveNumber);
    }

    public static string ToSquare(BoardPosition position)
    {
        char file = (char)('a' + position.Column - 1);
        int rank = 9 - position.Row;

        return $"{file}{rank}";
    }

    public static BoardPosition FromSquare(string square)
    {
        if (square.Length != 2 ||
            square[0] < 'a' || square[0] > 'h' ||
            square[1] < '1' || square[1] > '8')
        {
            throw new FormatException($"Invalid chess square: {square}");
        }

        int column = square[0] - 'a' + 1;
        int rank = square[1] - '0';

        return new BoardPosition(9 - rank, column);
    }

    private static char GetFenSymbol(PieceType type, Color color)
    {
        char symbol = type switch
        {
            PieceType.King => 'k',
            PieceType.Queen => 'q',
            PieceType.Rook => 'r',
            PieceType.Bishop => 'b',
            PieceType.Knight => 'n',
            PieceType.Pawn => 'p',
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        return color == Color.White
            ? char.ToUpperInvariant(symbol)
            : symbol;
    }

    private static (PieceType Type, Color Color) ParseFenSymbol(char symbol)
    {
        Color color = char.IsUpper(symbol)
            ? Color.White
            : Color.Black;

        PieceType type = char.ToLowerInvariant(symbol) switch
        {
            'k' => PieceType.King,
            'q' => PieceType.Queen,
            'r' => PieceType.Rook,
            'b' => PieceType.Bishop,
            'n' => PieceType.Knight,
            'p' => PieceType.Pawn,
            _ => throw new FormatException($"Invalid FEN piece symbol: {symbol}")
        };

        return (type, color);
    }

    private static void ValidateCastlingAvailability(string value)
    {
        if (value == "-")
            return;

        if (value.Length == 0 ||
            value.Any(c => c is not ('K' or 'Q' or 'k' or 'q')) ||
            value.Distinct().Count() != value.Length)
        {
            throw new FormatException("Invalid castling availability in FEN.");
        }
    }
}
