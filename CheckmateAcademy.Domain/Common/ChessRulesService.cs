
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Services;

public static class ChessRulesService
{
    public static IReadOnlyList<Move> GetLegalMoves(ChessBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);

        return GetLegalMovesForCurrentSide(board);
    }

    public static IReadOnlyList<Move> GetLegalMoves(
        ChessBoard board,
        Color color)
    {
        ArgumentNullException.ThrowIfNull(board);
        ValidateColor(color);

        if (color == board.Position.SideToMove)
            return GetLegalMovesForCurrentSide(board);

        var position = new ChessPosition(
            color,
            board.Position.CastlingRights,
            null,
            board.Position.HalfmoveClock,
            board.Position.FullmoveNumber);

        var simulationBoard = new ChessBoard(
            board.CreateSetup(),
            position);

        return GetLegalMovesForCurrentSide(simulationBoard);
    }

    public static IReadOnlyList<Move> GetLegalMoves(
        ChessBoard board,
        BoardPosition position)
    {
        ArgumentNullException.ThrowIfNull(board);

        var piece = board.GetPieceAt(position);

        if (piece is null || piece.Color != board.Position.SideToMove)
            return [];

        return GetLegalMovesForCurrentSide(board)
            .Where(move => move.From == position)
            .ToList();
    }

    public static bool IsValidMove(ChessBoard board, Move move)
    {
        return IsLegalMove(board, move);
    }

    public static bool IsLegalMove(ChessBoard board, Move move)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(move);

        var piece = board.GetPieceAt(move.From);

        if (piece is null || piece.Color != board.Position.SideToMove)
            return false;

        var target = board.GetPieceAt(move.To);

        if (target is not null &&
            (target.Color == piece.Color || target is King))
        {
            return false;
        }

        if (!GetPseudoLegalMoves(board, move.From).Contains(move))
            return false;

        var simulation = board.CreateSimulation();

        simulation.ApplyMoveUnchecked(move);

        return !IsKingInCheck(simulation, piece.Color);
    }

    public static bool IsSquareAttacked(
        ChessBoard board,
        BoardPosition position,
        Color attackingColor)
    {
        ArgumentNullException.ThrowIfNull(board);
        ValidateColor(attackingColor);

        foreach (var piece in board.Pieces)
        {
            if (piece.Color != attackingColor)
                continue;

            if (piece is Pawn)
            {
                var direction = attackingColor == Color.White ? -1 : 1;

                var rowDifference = position.Row - piece.Position.Row;
                var columnDifference = Math.Abs(
                    position.Column - piece.Position.Column);

                if (rowDifference == direction && columnDifference == 1)
                    return true;

                continue;
            }

            if (!piece.IsValidMove(position))
                continue;

            if (piece is Knight || piece is King)
                return true;

            if (IsPathClear(board, piece.Position, position))
                return true;
        }

        return false;
    }

    public static bool IsKingInCheck(
        ChessBoard board,
        Color color)
    {
        ArgumentNullException.ThrowIfNull(board);
        ValidateColor(color);

        var kings = board.Pieces
            .OfType<King>()
            .Where(piece => piece.Color == color)
            .ToList();

        if (kings.Count != 1)
        {
            throw new DomainException(
                $"На доске должен находиться ровно один король цвета {color}.");
        }

        return IsSquareAttacked(
            board,
            kings[0].Position,
            Opposite(color));
    }

    public static bool IsCheckmate(
        ChessBoard board,
        Color color)
    {
        ArgumentNullException.ThrowIfNull(board);
        ValidateColor(color);

        return IsKingInCheck(board, color) &&
               GetLegalMoves(board, color).Count == 0;
    }

    public static bool IsStalemate(
        ChessBoard board,
        Color color)
    {
        ArgumentNullException.ThrowIfNull(board);
        ValidateColor(color);

        return !IsKingInCheck(board, color) &&
               GetLegalMoves(board, color).Count == 0;
    }

    private static IReadOnlyList<Move> GetLegalMovesForCurrentSide(
        ChessBoard board)
    {
        var result = new List<Move>();

        foreach (var piece in board.Pieces)
        {
            if (piece.Color != board.Position.SideToMove)
                continue;

            foreach (var move in GetPseudoLegalMoves(board, piece.Position))
            {
                var simulation = board.CreateSimulation();

                simulation.ApplyMoveUnchecked(move);

                if (!IsKingInCheck(simulation, piece.Color))
                    result.Add(move);
            }
        }

        return result;
    }

    private static IReadOnlyList<Move> GetPseudoLegalMoves(
        ChessBoard board,
        BoardPosition from)
    {
        var piece = board.GetPieceAt(from);

        if (piece is null)
            return [];

        return piece switch
        {
            Pawn pawn => GetPawnMoves(board, pawn),
            Knight knight => GetKnightMoves(board, knight),
            Bishop bishop => GetSlidingMoves(board, bishop, true, false),
            Rook rook => GetSlidingMoves(board, rook, false, true),
            Queen queen => GetSlidingMoves(board, queen, true, true),
            King king => GetKingMoves(board, king),
            _ => []
        };
    }

    private static IReadOnlyList<Move> GetPawnMoves(
        ChessBoard board,
        Pawn pawn)
    {
        var result = new List<Move>();

        var direction = pawn.Color == Color.White ? -1 : 1;
        var startRow = pawn.Color == Color.White ? 7 : 2;
        var promotionRow = pawn.Color == Color.White ? 1 : 8;

        var from = pawn.Position;
        var nextRow = from.Row + direction;

        if (nextRow is < 1 or > 8)
            return result;

        var forward = new BoardPosition(nextRow, from.Column);

        if (board.GetPieceAt(forward) is null)
        {
            AddPawnMove(result, from, forward, promotionRow);

            var doubleRow = from.Row + direction * 2;

            if (from.Row == startRow)
            {
                var doubleForward = new BoardPosition(
                    doubleRow,
                    from.Column);

                if (board.GetPieceAt(doubleForward) is null)
                    result.Add(new Move(from, doubleForward));
            }
        }

        foreach (var columnOffset in new[] { -1, 1 })
        {
            var targetColumn = from.Column + columnOffset;

            if (targetColumn is < 1 or > 8)
                continue;

            var targetPosition = new BoardPosition(
                nextRow,
                targetColumn);

            var targetPiece = board.GetPieceAt(targetPosition);

            if (targetPiece is not null)
            {
                if (targetPiece.Color != pawn.Color &&
                    targetPiece is not King)
                {
                    AddPawnMove(
                        result,
                        from,
                        targetPosition,
                        promotionRow);
                }

                continue;
            }

            if (board.Position.EnPassantTarget != targetPosition)
                continue;

            var capturedPawnPosition = new BoardPosition(
                from.Row,
                targetColumn);

            var capturedPawn = board.GetPieceAt(capturedPawnPosition);

            var expectedCapturedPawnRow = pawn.Color == Color.White
                ? 4
                : 5;

            if (capturedPawn is Pawn &&
                capturedPawn.Color != pawn.Color &&
                capturedPawn.Position.Row == expectedCapturedPawnRow)
            {
                result.Add(new Move(
                    from,
                    targetPosition,
                    MoveType.EnPassant));
            }
        }

        return result;
    }

    private static void AddPawnMove(
        ICollection<Move> moves,
        BoardPosition from,
        BoardPosition to,
        int promotionRow)
    {
        if (to.Row != promotionRow)
        {
            moves.Add(new Move(from, to));
            return;
        }

        moves.Add(new Move(from, to, promotion: PieceType.Queen));
        moves.Add(new Move(from, to, promotion: PieceType.Rook));
        moves.Add(new Move(from, to, promotion: PieceType.Bishop));
        moves.Add(new Move(from, to, promotion: PieceType.Knight));
    }

    private static IReadOnlyList<Move> GetKnightMoves(
        ChessBoard board,
        Knight knight)
    {
        var result = new List<Move>();

        var offsets = new[]
        {
            (-2, -1), (-2, 1),
            (-1, -2), (-1, 2),
            (1, -2), (1, 2),
            (2, -1), (2, 1)
        };

        foreach (var (rowOffset, columnOffset) in offsets)
        {
            var row = knight.Position.Row + rowOffset;
            var column = knight.Position.Column + columnOffset;

            if (row is < 1 or > 8 || column is < 1 or > 8)
                continue;

            var target = new BoardPosition(row, column);
            var targetPiece = board.GetPieceAt(target);

            if (targetPiece is null ||
                (targetPiece.Color != knight.Color &&
                 targetPiece is not King))
            {
                result.Add(new Move(knight.Position, target));
            }
        }

        return result;
    }

    private static IReadOnlyList<Move> GetSlidingMoves(
        ChessBoard board,
        Piece piece,
        bool diagonal,
        bool straight)
    {
        var result = new List<Move>();

        var directions = new List<(int Row, int Column)>();

        if (diagonal)
        {
            directions.AddRange(
            [
                (-1, -1),
                (-1, 1),
                (1, -1),
                (1, 1)
            ]);
        }

        if (straight)
        {
            directions.AddRange(
            [
                (-1, 0),
                (1, 0),
                (0, -1),
                (0, 1)
            ]);
        }

        foreach (var (rowDirection, columnDirection) in directions)
        {
            var row = piece.Position.Row + rowDirection;
            var column = piece.Position.Column + columnDirection;

            while (row is >= 1 and <= 8 &&
                   column is >= 1 and <= 8)
            {
                var target = new BoardPosition(row, column);
                var targetPiece = board.GetPieceAt(target);

                if (targetPiece is null)
                {
                    result.Add(new Move(piece.Position, target));
                }
                else
                {
                    if (targetPiece.Color != piece.Color &&
                        targetPiece is not King)
                    {
                        result.Add(new Move(piece.Position, target));
                    }

                    break;
                }

                row += rowDirection;
                column += columnDirection;
            }
        }

        return result;
    }

    private static IReadOnlyList<Move> GetKingMoves(
        ChessBoard board,
        King king)
    {
        var result = new List<Move>();

        for (var rowOffset = -1; rowOffset <= 1; rowOffset++)
        {
            for (var columnOffset = -1; columnOffset <= 1; columnOffset++)
            {
                if (rowOffset == 0 && columnOffset == 0)
                    continue;

                var row = king.Position.Row + rowOffset;
                var column = king.Position.Column + columnOffset;

                if (row is < 1 or > 8 || column is < 1 or > 8)
                    continue;

                var target = new BoardPosition(row, column);
                var targetPiece = board.GetPieceAt(target);

                if (targetPiece is null ||
                    (targetPiece.Color != king.Color &&
                     targetPiece is not King))
                {
                    result.Add(new Move(king.Position, target));
                }
            }
        }

        AddCastlingMoves(board, king, result);

        return result;
    }

    private static void AddCastlingMoves(
        ChessBoard board,
        King king,
        ICollection<Move> moves)
    {
        var color = king.Color;
        var row = color == Color.White ? 8 : 1;

        if (king.Position != new BoardPosition(row, 5))
            return;

        if (IsKingInCheck(board, color))
            return;

        var rights = board.Position.CastlingRights;

        var kingSideRight = color == Color.White
            ? CastlingRights.WhiteKingSide
            : CastlingRights.BlackKingSide;

        var queenSideRight = color == Color.White
            ? CastlingRights.WhiteQueenSide
            : CastlingRights.BlackQueenSide;

        var kingSideRook = board.GetPieceAt(
            new BoardPosition(row, 8));

        if (rights.HasFlag(kingSideRight) &&
            kingSideRook is Rook &&
            kingSideRook.Color == color &&
            board.GetPieceAt(new BoardPosition(row, 6)) is null &&
            board.GetPieceAt(new BoardPosition(row, 7)) is null &&
            !IsSquareAttackedAfterKingMove(
                board,
                king,
                new BoardPosition(row, 6),
                Opposite(color)) &&
            !IsSquareAttackedAfterKingMove(
                board,
                king,
                new BoardPosition(row, 7),
                Opposite(color)))
        {
            moves.Add(new Move(
                king.Position,
                new BoardPosition(row, 7),
                MoveType.Castling));
        }

        var queenSideRook = board.GetPieceAt(
            new BoardPosition(row, 1));

        if (rights.HasFlag(queenSideRight) &&
            queenSideRook is Rook &&
            queenSideRook.Color == color &&
            board.GetPieceAt(new BoardPosition(row, 2)) is null &&
            board.GetPieceAt(new BoardPosition(row, 3)) is null &&
            board.GetPieceAt(new BoardPosition(row, 4)) is null &&
            !IsSquareAttackedAfterKingMove(
                board,
                king,
                new BoardPosition(row, 4),
                Opposite(color)) &&
            !IsSquareAttackedAfterKingMove(
                board,
                king,
                new BoardPosition(row, 3),
                Opposite(color)))
        {
            moves.Add(new Move(
                king.Position,
                new BoardPosition(row, 3),
                MoveType.Castling));
        }
    }

    private static bool IsSquareAttackedAfterKingMove(
        ChessBoard board,
        King king,
        BoardPosition target,
        Color attackingColor)
    {
        var simulation = board.CreateSimulation();

        simulation.ApplyMoveUnchecked(
            new Move(king.Position, target));

        return IsSquareAttacked(
            simulation,
            target,
            attackingColor);
    }

    private static bool IsPathClear(
        ChessBoard board,
        BoardPosition from,
        BoardPosition to)
    {
        var rowDirection = Math.Sign(to.Row - from.Row);
        var columnDirection = Math.Sign(to.Column - from.Column);

        var row = from.Row + rowDirection;
        var column = from.Column + columnDirection;

        while (row != to.Row || column != to.Column)
        {
            if (board.GetPieceAt(new BoardPosition(row, column)) is not null)
                return false;

            row += rowDirection;
            column += columnDirection;
        }

        return true;
    }

    private static void ValidateColor(Color color)
    {
        if (!Enum.IsDefined(color))
            throw new DomainException("Некорректный цвет фигуры.");
    }

    private static Color Opposite(Color color)
    {
        return color == Color.White
            ? Color.Black
            : Color.White;
    }
}
