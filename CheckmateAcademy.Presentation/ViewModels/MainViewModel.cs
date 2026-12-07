
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheckmateAcademy.Application.DTOs.Requests.Profile;
using CheckmateAcademy.Application.DTOs.Responses.Bots;
using CheckmateAcademy.Application.DTOs.Responses.Games;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Presentation.Views;
using CheckmateAcademy.Presentation.Views.Auth;

namespace CheckmateAcademy.Presentation.ViewModels
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private readonly IDashboardService _dashboardService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IChessTaskCategoryService _chessTaskCategoryService;
        private readonly IChessTaskService _chessTaskService;
        private readonly IUserService _userService;
        private readonly IChessAnalysisService _chessAnalysisService;
        private readonly IFenConverter _fenConverter;
        private readonly ISanConverter _sanConverter;
        private readonly IBotService _botService;
        private readonly IGameService _gameService;
        private readonly IStudyService _studyService;

        private object? _currentView;
        private string _pageTitle = "Главная";
        private string _pageSubtitle = "Твой путь к шахматному мастерству";

        public event PropertyChangedEventHandler? PropertyChanged;

        public ICommand NavigateCommand { get; }

        public object? CurrentView
        {
            get => _currentView;
            private set
            {
                _currentView = value;
                OnPropertyChanged();
            }
        }

        public string PageTitle
        {
            get => _pageTitle;
            private set
            {
                _pageTitle = value;
                OnPropertyChanged();
            }
        }

        public string PageSubtitle
        {
            get => _pageSubtitle;
            private set
            {
                _pageSubtitle = value;
                OnPropertyChanged();
            }
        }

        public MainViewModel(
            IDashboardService dashboardService,
            ICurrentUserService currentUserService,
            IUserService userService,
            IChessAnalysisService chessAnalysisService,
            IFenConverter fenConverter,
            IBotService botService,
            IGameService gameService,
            IStudyService studyService,
            IChessTaskCategoryService chessTaskCategoryService,
            IChessTaskService chessTaskService,
            ISanConverter sanConverter)
        {
            _dashboardService = dashboardService;
            _currentUserService = currentUserService;
            _userService = userService;
            _chessAnalysisService = chessAnalysisService;
            _fenConverter = fenConverter;
            _botService = botService;
            _gameService = gameService;
            _studyService = studyService;
            _chessTaskCategoryService = chessTaskCategoryService;
            _chessTaskService = chessTaskService;
            _sanConverter = sanConverter;

            NavigateCommand = new RelayCommand(Navigate);

            Navigate("Home");
        }

        public async Task<ImageSource?> LoadProfileAvatarAsync()
        {
            if (_currentUserService.UserId is not int userId)
                return null;

            var profile = await _userService.GetUserProfileAsync(
                new GetUserProfileRequest(userId),
                CancellationToken.None);

            if (string.IsNullOrWhiteSpace(profile.AvatarUrl))
                return null;

            try
            {
                Uri? avatarUri = null;

                if (Uri.TryCreate(
                    profile.AvatarUrl,
                    UriKind.Absolute,
                    out var absoluteUri) &&
                    (absoluteUri.IsFile ||
                     absoluteUri.Scheme == Uri.UriSchemeHttp ||
                     absoluteUri.Scheme == Uri.UriSchemeHttps))
                {
                    avatarUri = absoluteUri;
                }
                else if (File.Exists(profile.AvatarUrl))
                {
                    avatarUri = new Uri(
                        Path.GetFullPath(profile.AvatarUrl),
                        UriKind.Absolute);
                }

                if (avatarUri is null)
                    return null;

                BitmapImage bitmap = new();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = avatarUri;
                bitmap.EndInit();
                bitmap.Freeze();

                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private void Navigate(object? parameter)
        {
            if (parameter is not string page)
                return;

            object? view = page switch
            {
                "Home" => new HomeView(
                    _dashboardService,
                    _currentUserService),

                "Courses" => new CoursesView(),

                "Tasks" => CreateTaskCategoriesView(),

                "Bot" => new BotSelectionView(
                    _botService,
                    _gameService,
                    OnGameCreated),

                "Games" => new GamesView(
                    _gameService,
                    _botService,
                    OnAnalyzeGame),

                "Study" => new StudiesView(
                    _studyService,
                    OpenStudy),

                "Analysis" => new AnalysisView(
                    _chessAnalysisService,
                    _fenConverter),

                "Profile" => new ProfileView(
                    _userService,
                    _currentUserService),

                _ => null
            };

            if (view is null)
                return;

            (PageTitle, PageSubtitle) = page switch
            {
                "Home" => ("Главная", "Твой путь к шахматному мастерству"),
                "Courses" => ("Курсы", "Изучай теорию и закрепляй знания на практике"),
                "Tasks" => ("Задачи", "Развивай тактическое мышление"),
                "Bot" => ("Игра с ботом", "Выбери соперника и начни партию"),
                "Games" => ("Мои партии", "История твоих шахматных партий"),
                "Study" => ("Студии", "Работай с шахматными студиями"),
                "Analysis" => ("Анализ", "Исследуй позиции и разбирай варианты ходов"),
                "Profile" => ("Мой профиль", "Твоя шахматная история и достижения"),
                _ => (PageTitle, PageSubtitle)
            };

            CurrentView = view;
        }

        private TaskCategoriesView CreateTaskCategoriesView()
        {
            var view = new TaskCategoriesView(_chessTaskCategoryService);

            view.CategorySelected += OpenChessTask;

            return view;
        }

        private void OpenChessTask(int? categoryId)
        {
            CurrentView = new ChessTaskView(
                _chessTaskService,
                _currentUserService,
                _fenConverter,
                _sanConverter,
                categoryId);

            PageTitle = "Решение задач";
            PageSubtitle = "Решай шахматные задачи и развивай тактическое мышление";
        }

        private void OpenStudy(int studyId)
        {
            CurrentView = new StudyView(
                _studyService,
                _chessAnalysisService,
                _fenConverter,
                studyId,
                () => Navigate("Study"));

            PageTitle = "Редактор студии";
            PageSubtitle = "Создавай шахматные позиции и исследуй варианты";
        }

        private void OnGameCreated(
            GameResponse game,
            BotResponse bot)
        {
            CurrentView = new GameView(
                game,
                bot,
                _gameService,
                () => Navigate("Bot"),
                OnAnalyzeGame);

            PageTitle = "Партия";
            PageSubtitle = $"Игра против {bot.Name}";
        }

        private async void OnAnalyzeGame(GameResponse game)
        {
            if (!game.IsFinished)
                return;

            try
            {
                List<BotResponse> bots = await _botService.GetAllBotsAsync();

                BotResponse? bot = bots.FirstOrDefault(
                    item => item.Id == game.BotId);

                CurrentView = new AnalysisView(
                    _chessAnalysisService,
                    _fenConverter,
                    game,
                    bot);
            }
            catch
            {
                CurrentView = new AnalysisView(
                    _chessAnalysisService,
                    _fenConverter,
                    game,
                    null);
            }

            PageTitle = "Анализ партии";
            PageSubtitle = "Разбери сыгранную партию и исследуй альтернативные продолжения";
        }

        private void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }

    public sealed class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Predicate<object?>? _canExecute;

        public event EventHandler? CanExecuteChanged;

        public RelayCommand(
            Action<object?> execute,
            Predicate<object?>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter)
        {
            return _canExecute?.Invoke(parameter) ?? true;
        }

        public void Execute(object? parameter)
        {
            _execute(parameter);
        }

        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
