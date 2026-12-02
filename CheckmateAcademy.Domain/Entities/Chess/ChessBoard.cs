
using CheckmateAcademy.Domain.Common;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;
using CheckmateAcademy.Domain.Services;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities.Chess;

public class ChessBoard
{
    private readonly List<Piece> _pieces;
    private readonly Stack<BoardSnapshot> _history = new();

    public IReadOnlyList<Piece> Pieces => _pieces.AsReadOnly();

    public ChessPosition Position { get; private set; }

    public Move? LastMove { get; private set; }

    public ChessBoard()
        : this(
            new ChessBoardSetup(
                StartPositionInitializer.InitializePieces()
                    .Select(ToPieceSetup)),
            ChessPosition.Initial)
    {
    }

    public ChessBoard(ChessBoardSetup setup)
        : this(setup, CreatePositionFromSetup(setup))
    {
    }

    public ChessBoard(
        ChessBoardSetup setup,
        ChessPosition position)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(position);

        _pieces = setup.Pieces
            .Select(CreatePiece)
            .ToList();

        Position = position;

        ValidateBoard();
    }

    public Piece? GetPieceAt(BoardPosition position)
    {
        return _pieces.FirstOrDefault(
            piece => piece.Position == position);
    }

    public IReadOnlyList<Move> GetLegalMoves()
    {
        return ChessRulesService.GetLegalMoves(this);
    }

    public IReadOnlyList<Move> GetLegalMoves(BoardPosition position)
    {
        return ChessRulesService.GetLegalMoves(this, position);
    }

    public bool IsSquareAttacked(
        BoardPosition position,
        Color attackingColor)
    {
        return ChessRulesService.IsSquareAttacked(
            this,
            position,
            attackingColor);
    }

    public bool IsKingInCheck(Color color)
    {
        return ChessRulesService.IsKingInCheck(this, color);
    }

    public bool IsCheckmate(Color color)
    {
        return ChessRulesService.IsCheckmate(this, color);
    }

    public bool IsStalemate(Color color)
    {
        return ChessRulesService.IsStalemate(this, color);
    }

    public void MakeMove(Move move)
    {
        ArgumentNullException.ThrowIfNull(move);

        if (!ChessRulesService.IsLegalMove(this, move))
            throw new DomainException("Invalid move.");

        _history.Push(CreateSnapshot());

        ApplyMoveUnchecked(move);
    }

    public void UndoMove()
    {
        if (_history.Count == 0)
            throw new DomainException("There are no moves to undo.");

        var snapshot = _history.Pop();

        _pieces.Clear();
        _pieces.AddRange(snapshot.Pieces.Select(CreatePiece));

        Position = snapshot.Position;
        LastMove = snapshot.LastMove;
    }

    public ChessBoardSetup CreateSetup()
    {
        return new ChessBoardSetup(
            _pieces.Select(ToPieceSetup));
    }

    internal void ApplyMoveUnchecked(Move move)
    {
        ArgumentNullException.ThrowIfNull(move);

        var piece = GetPieceAt(move.From);

        if (piece is null)
            throw new DomainException("Piece was not found.");

        if (piece.Color != Position.SideToMove)
            throw new DomainException("It is not this piece's turn.");

        var capturedPiece = GetPieceAt(move.To);

        var castlingRights = Position.CastlingRights;
        BoardPosition? enPassantTarget = null;

        var halfmoveClock = Position.HalfmoveClock + 1;
        var fullmoveNumber = Position.FullmoveNumber;

        if (piece is Pawn ||
            capturedPiece is not null ||
            move.Type == MoveType.EnPassant)
        {
            halfmoveClock = 0;
        }

        if (piece.Color == Color.Black)
            fullmoveNumber++;

        switch (move.Type)
        {
            case MoveType.Castling:
                if (piece is not King)
                {
                    throw new DomainException(
                        "Only a king can perform castling.");
                }

                if (capturedPiece is not null)
                {
                    throw new DomainException(
                        "Castling destination must be empty.");
                }

                MoveCastlingPieces(move, piece);
                break;

            case MoveType.EnPassant:
                if (piece is not Pawn)
                {
                    throw new DomainException(
                        "Only a pawn can perform en passant.");
                }

                if (capturedPiece is not null)
                {
                    throw new DomainException(
                        "En passant destination must be empty.");
                }

                capturedPiece = CaptureEnPassantPawn(move, piece);
                _pieces.Remove(capturedPiece);

                MovePiece(piece, move);
                break;

            case MoveType.Normal:
                if (piece is Pawn &&
                    Math.Abs(move.To.Row - move.From.Row) == 2)
                {
                    ValidatePawnDoubleMove(piece, move);
                }

                if (move.Promotion.HasValue)
                    ValidatePromotion(piece, move);

                if (capturedPiece is not null)
                {
                    if (capturedPiece.Color == piece.Color ||
                        capturedPiece is King)
                    {
                        throw new DomainException(
                            "Invalid captured piece.");
                    }

                    _pieces.Remove(capturedPiece);
                }

                if (move.Promotion.HasValue)
                {
                    _pieces.Remove(piece);

                    var promotedPiece = CreatePromotedPiece(
                        move.Promotion.Value,
                        piece.Color,
                        move.To);

                    _pieces.Add(promotedPiece);
                }
                else
                {
                    MovePiece(piece, move);
                }

                break;

            default:
                throw new DomainException("Invalid move type.");
        }

        castlingRights = UpdateCastlingRights(
            castlingRights,
            piece,
            move.From,
            capturedPiece);

        if (piece is Pawn &&
            Math.Abs(move.To.Row - move.From.Row) == 2)
        {
            var middleRow = (move.From.Row + move.To.Row) / 2;

            enPassantTarget = new BoardPosition(
                middleRow,
                move.From.Column);
        }

        Position = new ChessPosition(
            Opponent(piece.Color),
            castlingRights,
            enPassantTarget,
            halfmoveClock,
            fullmoveNumber);

        LastMove = move;
    }

    internal ChessBoard CreateSimulation()
    {
        return new ChessBoard(CreateSetup(), Position)
        {
            LastMove = LastMove
        };
    }

    private BoardSnapshot CreateSnapshot()
    {
        return new BoardSnapshot(
            _pieces.Select(ToPieceSetup).ToList(),
            Position,
            LastMove);
    }

    private void MovePiece(Piece piece, Move move)
    {
        piece.MoveTo(move.To);
    }

    private Piece CaptureEnPassantPawn(
        Move move,
        Piece movingPiece)
    {
        var direction = movingPiece.Color == Color.White ? -1 : 1;

        var expectedTargetRow = movingPiece.Color == Color.White
            ? 3
            : 6;

        var expectedPawnRow = movingPiece.Color == Color.White
            ? 4
            : 5;

        if (move.To.Row != expectedTargetRow ||
            move.From.Row != expectedPawnRow ||
            move.To.Column == move.From.Column ||
            Math.Abs(move.To.Column - move.From.Column) != 1 ||
            move.To.Row - move.From.Row != direction ||
            Position.EnPassantTarget != move.To)
        {
            throw new DomainException(
                "Invalid en passant capture.");
        }

        var capturedPosition = new BoardPosition(
            move.From.Row,
            move.To.Column);

        var capturedPawn = GetPieceAt(capturedPosition);

        if (capturedPawn is not Pawn ||
            capturedPawn.Color == movingPiece.Color)
        {
            throw new DomainException(
                "Invalid en passant capture.");
        }

        return capturedPawn;
    }

    private void MoveCastlingPieces(Move move, Piece king)
    {
        var color = king.Color;
        var row = color == Color.White ? 8 : 1;

        if (move.From != new BoardPosition(row, 5))
        {
            throw new DomainException(
                "The king is not on its castling starting square.");
        }

        var shortCastling = move.To.Column == 7;
        var longCastling = move.To.Column == 3;

        if (move.To.Row != row ||
            (!shortCastling && !longCastling))
        {
            throw new DomainException("Invalid castling destination.");
        }

        var requiredRight = (color, shortCastling) switch
        {
            (Color.White, true) => CastlingRights.WhiteKingSide,
            (Color.White, false) => CastlingRights.WhiteQueenSide,
            (Color.Black, true) => CastlingRights.BlackKingSide,
            _ => CastlingRights.BlackQueenSide
        };

        if (!Position.CastlingRights.HasFlag(requiredRight))
        {
            throw new DomainException(
                "Castling rights are not available.");
        }

        var rookFromColumn = shortCastling ? 8 : 1;
        var rookToColumn = shortCastling ? 6 : 4;

        var rookPosition = new BoardPosition(
            row,
            rookFromColumn);

        var rookTargetPosition = new BoardPosition(
            row,
            rookToColumn);

        var rook = GetPieceAt(rookPosition);

        if (rook is not Rook || rook.Color != color)
        {
            throw new DomainException(
                "Castling rook was not found.");
        }

        var emptyColumns = shortCastling
            ? new[] { 6, 7 }
            : new[] { 2, 3, 4 };

        foreach (var column in emptyColumns)
        {
            if (GetPieceAt(new BoardPosition(row, column)) is not null)
            {
                throw new DomainException(
                    "Castling path must be empty.");
            }
        }

        if (GetPieceAt(move.To) is not null ||
            GetPieceAt(rookTargetPosition) is not null)
        {
            throw new DomainException(
                "Castling destination must be empty.");
        }

        king.MoveTo(move.To);
        rook.MoveTo(rookTargetPosition);
    }

    private static void ValidatePromotion(Piece piece, Move move)
    {
        if (piece is not Pawn)
        {
            throw new DomainException(
                "Only a pawn can be promoted.");
        }

        var promotionRow = piece.Color == Color.White ? 1 : 8;
        var previousRow = piece.Color == Color.White ? 2 : 7;

        if (move.To.Row != promotionRow ||
            move.From.Row != previousRow)
        {
            throw new DomainException(
                "Invalid pawn promotion position.");
        }

        if (move.Promotion is not (
            PieceType.Queen or
            PieceType.Rook or
            PieceType.Bishop or
            PieceType.Knight))
        {
            throw new DomainException(
                "Invalid promotion piece.");
        }
    }

    private void ValidatePawnDoubleMove(
        Piece piece,
        Move move)
    {
        var startRow = piece.Color == Color.White ? 7 : 2;
        var direction = piece.Color == Color.White ? -1 : 1;

        if (piece is not Pawn ||
            move.From.Row != startRow ||
            move.To.Row - move.From.Row != direction * 2 ||
            move.From.Column != move.To.Column)
        {
            throw new DomainException(
                "Invalid pawn double move.");
        }

        var middlePosition = new BoardPosition(
            move.From.Row + direction,
            move.From.Column);

        if (GetPieceAt(middlePosition) is not null ||
            GetPieceAt(move.To) is not null)
        {
            throw new DomainException(
                "Pawn cannot jump over or capture a piece with a double move.");
        }
    }

    private static CastlingRights UpdateCastlingRights(
        CastlingRights rights,
        Piece movedPiece,
        BoardPosition from,
        Piece? capturedPiece)
    {
        if (movedPiece is King)
        {
            rights &= movedPiece.Color == Color.White
                ? ~(CastlingRights.WhiteKingSide |
                    CastlingRights.WhiteQueenSide)
                : ~(CastlingRights.BlackKingSide |
                    CastlingRights.BlackQueenSide);
        }

        if (movedPiece is Rook)
        {
            rights = RemoveRookRights(
                rights,
                movedPiece.Color,
                from);
        }

        if (capturedPiece is Rook)
        {
            rights = RemoveRookRights(
                rights,
                capturedPiece.Color,
                capturedPiece.Position);
        }

        return rights;
    }

    private static CastlingRights RemoveRookRights(
        CastlingRights rights,
        Color color,
        BoardPosition position)
    {
        if (color == Color.White && position.Row == 8)
        {
            if (position.Column == 1)
                rights &= ~CastlingRights.WhiteQueenSide;

            if (position.Column == 8)
                rights &= ~CastlingRights.WhiteKingSide;
        }

        if (color == Color.Black && position.Row == 1)
        {
            if (position.Column == 1)
                rights &= ~CastlingRights.BlackQueenSide;

            if (position.Column == 8)
                rights &= ~CastlingRights.BlackKingSide;
        }

        return rights;
    }

    private static Piece CreatePromotedPiece(
        PieceType type,
        Color color,
        BoardPosition position)
    {
        Piece piece = type switch
        {
            PieceType.Queen => new Queen(color, position),
            PieceType.Rook => new Rook(color, position),
            PieceType.Bishop => new Bishop(color, position),
            PieceType.Knight => new Knight(color, position),
            _ => throw new DomainException(
                "Invalid promotion piece.")
        };

        piece.RestoreState(position, true);

        return piece;
    }

    private static Piece CreatePiece(PieceSetup setup)
    {
        Piece piece = setup.Type switch
        {
            PieceType.Pawn => new Pawn(setup.Color, setup.Position),
            PieceType.Rook => new Rook(setup.Color, setup.Position),
            PieceType.Knight => new Knight(setup.Color, setup.Position),
            PieceType.Bishop => new Bishop(setup.Color, setup.Position),
            PieceType.Queen => new Queen(setup.Color, setup.Position),
            PieceType.King => new King(setup.Color, setup.Position),
            _ => throw new ArgumentOutOfRangeException(nameof(setup.Type))
        };

        piece.RestoreState(
            setup.Position,
            setup.HasMoved);

        return piece;
    }

    private static PieceSetup ToPieceSetup(Piece piece)
    {
        return new PieceSetup
        {
            Type = GetPieceType(piece),
            Color = piece.Color,
            Position = piece.Position,
            HasMoved = piece.HasMoved
        };
    }

    private static PieceType GetPieceType(Piece piece)
    {
        return piece switch
        {
            Pawn => PieceType.Pawn,
            Rook => PieceType.Rook,
            Knight => PieceType.Knight,
            Bishop => PieceType.Bishop,
            Queen => PieceType.Queen,
            King => PieceType.King,
            _ => throw new DomainException(
                $"Unsupported piece type: {piece.GetType().Name}.")
        };
    }

    private static ChessPosition CreatePositionFromSetup(
        ChessBoardSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var rights = CastlingRights.None;

        var whiteKing = setup.Pieces.FirstOrDefault(piece =>
            piece.Type == PieceType.King &&
            piece.Color == Color.White &&
            piece.Position == new BoardPosition(8, 5) &&
            !piece.HasMoved);

        var blackKing = setup.Pieces.FirstOrDefault(piece =>
            piece.Type == PieceType.King &&
            piece.Color == Color.Black &&
            piece.Position == new BoardPosition(1, 5) &&
            !piece.HasMoved);

        if (whiteKing is not null)
        {
            if (setup.Pieces.Any(piece =>
                piece.Type == PieceType.Rook &&
                piece.Color == Color.White &&
                piece.Position == new BoardPosition(8, 8) &&
                !piece.HasMoved))
            {
                rights |= CastlingRights.WhiteKingSide;
            }

            if (setup.Pieces.Any(piece =>
                piece.Type == PieceType.Rook &&
                piece.Color == Color.White &&
                piece.Position == new BoardPosition(8, 1) &&
                !piece.HasMoved))
            {
                rights |= CastlingRights.WhiteQueenSide;
            }
        }

        if (blackKing is not null)
        {
            if (setup.Pieces.Any(piece =>
                piece.Type == PieceType.Rook &&
                piece.Color == Color.Black &&
                piece.Position == new BoardPosition(1, 8) &&
                !piece.HasMoved))
            {
                rights |= CastlingRights.BlackKingSide;
            }

            if (setup.Pieces.Any(piece =>
                piece.Type == PieceType.Rook &&
                piece.Color == Color.Black &&
                piece.Position == new BoardPosition(1, 1) &&
                !piece.HasMoved))
            {
                rights |= CastlingRights.BlackQueenSide;
            }
        }

        return new ChessPosition(
            Color.White,
            rights,
            null,
            0,
            1);
    }

    private static Color Opponent(Color color)
    {
        return color == Color.White
            ? Color.Black
            : Color.White;
    }

    private void ValidateBoard()
    {
        if (_pieces.GroupBy(piece => piece.Position)
            .Any(group => group.Count() > 1))
        {
            throw new DomainException(
                "Multiple pieces cannot occupy the same position.");
        }
    }

    private sealed record BoardSnapshot(
        List<PieceSetup> Pieces,
        ChessPosition Position,
        Move? LastMove);
}
