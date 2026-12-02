
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;
using Xunit;

namespace CheckmateAcademy.Tests;

public class CheckStateTests
{
    [Fact]
    public void IsKingInCheck_ShouldDetectRookAttack()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.Black, 1, 5),
                Piece(PieceType.King, Color.Black, 1, 1)
            ]);

        Assert.True(board.IsKingInCheck(Color.White));
        Assert.False(board.IsKingInCheck(Color.Black));
    }

    [Fact]
    public void IsKingInCheck_ShouldDetectBishopAttack()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Bishop, Color.Black, 5, 2),
                Piece(PieceType.King, Color.Black, 1, 8)
            ]);

        Assert.True(board.IsKingInCheck(Color.White));
    }

    [Fact]
    public void IsKingInCheck_ShouldNotDetectAttackBlockedByPiece()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.Black, 1, 5),
                Piece(PieceType.Pawn, Color.White, 4, 5),
                Piece(PieceType.King, Color.Black, 1, 1)
            ]);

        Assert.False(board.IsKingInCheck(Color.White));
    }

    [Fact]
    public void GetLegalMoves_ShouldAllowMoveThatRemovesCheck()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.White, 7, 1),
                Piece(PieceType.Rook, Color.Black, 1, 5),
                Piece(PieceType.King, Color.Black, 1, 1)
            ]);

        var move = new Move(
            new BoardPosition(7, 1),
            new BoardPosition(7, 5));

        Assert.True(board.IsKingInCheck(Color.White));
        Assert.Contains(move, board.GetLegalMoves());
    }

    [Fact]
    public void GetLegalMoves_ShouldRejectMoveThatExposesOwnKing()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.White, 7, 5),
                Piece(PieceType.Rook, Color.Black, 1, 5),
                Piece(PieceType.King, Color.Black, 1, 1)
            ]);

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(7, 4));

        Assert.DoesNotContain(move, board.GetLegalMoves());
    }

    [Fact]
    public void GetLegalMoves_ShouldRejectKingMoveIntoAttackedSquare()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.Black, 1, 6),
                Piece(PieceType.King, Color.Black, 1, 1)
            ]);

        var move = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(7, 6));

        Assert.DoesNotContain(move, board.GetLegalMoves());
    }

    [Fact]
    public void IsCheckmate_ShouldDetectCheckmate()
    {
        var board = CreateBoard(
            Color.Black,
            [
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.King, Color.White, 3, 3),
                Piece(PieceType.Queen, Color.White, 2, 2)
            ]);

        Assert.True(board.IsKingInCheck(Color.Black));
        Assert.True(board.IsCheckmate(Color.Black));
    }

    [Fact]
    public void IsCheckmate_ShouldNotDetectCheckmateWhenEscapeExists()
    {
        var board = CreateBoard(
            Color.Black,
            [
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.King, Color.White, 3, 3),
                Piece(PieceType.Queen, Color.White, 2, 3)
            ]);

        Assert.False(board.IsCheckmate(Color.Black));
    }

    [Fact]
    public void IsStalemate_ShouldDetectStalemate()
    {
        var board = CreateBoard(
            Color.Black,
            [
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.King, Color.White, 3, 3),
                Piece(PieceType.Queen, Color.White, 2, 3)
            ]);

        Assert.False(board.IsKingInCheck(Color.Black));
        Assert.True(board.IsStalemate(Color.Black));
    }

    [Fact]
    public void GetLegalMoves_ShouldNotAllowCapturingOpponentKing()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 1),
                Piece(PieceType.Rook, Color.White, 2, 5),
                Piece(PieceType.King, Color.Black, 1, 5)
            ]);

        var move = new Move(
            new BoardPosition(2, 5),
            new BoardPosition(1, 5));

        Assert.DoesNotContain(move, board.GetLegalMoves());
    }

    private static ChessBoard CreateBoard(
        Color sideToMove,
        PieceSetup[] pieces)
    {
        return new ChessBoard(
            new ChessBoardSetup(pieces),
            new ChessPosition(
                sideToMove,
                CastlingRights.None));
    }

    private static PieceSetup Piece(
        PieceType type,
        Color color,
        int row,
        int column)
    {
        return new PieceSetup
        {
            Type = type,
            Color = color,
            Position = new BoardPosition(row, column)
        };
    }
}
