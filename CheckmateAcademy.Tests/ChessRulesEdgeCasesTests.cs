
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;
using CheckmateAcademy.Domain.ValueObjects.Game;
using Xunit;

namespace CheckmateAcademy.Tests;

public class ChessRulesEdgeCasesTests
{
    [Fact]
    public void DoubleCheck_ShouldAllowOnlyKingMoves()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.Rook, Color.Black, 1, 5),
                Piece(PieceType.Bishop, Color.Black, 5, 2)
            ]);

        var legalMoves = board.GetLegalMoves();

        Assert.True(board.IsKingInCheck(Color.White));
        Assert.NotEmpty(legalMoves);

        Assert.All(
            legalMoves,
            move => Assert.Equal(
                new BoardPosition(8, 5),
                move.From));
    }

    [Fact]
    public void PinnedKnight_ShouldNotBeAllowedToMove()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Knight, Color.White, 7, 5),
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.Rook, Color.Black, 1, 5)
            ]);

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 4));

        Assert.False(board.IsKingInCheck(Color.White));
        Assert.DoesNotContain(move, board.GetLegalMoves());
    }

    [Fact]
    public void Bishop_ShouldBeAllowedToBlockCheck()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Bishop, Color.White, 4, 2),
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.Rook, Color.Black, 1, 5)
            ]);

        var move = new Move(
            new BoardPosition(4, 2),
            new BoardPosition(7, 5));

        Assert.True(board.IsKingInCheck(Color.White));
        Assert.Contains(move, board.GetLegalMoves());

        board.MakeMove(move);

        Assert.False(board.IsKingInCheck(Color.White));
        Assert.IsType<Bishop>(
            board.GetPieceAt(new BoardPosition(7, 5)));
    }

    [Fact]
    public void Pawn_ShouldBeAllowedToCaptureCheckingKnight()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Pawn, Color.White, 7, 7),
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.Knight, Color.Black, 6, 6)
            ]);

        var move = new Move(
            new BoardPosition(7, 7),
            new BoardPosition(6, 6));

        Assert.True(board.IsKingInCheck(Color.White));
        Assert.Contains(move, board.GetLegalMoves());

        board.MakeMove(move);

        Assert.False(board.IsKingInCheck(Color.White));
        Assert.IsType<Pawn>(
            board.GetPieceAt(new BoardPosition(6, 6)));
    }

    [Fact]
    public void Castling_ShouldBeRejectedWhenKingPassesThroughAttackedSquare()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.White, 8, 8),
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.Rook, Color.Black, 1, 6)
            ],
            rights: CastlingRights.WhiteKingSide);

        var move = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 7),
            MoveType.Castling);

        Assert.DoesNotContain(move, board.GetLegalMoves());
    }

    [Fact]
    public void Castling_ShouldBeRejectedWhenKingIsInCheck()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.White, 8, 8),
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.Rook, Color.Black, 1, 5)
            ],
            rights: CastlingRights.WhiteKingSide);

        var move = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 7),
            MoveType.Castling);

        Assert.True(board.IsKingInCheck(Color.White));
        Assert.DoesNotContain(move, board.GetLegalMoves());
    }

    [Fact]
    public void Castling_ShouldBeRejectedAfterKingHasMoved()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.White, 8, 8),
                Piece(PieceType.King, Color.Black, 1, 1)
            ],
            rights: CastlingRights.WhiteKingSide);

        board.MakeMove(new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 6)));

        board.MakeMove(new Move(
            new BoardPosition(1, 1),
            new BoardPosition(1, 2)));

        board.MakeMove(new Move(
            new BoardPosition(8, 6),
            new BoardPosition(8, 5)));

        var castlingMove = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 7),
            MoveType.Castling);

        Assert.Equal(CastlingRights.None, board.Position.CastlingRights);
        Assert.DoesNotContain(castlingMove, board.GetLegalMoves());
    }

    [Fact]
    public void Castling_ShouldBeRejectedAfterRookHasMoved()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Rook, Color.White, 8, 8),
                Piece(PieceType.King, Color.Black, 1, 1)
            ],
            rights: CastlingRights.WhiteKingSide);

        board.MakeMove(new Move(
            new BoardPosition(8, 8),
            new BoardPosition(7, 8)));

        board.MakeMove(new Move(
            new BoardPosition(1, 1),
            new BoardPosition(1, 2)));

        board.MakeMove(new Move(
            new BoardPosition(7, 8),
            new BoardPosition(8, 8)));

        var castlingMove = new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 7),
            MoveType.Castling);

        Assert.Equal(CastlingRights.None, board.Position.CastlingRights);
        Assert.DoesNotContain(castlingMove, board.GetLegalMoves());
    }

    [Fact]
    public void EnPassant_ShouldBeRejectedWhenItExposesOwnKing()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 4, 5),
                Piece(PieceType.Pawn, Color.White, 4, 6),
                Piece(PieceType.King, Color.Black, 1, 1),
                Piece(PieceType.Pawn, Color.Black, 4, 7),
                Piece(PieceType.Rook, Color.Black, 4, 8)
            ],
            enPassantTarget: new BoardPosition(3, 7));

        var move = new Move(
            new BoardPosition(4, 6),
            new BoardPosition(3, 7),
            MoveType.EnPassant);

        Assert.False(board.IsKingInCheck(Color.White));
        Assert.DoesNotContain(move, board.GetLegalMoves());
    }

    [Fact]
    public void PawnPromotion_ShouldAllowCaptureAndPromotion()
    {
        var board = CreateBoard(
            Color.White,
            [
                Piece(PieceType.King, Color.White, 8, 5),
                Piece(PieceType.Pawn, Color.White, 2, 2),
                Piece(PieceType.King, Color.Black, 1, 8),
                Piece(PieceType.Rook, Color.Black, 1, 1)
            ]);

        var move = new Move(
            new BoardPosition(2, 2),
            new BoardPosition(1, 1),
            promotion: PieceType.Queen);

        Assert.Contains(move, board.GetLegalMoves());

        board.MakeMove(move);

        Assert.IsType<Queen>(
            board.GetPieceAt(new BoardPosition(1, 1)));

        Assert.Null(board.GetPieceAt(new BoardPosition(2, 2)));
    }

    [Fact]
    public void PawnPromotion_ShouldRejectKingAsPromotionPiece()
    {
        Assert.Throws<DomainException>(() =>
            new Move(
                new BoardPosition(2, 1),
                new BoardPosition(1, 1),
                promotion: PieceType.King));
    }

    private static ChessBoard CreateBoard(
        Color sideToMove,
        PieceSetup[] pieces,
        CastlingRights rights = CastlingRights.None,
        BoardPosition? enPassantTarget = null)
    {
        return new ChessBoard(
            new ChessBoardSetup(pieces),
            new ChessPosition(
                sideToMove,
                rights,
                enPassantTarget));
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
