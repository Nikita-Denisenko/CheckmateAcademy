using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Services;
using CheckmateAcademy.Domain.ValueObjects.Game;
using Xunit;

namespace CheckmateAcademy.Tests;

public class ChessBoardTests
{
    [Fact]
    public void Constructor_ShouldCreateInitialPosition()
    {
        var board = new ChessBoard();

        Assert.Equal(32, board.Pieces.Count);
        Assert.Equal(Color.White, board.Position.SideToMove);
        Assert.Equal(CastlingRights.All, board.Position.CastlingRights);
        Assert.Equal(0, board.Position.HalfmoveClock);
        Assert.Equal(1, board.Position.FullmoveNumber);
    }

    [Fact]
    public void GetLegalMoves_ShouldReturnTwentyMovesForInitialPosition()
    {
        var board = new ChessBoard();

        var moves = ChessRulesService.GetLegalMoves(board);

        Assert.Equal(20, moves.Count);
    }

    [Fact]
    public void IsLegalMove_ShouldAllowWhitePawnToMoveTwoSquares()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5));

        Assert.True(ChessRulesService.IsLegalMove(board, move));
    }

    [Fact]
    public void MakeMove_ShouldMovePawnAndUpdatePosition()
    {
        var board = new ChessBoard();

        var from = new BoardPosition(7, 5);
        var to = new BoardPosition(5, 5);

        board.MakeMove(new Move(from, to));

        Assert.Null(board.GetPieceAt(from));
        Assert.NotNull(board.GetPieceAt(to));
        Assert.Equal(Color.Black, board.Position.SideToMove);
        Assert.Equal(new BoardPosition(6, 5), board.Position.EnPassantTarget);
        Assert.Equal(0, board.Position.HalfmoveClock);
        Assert.Equal(1, board.Position.FullmoveNumber);
    }

    [Fact]
    public void IsLegalMove_ShouldRejectPawnMovingThreeSquares()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(4, 5));

        Assert.False(ChessRulesService.IsLegalMove(board, move));
    }

    [Fact]
    public void IsLegalMove_ShouldAllowKnightToJumpOverPieces()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(8, 7),
            new BoardPosition(6, 6));

        Assert.True(ChessRulesService.IsLegalMove(board, move));
    }

    [Fact]
    public void IsLegalMove_ShouldNotAllowOpponentToMoveOutOfTurn()
    {
        var board = new ChessBoard();

        var blackPawnMove = new Move(
            new BoardPosition(2, 5),
            new BoardPosition(3, 5));

        Assert.False(ChessRulesService.IsLegalMove(board, blackPawnMove));
    }

    [Fact]
    public void MakeMove_ShouldUpdateLastMove()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5));

        board.MakeMove(move);

        Assert.Equal(move, board.LastMove);
    }

    [Fact]
    public void UndoMove_ShouldRestorePreviousPosition()
    {
        var board = new ChessBoard();

        var from = new BoardPosition(7, 5);
        var to = new BoardPosition(5, 5);

        board.MakeMove(new Move(from, to));
        board.UndoMove();

        Assert.NotNull(board.GetPieceAt(from));
        Assert.Null(board.GetPieceAt(to));
        Assert.Equal(Color.White, board.Position.SideToMove);
        Assert.Null(board.Position.EnPassantTarget);
        Assert.Null(board.LastMove);
    }

    [Fact]
    public void InitialPosition_ShouldNotBeCheckmate()
    {
        var board = new ChessBoard();

        Assert.False(ChessRulesService.IsCheckmate(board, Color.White));
        Assert.False(ChessRulesService.IsCheckmate(board, Color.Black));
    }

    [Fact]
    public void InitialPosition_ShouldNotBeStalemate()
    {
        var board = new ChessBoard();

        Assert.False(ChessRulesService.IsStalemate(board, Color.White));
        Assert.False(ChessRulesService.IsStalemate(board, Color.Black));
    }

    [Fact]
    public void InitialPosition_ShouldNotHaveKingInCheck()
    {
        var board = new ChessBoard();

        Assert.False(ChessRulesService.IsKingInCheck(board, Color.White));
        Assert.False(ChessRulesService.IsKingInCheck(board, Color.Black));
    }
}