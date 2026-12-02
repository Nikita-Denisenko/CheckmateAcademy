
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Services;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;
using Xunit;

namespace CheckmateAcademy.Tests;

public class PerftTests
{
    private const string KiwipeteFen =
        "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";

    private const string Position3Fen =
        "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1";

    private const string Position4Fen =
        "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1";

    private const string Position5Fen =
        "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8";

    private const string Position6Fen =
        "r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/R4RK1 w - - 0 10";

    [Theory]
    [InlineData(1, 20)]
    [InlineData(2, 400)]
    [InlineData(3, 8902)]
    public void InitialPosition_ShouldGenerateCorrectNumberOfPositions(
        int depth,
        long expected)
    {
        var board = new ChessBoard();

        var actual = CountPositions(board, depth);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1, 48)]
    [InlineData(2, 2039)]
    [InlineData(3, 97862)]
    public void KiwipetePosition_ShouldGenerateCorrectNumberOfPositions(
        int depth,
        long expected)
    {
        var board = CreateBoardFromFen(KiwipeteFen);

        var actual = CountPositions(board, depth);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1, 14)]
    [InlineData(2, 191)]
    [InlineData(3, 2812)]
    [InlineData(4, 43238)]
    public void Position3_ShouldGenerateCorrectNumberOfPositions(
        int depth,
        long expected)
    {
        var board = CreateBoardFromFen(Position3Fen);

        var actual = CountPositions(board, depth);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1, 6)]
    [InlineData(2, 264)]
    [InlineData(3, 9467)]
    [InlineData(4, 422333)]
    public void Position4_ShouldGenerateCorrectNumberOfPositions(
        int depth,
        long expected)
    {
        var board = CreateBoardFromFen(Position4Fen);

        var actual = CountPositions(board, depth);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1, 44)]
    [InlineData(2, 1486)]
    [InlineData(3, 62379)]
    [InlineData(4, 2103487)]
    public void Position5_ShouldGenerateCorrectNumberOfPositions(
        int depth,
        long expected)
    {
        var board = CreateBoardFromFen(Position5Fen);

        var actual = CountPositions(board, depth);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1, 46)]
    [InlineData(2, 2079)]
    [InlineData(3, 89890)]
    [InlineData(4, 3894594)]
    public void Position6_ShouldGenerateCorrectNumberOfPositions(
        int depth,
        long expected)
    {
        var board = CreateBoardFromFen(Position6Fen);

        var actual = CountPositions(board, depth);

        Assert.Equal(expected, actual);
    }

    private static long CountPositions(ChessBoard board, int depth)
    {
        if (depth == 0)
            return 1;

        long positions = 0;

        var moves = ChessRulesService.GetLegalMoves(board);

        foreach (var move in moves)
        {
            board.MakeMove(move);

            try
            {
                positions += CountPositions(board, depth - 1);
            }
            finally
            {
                board.UndoMove();
            }
        }

        return positions;
    }

    private static ChessBoard CreateBoardFromFen(string fen)
    {
        FenPosition position = FenConverter.FromFen(fen);

        var castlingRights = CastlingRights.None;

        if (position.CastlingAvailability.Contains('K'))
            castlingRights |= CastlingRights.WhiteKingSide;

        if (position.CastlingAvailability.Contains('Q'))
            castlingRights |= CastlingRights.WhiteQueenSide;

        if (position.CastlingAvailability.Contains('k'))
            castlingRights |= CastlingRights.BlackKingSide;

        if (position.CastlingAvailability.Contains('q'))
            castlingRights |= CastlingRights.BlackQueenSide;

        var chessPosition = new ChessPosition(
            position.SideToMove,
            castlingRights,
            position.EnPassantTarget,
            position.HalfmoveClock,
            position.FullmoveNumber);

        return new ChessBoard(
            position.Setup,
            chessPosition);
    }
}
