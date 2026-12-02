
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;
using CheckmateAcademy.Domain.Services;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;
using Xunit;

namespace CheckmateAcademy.Tests;

public class ChessRulesServiceTests
{
    [Fact]
    public void GetLegalMoves_InitialPosition_ShouldReturnTwentyMoves()
    {
        var board = new ChessBoard();

        var moves = ChessRulesService.GetLegalMoves(board);

        Assert.Equal(20, moves.Count);
    }

    [Fact]
    public void GetLegalMoves_ForBlack_ShouldReturnBlackMoves()
    {
        var board = new ChessBoard();

        var moves = ChessRulesService.GetLegalMoves(board, Color.Black);

        Assert.Equal(20, moves.Count);

        Assert.All(moves, move =>
        {
            var piece = board.GetPieceAt(move.From);

            Assert.NotNull(piece);
            Assert.Equal(Color.Black, piece.Color);
        });
    }

    [Fact]
    public void GetLegalMoves_ForPiece_ShouldReturnOnlyItsMoves()
    {
        var board = new ChessBoard();
        var position = new BoardPosition(7, 5);

        var moves = ChessRulesService.GetLegalMoves(board, position);

        Assert.Equal(2, moves.Count);
        Assert.All(moves, move =>
            Assert.Equal(position, move.From));
    }

    [Fact]
    public void GetLegalMoves_ForOpponentPiece_ShouldReturnEmpty()
    {
        var board = new ChessBoard();

        var moves = ChessRulesService.GetLegalMoves(
            board,
            new BoardPosition(2, 5));

        Assert.Empty(moves);
    }

    [Fact]
    public void GetLegalMoves_ForEmptySquare_ShouldReturnEmpty()
    {
        var board = new ChessBoard();

        var moves = ChessRulesService.GetLegalMoves(
            board,
            new BoardPosition(4, 4));

        Assert.Empty(moves);
    }

    [Fact]
    public void IsLegalMove_ForValidPawnMove_ShouldReturnTrue()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5));

        Assert.True(ChessRulesService.IsLegalMove(board, move));
    }

    [Fact]
    public void IsValidMove_ForValidPawnMove_ShouldReturnTrue()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5));

        Assert.True(ChessRulesService.IsValidMove(board, move));
    }

    [Fact]
    public void IsLegalMove_ForMoveThroughBlockedSquare_ShouldReturnFalse()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(4, 5));

        Assert.False(ChessRulesService.IsLegalMove(board, move));
    }

    [Fact]
    public void IsLegalMove_ForOpponentPiece_ShouldReturnFalse()
    {
        var board = new ChessBoard();

        var move = new Move(
            new BoardPosition(2, 5),
            new BoardPosition(4, 5));

        Assert.False(ChessRulesService.IsLegalMove(board, move));
    }

    [Fact]
    public void IsLegalMove_ForPinnedPiece_ShouldReturnFalse()
    {
        var board = CreateBoardFromFen(
            "k3r3/8/8/8/8/8/4R3/4K3 w - - 0 1");

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(7, 4));

        Assert.False(ChessRulesService.IsLegalMove(board, move));
    }

    [Fact]
    public void IsLegalMove_KingCannotMoveIntoAttackedSquare()
    {
        var board = CreateBoardFromFen(
            "7k/8/8/8/8/4k3/8/4K3 w - - 0 1");

        var move = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(7, 5));

        Assert.False(ChessRulesService.IsLegalMove(board, move));
    }

    [Fact]
    public void IsSquareAttacked_ByPawn_ShouldReturnTrue()
    {
        var board = CreateBoardFromFen(
            "7k/8/8/3p4/8/8/8/K7 w - - 0 1");

        Assert.True(
            ChessRulesService.IsSquareAttacked(
                board,
                new BoardPosition(5, 5),
                Color.Black));
    }

    [Fact]
    public void IsSquareAttacked_ByRook_ShouldReturnTrue()
    {
        var board = CreateBoardFromFen(
            "4r2k/8/8/8/8/8/8/4K3 w - - 0 1");

        Assert.True(
            ChessRulesService.IsSquareAttacked(
                board,
                new BoardPosition(8, 5),
                Color.Black));
    }

    [Fact]
    public void IsKingInCheck_WhenKingIsAttacked_ShouldReturnTrue()
    {
        var board = CreateBoardFromFen(
            "4r2k/8/8/8/8/8/8/4K3 w - - 0 1");

        Assert.True(
            ChessRulesService.IsKingInCheck(board, Color.White));
    }

    [Fact]
    public void IsKingInCheck_WhenKingIsNotAttacked_ShouldReturnFalse()
    {
        var board = new ChessBoard();

        Assert.False(
            ChessRulesService.IsKingInCheck(board, Color.White));
    }

    [Fact]
    public void IsCheckmate_WhenKingHasNoLegalMoves_ShouldReturnTrue()
    {
        var board = CreateBoardFromFen(
            "7k/6Q1/5K2/8/8/8/8/8 b - - 0 1");

        Assert.True(
            ChessRulesService.IsCheckmate(board, Color.Black));
    }

    [Fact]
    public void IsCheckmate_WhenKingCanMove_ShouldReturnFalse()
    {
        var board = new ChessBoard();

        Assert.False(
            ChessRulesService.IsCheckmate(board, Color.White));
    }

    [Fact]
    public void IsStalemate_WhenKingHasNoLegalMovesAndIsNotInCheck()
    {
        var board = CreateBoardFromFen(
            "7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");

        Assert.True(
            ChessRulesService.IsStalemate(board, Color.Black));
    }

    [Fact]
    public void IsStalemate_WhenLegalMovesExist_ShouldReturnFalse()
    {
        var board = new ChessBoard();

        Assert.False(
            ChessRulesService.IsStalemate(board, Color.White));
    }

    [Fact]
    public void GetLegalMoves_ShouldIncludeBothCastlingMoves()
    {
        var board = CreateBoardFromFen(
            "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        var moves = ChessRulesService.GetLegalMoves(board);

        Assert.Contains(moves, move =>
            move.Type == MoveType.Castling &&
            move.From == new BoardPosition(8, 5) &&
            move.To == new BoardPosition(8, 7));

        Assert.Contains(moves, move =>
            move.Type == MoveType.Castling &&
            move.From == new BoardPosition(8, 5) &&
            move.To == new BoardPosition(8, 3));
    }

    [Fact]
    public void GetLegalMoves_ForPromotion_ShouldReturnFourOptions()
    {
        var board = CreateBoardFromFen(
            "7k/P7/8/8/8/8/8/4K3 w - - 0 1");

        var moves = ChessRulesService.GetLegalMoves(board);

        var promotionMoves = moves
            .Where(move =>
                move.From == new BoardPosition(2, 1) &&
                move.To == new BoardPosition(1, 1))
            .ToList();

        Assert.Equal(4, promotionMoves.Count);
        Assert.Contains(promotionMoves, move =>
            move.Promotion == PieceType.Queen);
        Assert.Contains(promotionMoves, move =>
            move.Promotion == PieceType.Rook);
        Assert.Contains(promotionMoves, move =>
            move.Promotion == PieceType.Bishop);
        Assert.Contains(promotionMoves, move =>
            move.Promotion == PieceType.Knight);
    }

    [Fact]
    public void GetLegalMoves_WithNullBoard_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(
            () => ChessRulesService.GetLegalMoves(null!));
    }

    [Fact]
    public void IsKingInCheck_WithoutExactlyOneKing_ShouldThrow()
    {
        var board = CreateBoardFromFen(
            "8/8/8/8/8/8/8/4K3 w - - 0 1");

        Assert.Throws<DomainException>(
            () => ChessRulesService.IsKingInCheck(
                board,
                Color.Black));
    }

    [Fact]
    public void GetLegalMoves_WithInvalidColor_ShouldThrow()
    {
        var board = new ChessBoard();

        Assert.Throws<DomainException>(
            () => ChessRulesService.GetLegalMoves(
                board,
                (Color)2));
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
}
