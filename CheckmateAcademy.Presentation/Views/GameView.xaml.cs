
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Responses.Bots;
using CheckmateAcademy.Application.DTOs.Responses.Games;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class GameView : UserControl, INotifyPropertyChanged
    {
        private readonly IGameService _gameService;
        private readonly Action _backAction;
        private readonly Action<GameResponse> _analyzeAction;

        private GameResponse _game;
        private bool _isSynchronizing;
        private bool _isProcessingMove;
        private bool _isThinking;
        private bool _isFinished;
        private bool _isResultVisible;
        private bool _resultDelayStarted;

        public event PropertyChangedEventHandler? PropertyChanged;

        public BotResponse Bot { get; }

        public ObservableCollection<GameMoveDisplay> Moves { get; } = [];

        public bool IsThinking
        {
            get => _isThinking;
            private set
            {
                if (_isThinking == value)
                    return;

                _isThinking = value;
                OnPropertyChanged();
                UpdateState();
            }
        }

        public bool IsFinished
        {
            get => _isFinished;
            private set
            {
                if (_isFinished == value)
                    return;

                _isFinished = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanResign));
                UpdateState();
            }
        }

        public bool IsResultVisible
        {
            get => _isResultVisible;
            private set
            {
                if (_isResultVisible == value)
                    return;

                _isResultVisible = value;
                OnPropertyChanged();
            }
        }

        public bool CanResign =>
            !IsFinished &&
            !IsThinking &&
            !_isProcessingMove &&
            !IsBotTurn();

        public bool CanRetryBot =>
            !IsFinished && !IsThinking && IsBotTurn();

        public int MoveCount =>
            _game.Moves.Count / 2 + _game.Moves.Count % 2;

        public string PlayerColorText =>
            _game.PlayerColor == "White"
                ? "Вы играете белыми"
                : "Вы играете чёрными";

        public string GameStatusText =>
            IsFinished
                ? ResultTitle
                : IsThinking
                    ? "Бот обдумывает ход..."
                    : "Партия продолжается";

        public string TurnDescription
        {
            get
            {
                if (IsFinished)
                    return "Партия завершена";

                if (IsThinking)
                    return "Stockfish анализирует позицию";

                return IsBotTurn()
                    ? "Сейчас ход соперника"
                    : "Ваш ход";
            }
        }

        public string GameMessage { get; private set; } =
            "Удачной партии!";

        public string EngineStatusText { get; private set; } =
            "Партия сохраняется после каждого хода.";

        public string ResultTitle
        {
            get
            {
                if (_game.Status == "Draw")
                    return "Ничья";

                if (_game.Winner is null)
                    return "Партия завершена";

                bool playerWon = _game.Winner == _game.PlayerColor;

                return playerWon ? "Победа!" : "Поражение";
            }
        }

        public string ResultDescription
        {
            get
            {
                if (_game.Status == "Draw")
                    return "Никто не получил преимущества. Хорошая партия!";

                if (_game.Winner == _game.PlayerColor)
                    return $"Ты обыграл {Bot.Name}. Отличная игра!";

                return $"{Bot.Name} оказался сильнее в этой партии. Следующая будет твоей!";
            }
        }

        public string ResultSymbol =>
            _game.Status == "Draw"
                ? "½"
                : _game.Winner == _game.PlayerColor
                    ? "♛"
                    : "♚";

        public Brush ResultAccent =>
            _game.Status == "Draw"
                ? new SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(147, 197, 253))
                : _game.Winner == _game.PlayerColor
                    ? new SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(96, 165, 250))
                    : new SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(248, 113, 113));

        public string ResultMoveCount =>
            $"Сделано ходов: {_game.Moves.Count / 2 + _game.Moves.Count % 2}";

        public GameView(
            GameResponse game,
            BotResponse bot,
            IGameService gameService,
            Action backAction,
            Action<GameResponse> analyzeAction)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(bot);
            ArgumentNullException.ThrowIfNull(gameService);
            ArgumentNullException.ThrowIfNull(backAction);
            ArgumentNullException.ThrowIfNull(analyzeAction);

            _game = game;
            Bot = bot;
            _gameService = gameService;
            _backAction = backAction;
            _analyzeAction = analyzeAction;

            DataContext = this;

            InitializeComponent();

            ChessBoard.MoveMade += ChessBoard_MoveMade;
            Loaded += GameView_Loaded;

            ApplyGameResponse(game);
        }

        private async void GameView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            HideLocalBoardActions();

            SynchronizeBoard();

            if (IsBotTurn() && !IsFinished)
                await RetryBotMoveAsync();
        }

        private async void ChessBoard_MoveMade(
            object? sender,
            MoveMadeEventArgs e)
        {
            if (_isSynchronizing ||
                _isProcessingMove ||
                IsFinished ||
                IsThinking)
            {
                return;
            }

            string uciMove = ToUci(e.Move);

            await SendPlayerMoveAsync(uciMove);
        }

        private async Task SendPlayerMoveAsync(string uciMove)
        {
            try
            {
                _isProcessingMove = true;
                OnPropertyChanged(nameof(CanResign));

                IsThinking = true;

                GameMessage =
                    "Ход отправлен. Ожидаем ответ соперника...";

                EngineStatusText =
                    "Stockfish рассчитывает ответный ход.";

                RefreshTextProperties();

                GameResponse response =
                    await _gameService.MakeMoveAsync(
                        new Application.DTOs.Requests.Games.MakeGameMoveRequest
                        {
                            GameId = _game.Id,
                            Move = uciMove
                        });

                ApplyGameResponse(response);

                GameMessage = IsFinished
                    ? "Партия завершена."
                    : "Ход бота выполнен. Твой ход.";

                EngineStatusText = "Партия сохранена.";
            }
            catch (Exception exception)
            {
                await RestoreGameStateAsync();

                GameMessage = "Не удалось получить ответ бота.";
                EngineStatusText = exception.Message;
            }
            finally
            {
                _isProcessingMove = false;
                IsThinking = false;
                OnPropertyChanged(nameof(CanResign));
                RefreshTextProperties();
            }
        }

        private async void RetryBotButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            await RetryBotMoveAsync();
        }

        private async Task RetryBotMoveAsync()
        {
            if (IsFinished || IsThinking || !IsBotTurn())
                return;

            try
            {
                IsThinking = true;

                GameMessage =
                    "Бот снова обдумывает позицию...";

                EngineStatusText =
                    "Ожидаем ответ Stockfish.";

                RefreshTextProperties();

                GameResponse response =
                    await _gameService.MakeBotMoveAsync(_game.Id);

                ApplyGameResponse(response);

                GameMessage = IsFinished
                    ? "Партия завершена."
                    : "Ход бота выполнен. Твой ход.";

                EngineStatusText = "Партия сохранена.";
            }
            catch (Exception exception)
            {
                GameMessage = "Не удалось выполнить ход бота.";
                EngineStatusText = exception.Message;
            }
            finally
            {
                IsThinking = false;
                RefreshTextProperties();
            }
        }

        private async void ResignButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!CanResign)
                return;

            MessageBoxResult result = MessageBox.Show(
                "Ты действительно хочешь сдаться?",
                "Завершение партии",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes || !CanResign)
                return;

            try
            {
                IsThinking = true;

                GameResponse response =
                    await _gameService.ResignGameAsync(_game.Id);

                ApplyGameResponse(response);

                GameMessage = "Партия завершена.";
                EngineStatusText = "Результат сохранён.";
            }
            catch (Exception exception)
            {
                GameMessage = "Не удалось завершить партию.";
                EngineStatusText = exception.Message;
            }
            finally
            {
                IsThinking = false;
                RefreshTextProperties();
            }
        }

        private async Task RestoreGameStateAsync()
        {
            try
            {
                GameResponse? response =
                    await _gameService.GetGameAsync(
                        new Application.DTOs.Requests.Games.GetGameRequest
                        {
                            GameId = _game.Id
                        });

                if (response is not null)
                    ApplyGameResponse(response);
            }
            catch
            {
                GameMessage =
                    "Не удалось обновить состояние партии.";
            }
        }

        private void ApplyGameResponse(GameResponse response)
        {
            _game = response;

            bool shouldFlip = _game.PlayerColor == "Black";

            if (ChessBoard.IsFlipped != shouldFlip)
                ChessBoard.FlipBoard();

            SynchronizeBoard();
            RefreshMoves();

            IsFinished = response.IsFinished;

            if (!IsFinished)
            {
                _resultDelayStarted = false;
                IsResultVisible = false;
            }
            else if (!_resultDelayStarted)
            {
                _resultDelayStarted = true;
                _ = ShowResultAfterDelayAsync();
            }

            OnPropertyChanged(nameof(MoveCount));
            OnPropertyChanged(nameof(PlayerColorText));
            OnPropertyChanged(nameof(GameStatusText));
            OnPropertyChanged(nameof(TurnDescription));
            OnPropertyChanged(nameof(ResultTitle));
            OnPropertyChanged(nameof(ResultDescription));
            OnPropertyChanged(nameof(ResultSymbol));
            OnPropertyChanged(nameof(ResultAccent));
            OnPropertyChanged(nameof(ResultMoveCount));
            OnPropertyChanged(nameof(CanRetryBot));
            OnPropertyChanged(nameof(CanResign));
        }

        private async Task ShowResultAfterDelayAsync()
        {
            await Task.Delay(TimeSpan.FromSeconds(2));

            if (IsFinished)
                IsResultVisible = true;
        }

        private void SynchronizeBoard()
        {
            _isSynchronizing = true;

            try
            {
                if (ChessBoard.MoveHistory.Count > _game.Moves.Count)
                    ChessBoard.Board = new ChessBoard();

                while (ChessBoard.MoveHistory.Count < _game.Moves.Count)
                {
                    int moveIndex = ChessBoard.MoveHistory.Count;
                    string move = _game.Moves[moveIndex];

                    if (!ChessBoard.TryPlayUciMove(move))
                    {
                        ChessBoard.Board = new ChessBoard();

                        foreach (string storedMove in _game.Moves)
                        {
                            if (!ChessBoard.TryPlayUciMove(storedMove))
                            {
                                throw new InvalidOperationException(
                                    $"Не удалось восстановить ход {storedMove}.");
                            }
                        }

                        break;
                    }
                }
            }
            finally
            {
                _isSynchronizing = false;
            }

            UpdateState();
        }

        private void RefreshMoves()
        {
            Moves.Clear();

            IReadOnlyList<string> sanMoves = ChessBoard.MoveHistory;

            for (int i = 0; i < sanMoves.Count; i += 2)
            {
                string whiteMove = sanMoves[i];

                string blackMove = i + 1 < sanMoves.Count
                    ? sanMoves[i + 1]
                    : string.Empty;

                Moves.Add(new GameMoveDisplay
                {
                    Number = i / 2 + 1,
                    WhiteMove = whiteMove,
                    BlackMove = blackMove,
                    IsLastMove = i + 2 >= sanMoves.Count
                });
            }

            if (Moves.Count > 0)
                MoveList.ScrollIntoView(Moves[^1]);
        }

        private bool IsBotTurn()
        {
            if (_game.IsFinished)
                return false;

            string[] fenParts = _game.Fen.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

            if (fenParts.Length < 2)
                return false;

            string sideToMove = fenParts[1];

            return _game.PlayerColor == "White"
                ? sideToMove == "b"
                : sideToMove == "w";
        }

        private void UpdateState()
        {
            if (ChessBoard is null)
                return;

            ChessBoard.IsHitTestVisible =
                !IsThinking &&
                !IsFinished &&
                !IsBotTurn();

            OnPropertyChanged(nameof(CanRetryBot));
            OnPropertyChanged(nameof(CanResign));
            OnPropertyChanged(nameof(GameStatusText));
            OnPropertyChanged(nameof(TurnDescription));
        }

        private void RefreshTextProperties()
        {
            OnPropertyChanged(nameof(GameMessage));
            OnPropertyChanged(nameof(EngineStatusText));
            OnPropertyChanged(nameof(GameStatusText));
            OnPropertyChanged(nameof(TurnDescription));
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

        private void HideLocalBoardActions()
        {
            HideBoardButtons(ChessBoard);
        }

        private static void HideBoardButtons(DependencyObject parent)
        {
            int childrenCount =
                VisualTreeHelper.GetChildrenCount(parent);

            for (int i = 0; i < childrenCount; i++)
            {
                DependencyObject child =
                    VisualTreeHelper.GetChild(parent, i);

                if (child is Button button)
                {
                    string name = button.Name ?? string.Empty;
                    string content =
                        button.Content?.ToString() ?? string.Empty;

                    if (name is "UndoButton" or "RedoButton" ||
                        content == "Сбросить")
                    {
                        button.Visibility = Visibility.Collapsed;
                    }
                }

                HideBoardButtons(child);
            }
        }

        private void AnalyzeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!IsFinished)
                return;

            _analyzeAction(_game);
        }

        private void BackButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _backAction();
        }

        private void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }

    public sealed class GameMoveDisplay
    {
        public int Number { get; set; }
        public string WhiteMove { get; set; } = string.Empty;
        public string BlackMove { get; set; } = string.Empty;
        public bool IsLastMove { get; set; }
    }
}
