
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Requests.Games;
using CheckmateAcademy.Application.DTOs.Responses.Bots;
using CheckmateAcademy.Application.DTOs.Responses.Games;
using CheckmateAcademy.Application.Interfaces.Services;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class GamesView : UserControl
    {
        private static readonly Brush LightSquareBrush =
            new SolidColorBrush(Color.FromRgb(238, 222, 195));

        private static readonly Brush DarkSquareBrush =
            new SolidColorBrush(Color.FromRgb(174, 130, 96));

        private static readonly Brush WhitePieceBrush =
            new SolidColorBrush(Color.FromRgb(255, 255, 255));

        private static readonly Brush BlackPieceBrush =
            new SolidColorBrush(Color.FromRgb(38, 43, 53));

        private static readonly Brush VictoryForeground =
            new SolidColorBrush(Color.FromRgb(134, 239, 172));

        private static readonly Brush VictoryBackground =
            new SolidColorBrush(Color.FromRgb(24, 76, 62));

        private static readonly Brush VictoryBorder =
            new SolidColorBrush(Color.FromRgb(52, 145, 105));

        private static readonly Brush DefeatForeground =
            new SolidColorBrush(Color.FromRgb(252, 165, 165));

        private static readonly Brush DefeatBackground =
            new SolidColorBrush(Color.FromRgb(91, 42, 57));

        private static readonly Brush DefeatBorder =
            new SolidColorBrush(Color.FromRgb(174, 77, 99));

        private static readonly Brush DrawForeground =
            new SolidColorBrush(Color.FromRgb(253, 224, 144));

        private static readonly Brush DrawBackground =
            new SolidColorBrush(Color.FromRgb(91, 70, 35));

        private static readonly Brush DrawBorder =
            new SolidColorBrush(Color.FromRgb(173, 133, 57));

        private static readonly Brush DefaultResultForeground =
            new SolidColorBrush(Color.FromRgb(203, 213, 225));

        private static readonly Brush DefaultResultBackground =
            new SolidColorBrush(Color.FromRgb(48, 69, 96));

        private static readonly Brush DefaultResultBorder =
            new SolidColorBrush(Color.FromRgb(88, 119, 153));

        private readonly IGameService _gameService;
        private readonly IBotService _botService;
        private readonly Action<GameResponse> _openGame;

        private bool _isLoaded;

        public GamesView(
            IGameService gameService,
            IBotService botService,
            Action<GameResponse> openGame)
        {
            ArgumentNullException.ThrowIfNull(gameService);
            ArgumentNullException.ThrowIfNull(botService);
            ArgumentNullException.ThrowIfNull(openGame);

            _gameService = gameService;
            _botService = botService;
            _openGame = openGame;

            InitializeComponent();

            Loaded += GamesView_Loaded;
        }

        private async void GamesView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            if (_isLoaded)
                return;

            _isLoaded = true;

            await LoadGamesAsync();
        }

        private async Task LoadGamesAsync()
        {
            LoadingPanel.Visibility = Visibility.Visible;
            EmptyPanel.Visibility = Visibility.Collapsed;
            ErrorPanel.Visibility = Visibility.Collapsed;
            GamesList.Visibility = Visibility.Collapsed;

            try
            {
                List<GameResponse> games =
                    await _gameService.GetAllGamesAsync(
                        new GetAllGameRequest());

                List<GameResponse> finishedGames = games
                    .Where(game => game.IsFinished)
                    .OrderByDescending(game =>
                        game.StartedAt ?? DateTime.MinValue)
                    .ThenByDescending(game => game.Id)
                    .ToList();

                if (finishedGames.Count == 0)
                {
                    GamesCountText.Text = "0 партий";
                    EmptyPanel.Visibility = Visibility.Visible;
                    return;
                }

                List<BotResponse> bots =
                    await _botService.GetAllBotsAsync();

                Dictionary<int, BotResponse> botsById = bots
                    .GroupBy(bot => bot.Id)
                    .ToDictionary(
                        group => group.Key,
                        group => group.First());

                CultureInfo russianCulture =
                    CultureInfo.GetCultureInfo("ru-RU");

                List<GameHistoryItem> items = finishedGames
                    .Select(game =>
                    {
                        botsById.TryGetValue(
                            game.BotId,
                            out BotResponse? bot);

                        DateTime? localDate = game.StartedAt.HasValue
                            ? game.StartedAt.Value.ToLocalTime()
                            : null;

                        string result = GetResultText(game);

                        return new GameHistoryItem
                        {
                            Game = game,
                            BotName = bot?.Name ?? "Неизвестный бот",
                            BotTitle = bot?.Title ?? "Шахматный соперник",
                            BotRating = bot?.Rating ?? 0,
                            AvatarPath = bot?.AvatarPath ?? string.Empty,
                            PlayerColorText = GetPlayerColorText(
                                game.PlayerColor),
                            MoveCount = (game.Moves.Count + 1) / 2,
                            BoardSquares = CreateBoardSquares(
                                game.Fen,
                                game.PlayerColor),
                            Result = result,
                            ResultIcon = GetResultIcon(result),
                            ResultBrush = GetResultForeground(result),
                            ResultForeground = GetResultForeground(result),
                            ResultBackground = GetResultBackground(result),
                            ResultBorder = GetResultBorder(result),
                            DateText = localDate?.ToString(
                                "d MMMM yyyy",
                                russianCulture),
                            TimeText = localDate?.ToString(
                                "HH:mm") ?? string.Empty,
                            HasDate = localDate.HasValue
                        };
                    })
                    .ToList();

                GamesList.ItemsSource = items;
                GamesCountText.Text = FormatGamesCount(items.Count);
                GamesList.Visibility = Visibility.Visible;
            }
            catch (Exception exception)
            {
                ErrorText.Text = exception.Message;
                ErrorPanel.Visibility = Visibility.Visible;
            }
            finally
            {
                LoadingPanel.Visibility = Visibility.Collapsed;
            }
        }

        private static IReadOnlyList<BoardSquareItem> CreateBoardSquares(
            string fen,
            string playerColor)
        {
            var squares = new List<BoardSquareItem>(64);

            bool whiteAtBottom = string.Equals(
                playerColor,
                "White",
                StringComparison.OrdinalIgnoreCase);

            char[,] board = new char[8, 8];

            try
            {
                if (string.IsNullOrWhiteSpace(fen))
                    return CreateEmptyBoard();

                string[] fields = fen.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries);

                if (fields.Length != 6)
                    return CreateEmptyBoard();

                string[] ranks = fields[0].Split('/');

                if (ranks.Length != 8)
                    return CreateEmptyBoard();

                for (int row = 0; row < 8; row++)
                {
                    int column = 0;

                    foreach (char symbol in ranks[row])
                    {
                        if (char.IsDigit(symbol))
                        {
                            column += symbol - '0';
                            continue;
                        }

                        if (column >= 8)
                            return CreateEmptyBoard();

                        board[row, column] = symbol;
                        column++;
                    }

                    if (column != 8)
                        return CreateEmptyBoard();
                }

                for (int displayRow = 0; displayRow < 8; displayRow++)
                {
                    int boardRow = whiteAtBottom
                        ? displayRow
                        : 7 - displayRow;

                    for (int displayColumn = 0;
                         displayColumn < 8;
                         displayColumn++)
                    {
                        int boardColumn = whiteAtBottom
                            ? displayColumn
                            : 7 - displayColumn;

                        char symbol = board[boardRow, boardColumn];

                        bool isLightSquare =
                            (boardRow + boardColumn) % 2 == 0;

                        squares.Add(new BoardSquareItem
                        {
                            PieceSymbol = GetPieceSymbol(symbol),
                            SquareBrush = isLightSquare
                                ? LightSquareBrush
                                : DarkSquareBrush,
                            PieceBrush = char.IsUpper(symbol)
                                ? WhitePieceBrush
                                : BlackPieceBrush,
                            IsWhitePiece = char.IsUpper(symbol)
                        });
                    }
                }
            }
            catch
            {
                return CreateEmptyBoard();
            }

            return squares;
        }

        private static IReadOnlyList<BoardSquareItem> CreateEmptyBoard()
        {
            var squares = new List<BoardSquareItem>(64);

            for (int row = 0; row < 8; row++)
            {
                for (int column = 0; column < 8; column++)
                {
                    squares.Add(new BoardSquareItem
                    {
                        PieceSymbol = string.Empty,
                        SquareBrush = (row + column) % 2 == 0
                            ? LightSquareBrush
                            : DarkSquareBrush,
                        PieceBrush = BlackPieceBrush,
                        IsWhitePiece = false
                    });
                }
            }

            return squares;
        }

        private static string GetPieceSymbol(char symbol)
        {
            return symbol switch
            {
                'K' or 'k' => "♚",
                'Q' or 'q' => "♛",
                'R' or 'r' => "♜",
                'B' or 'b' => "♝",
                'N' or 'n' => "♞",
                'P' or 'p' => "♟",
                _ => string.Empty
            };
        }

        private void OpenGame_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not GameResponse game ||
                !game.IsFinished)
            {
                return;
            }

            _openGame(game);
        }

        private static string GetResultText(GameResponse game)
        {
            if (string.Equals(
                game.Status,
                "Draw",
                StringComparison.OrdinalIgnoreCase))
            {
                return "Ничья";
            }

            if (string.Equals(
                game.Winner,
                game.PlayerColor,
                StringComparison.OrdinalIgnoreCase))
            {
                return "Победа";
            }

            if (!string.IsNullOrWhiteSpace(game.Winner))
                return "Поражение";

            return "Завершена";
        }

        private static string GetResultIcon(string result)
        {
            return result switch
            {
                "Победа" => "✓",
                "Поражение" => "✕",
                "Ничья" => "＝",
                _ => "•"
            };
        }

        private static Brush GetResultForeground(string result)
        {
            return result switch
            {
                "Победа" => VictoryForeground,
                "Поражение" => DefeatForeground,
                "Ничья" => DrawForeground,
                _ => DefaultResultForeground
            };
        }

        private static Brush GetResultBackground(string result)
        {
            return result switch
            {
                "Победа" => VictoryBackground,
                "Поражение" => DefeatBackground,
                "Ничья" => DrawBackground,
                _ => DefaultResultBackground
            };
        }

        private static Brush GetResultBorder(string result)
        {
            return result switch
            {
                "Победа" => VictoryBorder,
                "Поражение" => DefeatBorder,
                "Ничья" => DrawBorder,
                _ => DefaultResultBorder
            };
        }

        private static string GetPlayerColorText(string playerColor)
        {
            return string.Equals(
                playerColor,
                "White",
                StringComparison.OrdinalIgnoreCase)
                ? "Вы играли белыми"
                : "Вы играли чёрными";
        }

        private static string FormatGamesCount(int count)
        {
            int remainder100 = count % 100;
            int remainder10 = count % 10;

            string word = remainder100 is >= 11 and <= 14
                ? "партий"
                : remainder10 switch
                {
                    1 => "партия",
                    >= 2 and <= 4 => "партии",
                    _ => "партий"
                };

            return $"{count} {word}";
        }
    }

    public sealed class GameHistoryItem
    {
        public GameResponse Game { get; init; } = null!;
        public string BotName { get; init; } = string.Empty;
        public string BotTitle { get; init; } = string.Empty;
        public int BotRating { get; init; }
        public string AvatarPath { get; init; } = string.Empty;
        public string PlayerColorText { get; init; } = string.Empty;
        public int MoveCount { get; init; }
        public IReadOnlyList<BoardSquareItem> BoardSquares { get; init; } = [];
        public string Result { get; init; } = string.Empty;
        public string ResultIcon { get; init; } = string.Empty;
        public Brush ResultBrush { get; init; } = Brushes.White;
        public Brush ResultForeground { get; init; } = Brushes.White;
        public Brush ResultBackground { get; init; } = Brushes.Transparent;
        public Brush ResultBorder { get; init; } = Brushes.Transparent;
        public string? DateText { get; init; }
        public string TimeText { get; init; } = string.Empty;
        public bool HasDate { get; init; }
    }

    public sealed class BoardSquareItem
    {
        public string PieceSymbol { get; init; } = string.Empty;
        public Brush SquareBrush { get; init; } = Brushes.Transparent;
        public Brush PieceBrush { get; init; } = Brushes.White;
        public bool IsWhitePiece { get; init; }
    }
}
