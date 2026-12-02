
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;
using Xunit;

namespace CheckmateAcademy.Tests;public class SpecialMovesTests
{
    [Fact]
    public void ShortCastling_ShouldMoveKingAndRook()
    {
        var board = CreateCastlingBoard(
            CastlingRights.WhiteKingSide);

        var move = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 7),
            MoveType.Castling);

        Assert.Contains(move, board.GetLegalMoves());

        board.MakeMove(move);

        Assert.Null(board.GetPieceAt(new BoardPosition(8, 5)));
        Assert.IsType<King>(board.GetPieceAt(new BoardPosition(8, 7)));
        Assert.Null(board.GetPieceAt(new BoardPosition(8, 8)));
        Assert.IsType<Rook>(board.GetPieceAt(new BoardPosition(8, 6)));

        Assert.Equal(Color.Black, board.Position.SideToMove);
        Assert.Equal(CastlingRights.None, board.Position.CastlingRights);
    }

    [Fact]
    public void LongCastling_ShouldMoveKingAndRook()
    {
        var board = CreateCastlingBoard(
            CastlingRights.WhiteQueenSide);

        var move = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 3),
            MoveType.Castling);

        Assert.Contains(move, board.GetLegalMoves());

        board.MakeMove(move);

        Assert.Null(board.GetPieceAt(new BoardPosition(8, 5)));
        Assert.IsType<King>(board.GetPieceAt(new BoardPosition(8, 3)));
        Assert.Null(board.GetPieceAt(new BoardPosition(8, 1)));
        Assert.IsType<Rook>(board.GetPieceAt(new BoardPosition(8, 4)));
    }

    [Fact]
    public void Castling_ShouldBeRejectedWhenTransitSquareIsAttacked()
    {
        var board = new ChessBoard(
            new ChessBoardSetup(
            [
                CreatePiece(PieceType.King, Color.White, 8, 5),
                CreatePiece(PieceType.Rook, Color.White, 8, 8),
                CreatePiece(PieceType.King, Color.Black, 1, 1),
                CreatePiece(PieceType.Rook, Color.Black, 1, 6)
            ]),
            new ChessPosition(
                Color.White,
                CastlingRights.WhiteKingSide));

        var move = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 7),
            MoveType.Castling);

        Assert.DoesNotContain(move, board.GetLegalMoves());
    }

    [Fact]
    public void EnPassant_ShouldCaptureOpponentPawn()
    {
        var board = CreateEnPassantBoard();

        var move = new Move(
            new BoardPosition(4, 5),
            new BoardPosition(3, 6),
            MoveType.EnPassant);

        Assert.Contains(move, board.GetLegalMoves());

        board.MakeMove(move);

        Assert.Null(board.GetPieceAt(new BoardPosition(4, 5)));
        Assert.Null(board.GetPieceAt(new BoardPosition(4, 6)));
        Assert.IsType<Pawn>(board.GetPieceAt(new BoardPosition(3, 6)));
        Assert.Equal(Color.Black, board.Position.SideToMove);
        Assert.Null(board.Position.EnPassantTarget);
    }

    [Fact]
    public void EnPassant_UndoMove_ShouldRestoreBothPawns()
    {
        var board = CreateEnPassantBoard();

        var move = new Move(
            new BoardPosition(4, 5),
            new BoardPosition(3, 6),
            MoveType.EnPassant);

        board.MakeMove(move);
        board.UndoMove();

        Assert.IsType<Pawn>(board.GetPieceAt(new BoardPosition(4, 5)));
        Assert.IsType<Pawn>(board.GetPieceAt(new BoardPosition(4, 6)));
        Assert.Null(board.GetPieceAt(new BoardPosition(3, 6)));

        Assert.Equal(Color.White, board.Position.SideToMove);
        Assert.Equal(new BoardPosition(3, 6), board.Position.EnPassantTarget);
    }

    [Fact]
    public void PawnPromotion_ShouldCreateQueen()
    {
        var board = CreatePromotionBoard();

        var move = new Move(
            new BoardPosition(2, 1),
            new BoardPosition(1, 1),
            promotion: PieceType.Queen);

        Assert.Contains(move, board.GetLegalMoves());

        board.MakeMove(move);

        var promotedPiece = board.GetPieceAt(
            new BoardPosition(1, 1));

        Assert.IsType<Queen>(promotedPiece);
        Assert.Equal(Color.White, promotedPiece!.Color);
        Assert.True(promotedPiece.HasMoved);
        Assert.Null(board.GetPieceAt(new BoardPosition(2, 1)));
    }

    [Fact]
    public void PawnPromotion_ShouldAllowRook()
    {
        var board = CreatePromotionBoard();

        var move = new Move(
            new BoardPosition(2, 1),
            new BoardPosition(1, 1),
            promotion: PieceType.Rook);

        board.MakeMove(move);

        Assert.IsType<Rook>(
            board.GetPieceAt(new BoardPosition(1, 1)));
    }

    [Fact]
    public void PawnPromotion_ShouldAllowBishop()
    {
        var board = CreatePromotionBoard();

        var move = new Move(
            new BoardPosition(2, 1),
            new BoardPosition(1, 1),
            promotion: PieceType.Bishop);

        board.MakeMove(move);

        Assert.IsType<Bishop>(
            board.GetPieceAt(new BoardPosition(1, 1)));
    }

    [Fact]
    public void PawnPromotion_ShouldAllowKnight()
    {
        var board = CreatePromotionBoard();

        var move = new Move(
            new BoardPosition(2, 1),
            new BoardPosition(1, 1),
            promotion: PieceType.Knight);

        board.MakeMove(move);

        Assert.IsType<Knight>(
            board.GetPieceAt(new BoardPosition(1, 1)));
    }

    [Fact]
    public void PawnPromotion_UndoMove_ShouldRestorePawn()
    {
        var board = CreatePromotionBoard();

        var move = new Move(
            new BoardPosition(2, 1),
            new BoardPosition(1, 1),
            promotion: PieceType.Queen);

        board.MakeMove(move);
        board.UndoMove();

        var restoredPawn = board.GetPieceAt(
            new BoardPosition(2, 1));

        Assert.IsType<Pawn>(restoredPawn);
        Assert.Null(board.GetPieceAt(new BoardPosition(1, 1)));
        Assert.Equal(Color.White, board.Position.SideToMove);
    }

    private static ChessBoard CreateCastlingBoard(
        CastlingRights rights)
    {
        return new ChessBoard(
            new ChessBoardSetup(
            [
                CreatePiece(PieceType.King, Color.White, 8, 5),
                CreatePiece(PieceType.Rook, Color.White, 8,
                    rights == CastlingRights.WhiteKingSide ? 8 : 1),
                CreatePiece(PieceType.King, Color.Black, 1, 5)
            ]),
            new ChessPosition(Color.White, rights));
    }

    private static ChessBoard CreateEnPassantBoard()
    {
        return new ChessBoard(
            new ChessBoardSetup(
            [
                CreatePiece(PieceType.King, Color.White, 8, 5),
                CreatePiece(PieceType.King, Color.Black, 1, 5),
                CreatePiece(PieceType.Pawn, Color.White, 4, 5),
                CreatePiece(PieceType.Pawn, Color.Black, 4, 6)
            ]),
            new ChessPosition(
                Color.White,
                CastlingRights.None,
                new BoardPosition(3, 6)));
    }

    private static ChessBoard CreatePromotionBoard()
    {
        return new ChessBoard(
            new ChessBoardSetup(
            [
                CreatePiece(PieceType.King, Color.White, 8, 5),
                CreatePiece(PieceType.King, Color.Black, 1, 5),
                CreatePiece(PieceType.Pawn, Color.White, 2, 1)
            ]),
            new ChessPosition(Color.White));
    }

    private static PieceSetup CreatePiece(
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
