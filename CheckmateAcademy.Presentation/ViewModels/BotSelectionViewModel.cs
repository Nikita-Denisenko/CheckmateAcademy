
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Requests.Games;
using CheckmateAcademy.Application.DTOs.Responses.Bots;
using CheckmateAcademy.Application.DTOs.Responses.Games;
using CheckmateAcademy.Application.Interfaces.Services;
using ChessColor = CheckmateAcademy.Domain.Enums.Color;

namespace CheckmateAcademy.Presentation.ViewModels
{
    public sealed class BotSelectionViewModel : INotifyPropertyChanged
    {
        private static readonly Brush NewGameBrush =
            new SolidColorBrush(Color.FromRgb(37, 99, 235));

        private static readonly Brush ContinueGameBrush =
            new SolidColorBrush(Color.FromRgb(13, 148, 136));

        private readonly IBotService _botService;
        private readonly IGameService _gameService;
        private readonly Action<GameResponse, BotResponse> _gameCreated;
        private readonly RelayCommand _startGameCommand;

        private BotResponse? _selectedBot;
        private string _selectedColorOption = "Случайно";
        private bool _isLoading;
        private bool _isStarting;
        private bool _isCheckingGame;
        private bool _hasUnfinishedGame;
        private int _gameCheckVersion;
        private string _statusMessage = string.Empty;
        private GameResponse? _createdGame;

        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<BotResponse> Bots { get; } = [];

        public IReadOnlyList<string> ColorOptions { get; } =
        [
            "Белыми",
            "Чёрными",
            "Случайно"
        ];

        public ICommand StartGameCommand => _startGameCommand;

        public string StartGameButtonText =>
            HasUnfinishedGame
                ? "Продолжить партию"
                : "Начать партию";

        public Brush StartGameButtonBackground =>
            HasUnfinishedGame
                ? ContinueGameBrush
                : NewGameBrush;

        public BotResponse? SelectedBot
        {
            get => _selectedBot;
            set
            {
                if (_selectedBot == value)
                    return;

                _selectedBot = value;

                OnPropertyChanged();
                OnPropertyChanged(nameof(CanStartGame));

                _startGameCommand.RaiseCanExecuteChanged();

                StatusMessage = string.Empty;

                _ = CheckUnfinishedGameAsync(value);
            }
        }

        public string SelectedColorOption
        {
            get => _selectedColorOption;
            set
            {
                if (_selectedColorOption == value)
                    return;

                _selectedColorOption = value;

                OnPropertyChanged();
                StatusMessage = string.Empty;
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (_isLoading == value)
                    return;

                _isLoading = value;
                OnPropertyChanged();
            }
        }

        public bool IsStarting
        {
            get => _isStarting;
            private set
            {
                if (_isStarting == value)
                    return;

                _isStarting = value;

                OnPropertyChanged();
                OnPropertyChanged(nameof(CanStartGame));

                _startGameCommand.RaiseCanExecuteChanged();
            }
        }

        public bool IsCheckingGame
        {
            get => _isCheckingGame;
            private set
            {
                if (_isCheckingGame == value)
                    return;

                _isCheckingGame = value;

                OnPropertyChanged();
                OnPropertyChanged(nameof(CanStartGame));

                _startGameCommand.RaiseCanExecuteChanged();
            }
        }

        public bool HasUnfinishedGame
        {
            get => _hasUnfinishedGame;
            private set
            {
                if (_hasUnfinishedGame == value)
                    return;

                _hasUnfinishedGame = value;

                OnPropertyChanged();
                OnPropertyChanged(nameof(StartGameButtonText));
                OnPropertyChanged(nameof(StartGameButtonBackground));
            }
        }

        public bool CanStartGame =>
            SelectedBot is not null &&
            !IsStarting &&
            !IsCheckingGame;

        public string StatusMessage
        {
            get => _statusMessage;
            private set
            {
                if (_statusMessage == value)
                    return;

                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public GameResponse? CreatedGame
        {
            get => _createdGame;
            private set
            {
                _createdGame = value;
                OnPropertyChanged();
            }
        }

        public BotSelectionViewModel(
            IBotService botService,
            IGameService gameService,
            Action<GameResponse, BotResponse> gameCreated)
        {
            ArgumentNullException.ThrowIfNull(botService);
            ArgumentNullException.ThrowIfNull(gameService);
            ArgumentNullException.ThrowIfNull(gameCreated);

            _botService = botService;
            _gameService = gameService;
            _gameCreated = gameCreated;

            _startGameCommand = new RelayCommand(
                async _ => await StartGameAsync(),
                _ => CanStartGame);

            _ = LoadBotsAsync();
        }

        private async Task LoadBotsAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = string.Empty;

                List<BotResponse> bots =
                    await _botService.GetAllBotsAsync();

                Bots.Clear();

                foreach (BotResponse bot in bots)
                    Bots.Add(bot);

                SelectedBot = Bots.FirstOrDefault();

                if (Bots.Count == 0)
                    StatusMessage = "Список соперников пока пуст.";
            }
            catch (Exception exception)
            {
                StatusMessage =
                    $"Не удалось загрузить ботов: {exception.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task CheckUnfinishedGameAsync(BotResponse? bot)
        {
            int checkVersion = ++_gameCheckVersion;

            HasUnfinishedGame = false;

            if (bot is null)
            {
                IsCheckingGame = false;
                return;
            }

            try
            {
                IsCheckingGame = true;

                bool hasUnfinishedGame =
                    await _gameService.HasUnfinishedGameAsync(bot.Id);

                if (checkVersion != _gameCheckVersion ||
                    SelectedBot?.Id != bot.Id)
                {
                    return;
                }

                HasUnfinishedGame = hasUnfinishedGame;
            }
            catch (Exception exception)
            {
                if (checkVersion == _gameCheckVersion)
                {
                    StatusMessage =
                        $"Не удалось проверить партию: {exception.Message}";
                }
            }
            finally
            {
                if (checkVersion == _gameCheckVersion)
                    IsCheckingGame = false;
            }
        }

        private async Task StartGameAsync()
        {
            if (SelectedBot is null ||
                IsStarting ||
                IsCheckingGame)
            {
                return;
            }

            BotResponse selectedBot = SelectedBot;

            try
            {
                IsStarting = true;

                StatusMessage = HasUnfinishedGame
                    ? "Продолжаем партию..."
                    : "Создаём новую партию...";

                ChessColor? playerColor = SelectedColorOption switch
                {
                    "Белыми" => ChessColor.White,
                    "Чёрными" => ChessColor.Black,
                    "Случайно" => null,
                    _ => throw new InvalidOperationException(
                        "Неизвестный вариант выбора цвета.")
                };

                CreatedGame = await _gameService.StartGameAsync(
                    new StartGameRequest
                    {
                        BotId = selectedBot.Id,
                        PlayerColor = playerColor
                    });

                StatusMessage = "Партия готова. Открываем доску...";

                _gameCreated(CreatedGame, selectedBot);
            }
            catch (Exception exception)
            {
                StatusMessage =
                    $"Не удалось открыть партию: {exception.Message}";
            }
            finally
            {
                IsStarting = false;
            }
        }

        private void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}
