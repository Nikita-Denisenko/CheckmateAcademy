
using CheckmateAcademy.Application.DTOs.Requests.Games;
using CheckmateAcademy.Application.DTOs.Responses.Bots;
using CheckmateAcademy.Application.DTOs.Responses.Games;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.Services
{
    public sealed class GameService : IGameService
    {
        private readonly IGameRepository _gameRepository;
        private readonly IBotService _botService;
        private readonly IChessEngine _chessEngine;
        private readonly IFenConverter _fenConverter;
        private readonly ICurrentUserService _currentUserService;

        public GameService(
            IGameRepository gameRepository,
            IBotService botService,
            IChessEngine chessEngine,
            IFenConverter fenConverter,
            ICurrentUserService currentUserService)
        {
            ArgumentNullException.ThrowIfNull(gameRepository);
            ArgumentNullException.ThrowIfNull(botService);
            ArgumentNullException.ThrowIfNull(chessEngine);
            ArgumentNullException.ThrowIfNull(fenConverter);
            ArgumentNullException.ThrowIfNull(currentUserService);

            _gameRepository = gameRepository;
            _botService = botService;
            _chessEngine = chessEngine;
            _fenConverter = fenConverter;
            _currentUserService = currentUserService;
        }

        public async Task<GameResponse> StartGameAsync(
            StartGameRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            int userId = GetCurrentUserId();

            BotResponse? bot = await _botService.GetBotByIdAsync(
                request.BotId,
                ct);

            if (bot is null)
            {
                throw new InvalidOperationException(
                    $"Бот с идентификатором {request.BotId} не найден.");
            }

            Game? unfinishedGame =
                await _gameRepository.GetUnfinishedGameByUserAndBotAsync(
                    userId,
                    bot.Id,
                    ct);

            if (unfinishedGame is not null)
                return ToResponse(unfinishedGame);

            Color playerColor = request.PlayerColor ??
                (Random.Shared.Next(2) == 0
                    ? Color.White
                    : Color.Black);

            int gameId = await _gameRepository.GetNextIdAsync(ct);

            Game game = new(
                gameId,
                userId,
                bot.Id,
                playerColor);

            await _gameRepository.CreateGameAsync(game, ct);

            return ToResponse(game);
        }

        public async Task<bool> HasUnfinishedGameAsync(
            int botId,
            CancellationToken ct = default)
        {
            int userId = GetCurrentUserId();

            Game? unfinishedGame =
                await _gameRepository.GetUnfinishedGameByUserAndBotAsync(
                    userId,
                    botId,
                    ct);

            return unfinishedGame is not null;
        }

        public async Task<GameResponse> MakeMoveAsync(
            MakeGameMoveRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            int userId = GetCurrentUserId();

            Game? game = await _gameRepository.GetGameByIdAsync(
                request.GameId,
                ct);

            if (game is null || game.UserId != userId)
            {
                throw new InvalidOperationException(
                    "Игра не найдена.");
            }

            if (game.IsFinished)
            {
                throw new InvalidOperationException(
                    "Игра уже завершена.");
            }

            if (game.ChessBoard.Position.SideToMove != game.PlayerColor)
            {
                throw new InvalidOperationException(
                    "Сейчас не ваш ход.");
            }

            Move playerMove = FindLegalMove(
                game.ChessBoard,
                request.Move);

            game.MakeMove(playerMove);

            await _gameRepository.UpdateGameAsync(game, ct);

            if (game.IsFinished)
                return ToResponse(game);

            return await MakeBotMoveAsync(game.Id, ct);
        }

        public async Task<GameResponse> MakeBotMoveAsync(
            int gameId,
            CancellationToken ct = default)
        {
            int userId = GetCurrentUserId();

            Game? game = await _gameRepository.GetGameByIdAsync(
                gameId,
                ct);

            if (game is null || game.UserId != userId)
            {
                throw new InvalidOperationException(
                    "Игра не найдена.");
            }

            if (game.IsFinished)
                return ToResponse(game);

            if (game.ChessBoard.Position.SideToMove == game.PlayerColor)
            {
                throw new InvalidOperationException(
                    "Сейчас очередь игрока, а не бота.");
            }

            BotResponse? bot = await _botService.GetBotByIdAsync(
                game.BotId,
                ct);

            if (bot is null)
            {
                throw new InvalidOperationException(
                    $"Бот с идентификатором {game.BotId} не найден.");
            }

            await ExecuteBotMoveAsync(game, bot, ct);

            await _gameRepository.UpdateGameAsync(game, ct);

            return ToResponse(game);
        }

        public async Task<GameResponse> ResignGameAsync(
            int gameId,
            CancellationToken ct = default)
        {
            int userId = GetCurrentUserId();

            Game? game = await _gameRepository.GetGameByIdAsync(
                gameId,
                ct);

            if (game is null || game.UserId != userId)
            {
                throw new InvalidOperationException(
                    "Игра не найдена.");
            }

            game.Resign();

            await _gameRepository.UpdateGameAsync(game, ct);

            return ToResponse(game);
        }

        public async Task<GameResponse?> GetGameAsync(
            GetGameRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            int userId = GetCurrentUserId();

            Game? game = await _gameRepository.GetGameByIdAsync(
                request.GameId,
                ct);

            if (game is null || game.UserId != userId)
                return null;

            return ToResponse(game);
        }

        public async Task<List<GameResponse>> GetAllGamesAsync(
            GetAllGameRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            int userId = ResolveUserId(request.UserId);

            List<Game> games = await _gameRepository.GetAllGamesAsync(ct);

            return games
                .Where(game => game.UserId == userId)
                .Select(ToResponse)
                .ToList();
        }

        public async Task DeleteGameAsync(
            int id,
            CancellationToken ct = default)
        {
            int userId = GetCurrentUserId();

            Game? game = await _gameRepository.GetGameByIdAsync(id, ct);

            if (game is null || game.UserId != userId)
            {
                throw new InvalidOperationException(
                    "Игра не найдена.");
            }

            await _gameRepository.DeleteGameAsync(id, ct);
        }

        private async Task ExecuteBotMoveAsync(
            Game game,
            BotResponse bot,
            CancellationToken ct)
        {
            if (game.IsFinished)
                return;

            if (game.ChessBoard.Position.SideToMove == game.PlayerColor)
            {
                throw new InvalidOperationException(
                    "Сейчас очередь игрока, а не бота.");
            }

            string fen = GetCurrentFen(game);

            string bestMove = await _chessEngine.GetBestMoveForSkillAsync(
                fen,
                bot.EngineSkillLevel,
                bot.ThinkTimeMilliseconds,
                ct);

            Move botMove = FindLegalMove(
                game.ChessBoard,
                bestMove);

            game.MakeMove(botMove);
        }

        private int ResolveUserId(int? requestedUserId)
        {
            return requestedUserId ?? GetCurrentUserId();
        }

        private int GetCurrentUserId()
        {
            if (!_currentUserService.IsAuthenticated ||
                _currentUserService.UserId is null)
            {
                throw new UnauthorizedAccessException(
                    "Пользователь не авторизован.");
            }

            return _currentUserService.UserId.Value;
        }

        private static Move FindLegalMove(
            ChessBoard board,
            string uciMove)
        {
            if (string.IsNullOrWhiteSpace(uciMove))
            {
                throw new ArgumentException(
                    "Ход не может быть пустым.",
                    nameof(uciMove));
            }

            string normalizedMove = uciMove.Trim().ToLowerInvariant();

            Move? move = board
                .GetLegalMoves()
                .FirstOrDefault(candidate =>
                    string.Equals(
                        ToUci(candidate),
                        normalizedMove,
                        StringComparison.OrdinalIgnoreCase));

            return move ?? throw new InvalidOperationException(
                $"Недопустимый ход: {uciMove}.");
        }

        private static string ToUci(Move move)
        {
            string from = ToAlgebraic(move.From);
            string to = ToAlgebraic(move.To);

            string promotion = move.Promotion switch
            {
                PieceType.Queen => "q",
                PieceType.Rook => "r",
                PieceType.Bishop => "b",
                PieceType.Knight => "n",
                _ => string.Empty
            };

            return $"{from}{to}{promotion}";
        }

        private static string ToAlgebraic(BoardPosition position)
        {
            char file = (char)('a' + position.Column - 1);
            int rank = 9 - position.Row;

            return $"{file}{rank}";
        }

        private string GetCurrentFen(Game game)
        {
            ChessPosition position = game.ChessBoard.Position;

            string castlingAvailability =
                GetCastlingAvailability(position.CastlingRights);

            FenPosition fenPosition = new(
                game.ChessBoard.CreateSetup(),
                position.SideToMove,
                castlingAvailability,
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);

            return _fenConverter.ToFen(fenPosition);
        }

        private static string GetCastlingAvailability(
            CastlingRights castlingRights)
        {
            string result = string.Empty;

            if (castlingRights.HasFlag(CastlingRights.WhiteKingSide))
                result += "K";

            if (castlingRights.HasFlag(CastlingRights.WhiteQueenSide))
                result += "Q";

            if (castlingRights.HasFlag(CastlingRights.BlackKingSide))
                result += "k";

            if (castlingRights.HasFlag(CastlingRights.BlackQueenSide))
                result += "q";

            return string.IsNullOrEmpty(result) ? "-" : result;
        }

        private GameResponse ToResponse(Game game)
        {
            return new GameResponse
            {
                Id = game.Id,
                BotId = game.BotId,
                PlayerColor = game.PlayerColor.ToString(),
                Status = game.Status.ToString(),
                Winner = game.Winner?.ToString(),
                IsFinished = game.IsFinished,
                CanUndo = game.CanUndo,
                Fen = GetCurrentFen(game),
                StartedAt = game.StartedAt == DateTime.MinValue
                    ? null
                    : game.StartedAt,
                Pieces = game.ChessBoard.Pieces
                    .Select(piece => new GamePieceResponse
                    {
                        Type = piece switch
                        {
                            Pawn => PieceType.Pawn.ToString(),
                            Rook => PieceType.Rook.ToString(),
                            Knight => PieceType.Knight.ToString(),
                            Bishop => PieceType.Bishop.ToString(),
                            Queen => PieceType.Queen.ToString(),
                            King => PieceType.King.ToString(),
                            _ => throw new InvalidOperationException(
                                "Неизвестный тип шахматной фигуры.")
                        },
                        Color = piece.Color.ToString(),
                        Row = piece.Position.Row,
                        Column = piece.Position.Column
                    })
                    .ToList(),
                Moves = game.Moves
                    .Select(ToUci)
                    .ToList()
            };
        }
    }
}
