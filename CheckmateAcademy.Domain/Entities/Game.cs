using CheckmateAcademy.Domain.Common;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities
{
    public class Game
    {
        public int Id { get; private set; }
        public int UserId { get; private set; }
        public int BotId { get; private set; }
        public Color PlayerColor { get; private set; }
        public FenPosition InitialPosition { get; private set; }
        public ChessBoard ChessBoard { get; private set; }
        public GameStatus Status { get; private set; }
        public Color? Winner { get; private set; }
        public bool IsFinished => Status != GameStatus.InProgress;
        public DateTime? StartedAt { get; private set; }

        private readonly List<Move> _moves = [];
        public IReadOnlyCollection<Move> Moves => _moves.AsReadOnly();

        private readonly List<string> _positionHistory = [];

        public bool CanUndo => _moves.Count > 0;

        public bool CanClaimDrawByThreefoldRepetition =>
            !IsFinished && GetCurrentPositionRepetitionCount() >= 3;

        public bool CanClaimDrawByFiftyMoveRule =>
            !IsFinished && ChessBoard.Position.HalfmoveClock >= 100;

        public Game(
            int id,
            int userId,
            int botId,
            Color playerColor = Color.White)
            : this(
                id,
                userId,
                botId,
                CreateInitialFenPosition(),
                playerColor,
                DateTime.UtcNow)
        {
        }

        public Game(
            int id,
            int userId,
            int botId,
            ChessBoardSetup initialPosition,
            Color playerColor = Color.White)
            : this(
                id,
                userId,
                botId,
                CreateFenPosition(initialPosition),
                playerColor,
                DateTime.UtcNow)
        {
        }

        public Game(
            int id,
            int userId,
            int botId,
            FenPosition initialPosition,
            Color playerColor = Color.White)
            : this(
                id,
                userId,
                botId,
                initialPosition,
                playerColor,
                DateTime.UtcNow)
        {
        }

        public Game(
            int id,
            int userId,
            int botId,
            FenPosition initialPosition,
            Color playerColor,
            DateTime? startedAt)
        {
            DomainValidation.PositiveId(id, nameof(id));
            DomainValidation.PositiveId(userId, nameof(userId));
            DomainValidation.PositiveId(botId, nameof(botId));
            DomainValidation.NotNull(initialPosition, nameof(initialPosition));

            if (!Enum.IsDefined(playerColor))
                throw new DomainException("Invalid player color.");

            Id = id;
            UserId = userId;
            BotId = botId;
            PlayerColor = playerColor;
            StartedAt = startedAt;

            InitialPosition = initialPosition;
            ChessBoard = CreateBoard(initialPosition);

            Status = GameStatus.InProgress;

            _positionHistory.Add(GetPositionKey(ChessBoard));
        }

        public void MakeMove(Move move)
        {
            DomainValidation.NotNull(move, nameof(move));

            if (IsFinished)
                throw new DomainException("The game has already finished.");

            ChessBoard.MakeMove(move);
            _moves.Add(move);

            _positionHistory.Add(GetPositionKey(ChessBoard));

            UpdateGameStatus();
        }

        public void Resign()
        {
            if (IsFinished)
                throw new DomainException("The game has already finished.");

            Winner = PlayerColor == Color.White
                ? Color.Black
                : Color.White;

            Status = Winner == Color.White
                ? GameStatus.WhiteWon
                : GameStatus.BlackWon;
        }

        public void RestorePersistedResult(
            GameStatus status,
            Color? winner)
        {
            if (!Enum.IsDefined(status))
                throw new DomainException("Invalid game status.");

            bool isValidResult = status switch
            {
                GameStatus.InProgress => winner is null,
                GameStatus.WhiteWon => winner == Color.White,
                GameStatus.BlackWon => winner == Color.Black,
                GameStatus.Draw => winner is null,
                _ => false
            };

            if (!isValidResult)
                throw new DomainException("Invalid persisted game result.");

            Status = status;
            Winner = winner;
        }

        public void UndoLastMove()
        {
            if (!CanUndo)
                throw new DomainException("There are no moves to undo.");

            ChessBoard.UndoMove();

            _moves.RemoveAt(_moves.Count - 1);
            _positionHistory.RemoveAt(_positionHistory.Count - 1);

            Status = GameStatus.InProgress;
            Winner = null;

            UpdateGameStatus();
        }

        public void Restart()
        {
            ChessBoard = CreateBoard(InitialPosition);

            _moves.Clear();
            _positionHistory.Clear();

            _positionHistory.Add(GetPositionKey(ChessBoard));

            Status = GameStatus.InProgress;
            Winner = null;
        }

        public void ClaimDrawByThreefoldRepetition()
        {
            if (!CanClaimDrawByThreefoldRepetition)
            {
                throw new DomainException(
                    "Threefold repetition has not occurred.");
            }

            SetDraw();
        }

        public void ClaimDrawByFiftyMoveRule()
        {
            if (!CanClaimDrawByFiftyMoveRule)
            {
                throw new DomainException(
                    "The fifty-move rule conditions have not been met.");
            }

            SetDraw();
        }

        private void UpdateGameStatus()
        {
            var sideToMove = ChessBoard.Position.SideToMove;

            if (ChessBoard.IsCheckmate(sideToMove))
            {
                Winner = sideToMove == Color.White
                    ? Color.Black
                    : Color.White;

                Status = Winner == Color.White
                    ? GameStatus.WhiteWon
                    : GameStatus.BlackWon;

                return;
            }

            if (ChessBoard.IsStalemate(sideToMove))
            {
                SetDraw();
                return;
            }

            if (ChessBoard.Position.HalfmoveClock >= 150)
            {
                SetDraw();
                return;
            }

            if (GetCurrentPositionRepetitionCount() >= 5)
            {
                SetDraw();
                return;
            }

            if (HasInsufficientMaterial())
                SetDraw();
        }

        private void SetDraw()
        {
            Winner = null;
            Status = GameStatus.Draw;
        }

        private int GetCurrentPositionRepetitionCount()
        {
            if (_positionHistory.Count == 0)
                return 0;

            var currentPosition = _positionHistory[^1];

            return _positionHistory.Count(
                position => position == currentPosition);
        }

        private static string GetPositionKey(ChessBoard board)
        {
            var pieces = board.Pieces
                .OrderBy(piece => piece.Position.Row)
                .ThenBy(piece => piece.Position.Column)
                .Select(piece =>
                    $"{GetPieceSymbol(piece)}" +
                    $"{(piece.Color == Color.White ? 'w' : 'b')}" +
                    $"{piece.Position.Row}" +
                    $"{piece.Position.Column}");

            var castlingRights = (int)board.Position.CastlingRights;

            var enPassantTarget = board.GetLegalMoves()
                .Any(move => move.Type == MoveType.EnPassant)
                ? board.Position.EnPassantTarget?.ToString() ?? "-"
                : "-";

            return string.Join(
                "|",
                string.Join(",", pieces),
                board.Position.SideToMove,
                castlingRights,
                enPassantTarget);
        }

        private static char GetPieceSymbol(Piece piece)
        {
            return piece switch
            {
                Pawn => 'P',
                Rook => 'R',
                Knight => 'N',
                Bishop => 'B',
                Queen => 'Q',
                King => 'K',
                _ => throw new DomainException(
                    $"Unsupported piece type: {piece.GetType().Name}.")
            };
        }

        private bool HasInsufficientMaterial()
        {
            var pieces = ChessBoard.Pieces
                .Where(piece => piece is not King)
                .ToList();

            if (pieces.Count == 0)
                return true;

            if (pieces.Any(piece =>
                piece is Pawn or Rook or Queen))
                return false;

            if (pieces.Count == 1)
                return true;

            if (pieces.All(piece => piece is Bishop))
            {
                var squareColors = pieces
                    .Select(piece =>
                        (piece.Position.Row + piece.Position.Column) % 2)
                    .Distinct()
                    .Count();

                return squareColors == 1;
            }

            if (pieces.Count == 2 &&
                pieces.All(piece => piece is Knight))
            {
                var whiteKnights = pieces.Count(
                    piece => piece.Color == Color.White);

                var blackKnights = pieces.Count(
                    piece => piece.Color == Color.Black);

                return whiteKnights == 2 && blackKnights == 0 ||
                       blackKnights == 2 && whiteKnights == 0;
            }

            return false;
        }

        private static ChessBoard CreateBoard(FenPosition position)
        {
            var castlingRights = ParseCastlingRights(
                position.CastlingAvailability);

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

        private static FenPosition CreateInitialFenPosition()
        {
            var setup = CreateDefaultSetup();

            return new FenPosition(
                setup,
                Color.White,
                "KQkq",
                null,
                0,
                1);
        }

        private static FenPosition CreateFenPosition(
            ChessBoardSetup setup)
        {
            ArgumentNullException.ThrowIfNull(setup);

            var board = new ChessBoard(setup);

            return new FenPosition(
                setup,
                board.Position.SideToMove,
                GetCastlingAvailability(board.Position.CastlingRights),
                board.Position.EnPassantTarget,
                board.Position.HalfmoveClock,
                board.Position.FullmoveNumber);
        }

        private static ChessBoardSetup CreateDefaultSetup()
        {
            var pieces = StartPositionInitializer.InitializePieces()
                .Select(piece => new PieceSetup
                {
                    Type = GetPieceType(piece),
                    Color = piece.Color,
                    Position = piece.Position,
                    HasMoved = piece.HasMoved
                });

            return new ChessBoardSetup(pieces);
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

        private static CastlingRights ParseCastlingRights(string value)
        {
            if (value == "-")
                return CastlingRights.None;

            CastlingRights rights = CastlingRights.None;

            foreach (var symbol in value)
            {
                var right = symbol switch
                {
                    'K' => CastlingRights.WhiteKingSide,
                    'Q' => CastlingRights.WhiteQueenSide,
                    'k' => CastlingRights.BlackKingSide,
                    'q' => CastlingRights.BlackQueenSide,
                    _ => throw new DomainException(
                        $"Invalid castling availability: {value}.")
                };

                if (rights.HasFlag(right))
                {
                    throw new DomainException(
                        $"Duplicate castling availability: {value}.");
                }

                rights |= right;
            }

            return rights;
        }

        private static string GetCastlingAvailability(
            CastlingRights rights)
        {
            if (rights == CastlingRights.None)
                return "-";

            var result = new System.Text.StringBuilder();

            if (rights.HasFlag(CastlingRights.WhiteKingSide))
                result.Append('K');

            if (rights.HasFlag(CastlingRights.WhiteQueenSide))
                result.Append('Q');

            if (rights.HasFlag(CastlingRights.BlackKingSide))
                result.Append('k');

            if (rights.HasFlag(CastlingRights.BlackQueenSide))
                result.Append('q');

            return result.ToString();
        }
    }
}
