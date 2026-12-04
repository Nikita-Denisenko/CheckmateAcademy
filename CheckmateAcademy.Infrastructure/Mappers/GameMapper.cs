using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Infrastructure.Converters.Chess;

namespace CheckmateAcademy.Infrastructure.Mappers
{
    public static class GameMapper
    {
        public static Game ToDomain(GameData data)
        {
            ArgumentNullException.ThrowIfNull(data);

            if (string.IsNullOrWhiteSpace(data.InitialFen))
                throw new ArgumentException(
                    "Initial FEN cannot be empty.",
                    nameof(data));

            if (!Enum.TryParse<Color>(
                    data.PlayerColor,
                    true,
                    out var playerColor) ||
                !Enum.IsDefined(playerColor))
            {
                throw new ArgumentException(
                    "Invalid player color.",
                    nameof(data));
            }

            var initialPosition = FenConverter.FromFen(data.InitialFen);

            var game = new Game(
                data.Id,
                data.UserId,
                data.BotId,
                initialPosition,
                playerColor);

            foreach (var san in data.Moves)
            {
                var move = SanParser.Parse(san, game.ChessBoard);
                game.MakeMove(move);
            }

            return game;
        }

        public static GameData ToData(Game game)
        {
            ArgumentNullException.ThrowIfNull(game);

            var replayGame = new Game(
                game.Id,
                game.UserId,
                game.BotId,
                game.InitialPosition,
                game.PlayerColor);

            var moves = new List<string>();

            foreach (var move in game.Moves)
            {
                var board = replayGame.ChessBoard;

                var nextBoard = new ChessBoard(
                    board.CreateSetup(),
                    board.Position);

                nextBoard.MakeMove(move);

                string? suffix = nextBoard.IsCheckmate(
                    nextBoard.Position.SideToMove)
                    ? "#"
                    : nextBoard.IsKingInCheck(
                        nextBoard.Position.SideToMove)
                        ? "+"
                        : null;

                moves.Add(SanConverter.ToSan(move, board, suffix));

                replayGame.MakeMove(move);
            }

            return new GameData
            {
                Id = game.Id,
                UserId = game.UserId,
                BotId = game.BotId,
                PlayerColor = game.PlayerColor.ToString(),
                InitialFen = FenConverter.ToFen(game.InitialPosition),
                Moves = moves,
                Result = GetResult(game)
            };
        }

        private static string GetResult(Game game)
        {
            if (game.Status != GameStatus.InProgress)
            {
                return game.Winner switch
                {
                    Color.White => "1-0",
                    Color.Black => "0-1",
                    null => "1/2-1/2"
                };
            }

            return "*";
        }
    }
}
