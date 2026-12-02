
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;
using Xunit;

namespace CheckmateAcademy.Tests;

public class ChessBoardStateTests
{
    [Fact]
    public void MakeMoveAndUndoMove_ShouldRestoreInitialPosition()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5));

        AssertMoveAndUndoRestoresBoard(board, move);
    }

    [Fact]
    public void CaptureAndUndoMove_ShouldRestoreCapturedPiece()
    {
        var board = CreateBoardFromFen(
            "7k/8/8/3p4/4P3/8/8/7K w - - 0 1");

        var move = new Move(
            new BoardPosition(5, 5),
            new BoardPosition(4, 4));

        AssertMoveAndUndoRestoresBoard(board, move);
    }

    [Fact]
    public void CastlingAndUndoMove_ShouldRestoreKingAndRook()
    {
        var board = CreateBoardFromFen(
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");

        var move = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 7),
            MoveType.Castling);

        AssertMoveAndUndoRestoresBoard(board, move);
    }

    [Fact]
    public void EnPassantAndUndoMove_ShouldRestoreCapturedPawn()
    {
        var board = CreateBoardFromFen(
            "8/8/8/3pP3/8/8/8/4K2k w - d6 0 1");

        var move = new Move(
            new BoardPosition(4, 5),
            new BoardPosition(3, 4),
            MoveType.EnPassant);

        AssertMoveAndUndoRestoresBoard(board, move);
    }

    [Fact]
    public void PromotionAndUndoMove_ShouldRestorePawn()
    {
        var board = CreateBoardFromFen(
            "7k/P7/8/8/8/8/8/7K w - - 0 1");

        var move = new Move(
            new BoardPosition(2, 1),
            new BoardPosition(1, 1),
            promotion: PieceType.Queen);

        AssertMoveAndUndoRestoresBoard(board, move);
    }

    [Fact]
    public void MultipleMovesAndUndoAll_ShouldRestoreInitialPosition()
    {
        var board = new ChessBoard();
        var originalState = CaptureState(board);

        var moves = new[]
        {
            new Move(new BoardPosition(7, 5), new BoardPosition(5, 5)),
            new Move(new BoardPosition(2, 5), new BoardPosition(4, 5)),
            new Move(new BoardPosition(8, 7), new BoardPosition(6, 6)),
            new Move(new BoardPosition(1, 2), new BoardPosition(3, 3)),
            new Move(new BoardPosition(8, 6), new BoardPosition(4, 2)),
            new Move(new BoardPosition(2, 1), new BoardPosition(3, 1))
        };

        foreach (var move in moves)
            board.MakeMove(move);

        Assert.Equal(Color.White, board.Position.SideToMove);
        Assert.Equal(4, board.Position.FullmoveNumber);

        for (var i = 0; i < moves.Length; i++)
            board.UndoMove();

        AssertStateEquals(originalState, board);
    }

    [Fact]
    public void MakeMoveSequence_ShouldUpdatePositionCounters()
    {
        var board = new ChessBoard();

        board.MakeMove(new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5)));

        Assert.Equal(Color.Black, board.Position.SideToMove);
        Assert.Equal(0, board.Position.HalfmoveClock);
        Assert.Equal(1, board.Position.FullmoveNumber);
        Assert.Equal(
            new BoardPosition(6, 5),
            board.Position.EnPassantTarget);

        board.MakeMove(new Move(
            new BoardPosition(2, 5),
            new BoardPosition(4, 5)));

        Assert.Equal(Color.White, board.Position.SideToMove);
        Assert.Equal(0, board.Position.HalfmoveClock);
        Assert.Equal(2, board.Position.FullmoveNumber);
        Assert.Equal(
            new BoardPosition(3, 5),
            board.Position.EnPassantTarget);

        board.MakeMove(new Move(
            new BoardPosition(8, 7),
            new BoardPosition(6, 6)));

        Assert.Equal(Color.Black, board.Position.SideToMove);
        Assert.Equal(1, board.Position.HalfmoveClock);
        Assert.Equal(2, board.Position.FullmoveNumber);
        Assert.Null(board.Position.EnPassantTarget);

        board.MakeMove(new Move(
            new BoardPosition(1, 2),
            new BoardPosition(3, 3)));

        Assert.Equal(Color.White, board.Position.SideToMove);
        Assert.Equal(2, board.Position.HalfmoveClock);
        Assert.Equal(3, board.Position.FullmoveNumber);
    }

    [Fact]
    public void InvalidMove_ShouldNotChangeBoardState()
    {
        var board = new ChessBoard();
        var originalState = CaptureState(board);

        var invalidMove = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(4, 5));

        Assert.Throws<DomainException>(
            () => board.MakeMove(invalidMove));

        AssertStateEquals(originalState, board);
    }

    [Fact]
    public void UndoMove_WithoutHistory_ShouldThrow()
    {
        var board = new ChessBoard();

        Assert.Throws<DomainException>(
            () => board.UndoMove());
    }

    private static void AssertMoveAndUndoRestoresBoard(
        ChessBoard board,
        Move move)
    {
        var originalState = CaptureState(board);

        board.MakeMove(move);

        Assert.Equal(move, board.LastMove);

        board.UndoMove();

        AssertStateEquals(originalState, board);
    }

    private static BoardState CaptureState(ChessBoard board)
    {
        return new BoardState(
            board.CreateSetup(),
            board.Position.SideToMove,
            board.Position.CastlingRights,
            board.Position.EnPassantTarget,
            board.Position.HalfmoveClock,
            board.Position.FullmoveNumber,
            board.LastMove);
    }

    private static void AssertStateEquals(
        BoardState expected,
        ChessBoard actual)
    {
        var actualSetup = actual.CreateSetup();

        var expectedPieces = expected.Setup.Pieces
            .OrderBy(piece => piece.Position.Row)
            .ThenBy(piece => piece.Position.Column)
            .ToList();

        var actualPieces = actualSetup.Pieces
            .OrderBy(piece => piece.Position.Row)
            .ThenBy(piece => piece.Position.Column)
            .ToList();

        Assert.Equal(expectedPieces, actualPieces);
        Assert.Equal(expected.SideToMove, actual.Position.SideToMove);
        Assert.Equal(expected.CastlingRights, actual.Position.CastlingRights);
        Assert.Equal(expected.EnPassantTarget, actual.Position.EnPassantTarget);
        Assert.Equal(expected.HalfmoveClock, actual.Position.HalfmoveClock);
        Assert.Equal(expected.FullmoveNumber, actual.Position.FullmoveNumber);
        Assert.Equal(expected.LastMove, actual.LastMove);
    }

    private static ChessBoard CreateBoardFromFen(string fen)
    {
        var position = FenConverter.FromFen(fen);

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

        return new ChessBoard(position.Setup, chessPosition);
    }

    private sealed record BoardState(
        ChessBoardSetup Setup,
        Color SideToMove,
        CastlingRights CastlingRights,
        BoardPosition? EnPassantTarget,
        int HalfmoveClock,
        int FullmoveNumber,
        Move? LastMove);
}
