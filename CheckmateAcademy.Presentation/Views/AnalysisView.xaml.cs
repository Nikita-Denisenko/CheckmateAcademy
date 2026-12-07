
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.Bots;
using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.Games;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;
using ChessCastlingRights = CheckmateAcademy.Domain.Enums.CastlingRights;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class AnalysisView : UserControl
    {
        private readonly IChessAnalysisService _analysisService;
        private readonly IFenConverter _fenConverter;
        private readonly GameResponse? _sourceGame;
        private readonly List<string> _sourceMoves = [];
        private readonly List<string> _sourceSanMoves = [];
        private readonly List<string> _freeMoves = [];
        private readonly BotResponse? _opponent;

        private CancellationTokenSource? _analysisCancellation;
        private Task? _analysisTask;

        private bool _isLoaded;
        private bool _isPaused;
        private bool _isRestoringPosition;
        private bool _sourceGameLoaded;
        private bool _isCustomPosition;

        private int _currentPly;
        private int _selectedMultiPv = 3;

        private bool IsGameAnalysis => _sourceGame is not null;

        private IReadOnlyList<string> NavigationMoves =>
            IsGameAnalysis ? _sourceMoves : _freeMoves;

        public AnalysisView(
            IChessAnalysisService analysisService,
            IFenConverter fenConverter)
        {
            ArgumentNullException.ThrowIfNull(analysisService);
            ArgumentNullException.ThrowIfNull(fenConverter);

            _analysisService = analysisService;
            _fenConverter = fenConverter;

            InitializeComponent();

            SizeChanged += AnalysisView_SizeChanged;

            ChessBoard.PositionChanged += ChessBoard_PositionChanged;
            ChessBoard.MoveHistoryChanged += ChessBoard_MoveHistoryChanged;
            ChessBoard.MoveMade += ChessBoard_MoveMade;

            Loaded += AnalysisView_Loaded;
            Unloaded += AnalysisView_Unloaded;

            UpdateOpponentInfo();
            UpdateMultiPvButtons();
            UpdateVariationVisibility();
            UpdateNavigationButtons();
            UpdateMoveHistory();

            ApplyHeightLayout(ActualHeight);
        }

        public AnalysisView(
            IChessAnalysisService analysisService,
            IFenConverter fenConverter,
            GameResponse game,
            BotResponse? opponent = null)
            : this(analysisService, fenConverter)
        {
            ArgumentNullException.ThrowIfNull(game);

            if (!game.IsFinished)
            {
                throw new ArgumentException(
                    "Нельзя загрузить незавершённую партию.",
                    nameof(game));
            }

            _sourceGame = game;
            _opponent = opponent;
            _sourceMoves.AddRange(game.Moves);

            UpdateOpponentInfo();
            UpdateNavigationButtons();
            UpdateMoveHistory();
        }

        private void UpdateOpponentInfo()
        {
            if (!IsGameAnalysis)
            {
                OpponentPanel.Visibility = Visibility.Collapsed;
                return;
            }

            OpponentPanel.Visibility = Visibility.Visible;

            if (_opponent is null)
            {
                OpponentNameText.Text = "Неизвестный бот";
                OpponentTitleText.Text = "Шахматный соперник";
                OpponentRatingText.Text = "Рейтинг не указан";
                OpponentAvatar.Fill = null;
                OpponentAvatar.Visibility = Visibility.Collapsed;
                OpponentAvatarPlaceholder.Visibility = Visibility.Visible;
                return;
            }

            OpponentNameText.Text = _opponent.Name;
            OpponentTitleText.Text = _opponent.Title;
            OpponentRatingText.Text = $"{_opponent.Rating} ELO";

            ImageSource? avatar = LoadOpponentAvatar(_opponent.AvatarPath);

            OpponentAvatar.Fill = avatar is null
                ? null
                : new ImageBrush(avatar)
                {
                    Stretch = Stretch.UniformToFill
                };

            OpponentAvatar.Visibility = avatar is null
                ? Visibility.Collapsed
                : Visibility.Visible;

            OpponentAvatarPlaceholder.Visibility = avatar is null
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private static ImageSource? LoadOpponentAvatar(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            string absolutePath = Path.IsPathRooted(path)
                ? path
                : Path.Combine(AppContext.BaseDirectory, path);

            if (!File.Exists(absolutePath))
                return null;

            try
            {
                BitmapImage image = new();

                image.BeginInit();
                image.UriSource = new Uri(absolutePath, UriKind.Absolute);
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                image.EndInit();
                image.Freeze();

                return image;
            }
            catch
            {
                return null;
            }
        }

        private void AnalysisView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            _isLoaded = true;

            ApplyHeightLayout(ActualHeight);

            try
            {
                _isRestoringPosition = true;

                bool playerWasBlack = IsGameAnalysis &&
                    string.Equals(
                        _sourceGame!.PlayerColor,
                        "Black",
                        StringComparison.OrdinalIgnoreCase);

                ChessBoard.SetFlipped(playerWasBlack);

                if (IsGameAnalysis)
                {
                    LoadSourceGame();
                }
                else
                {
                    _freeMoves.Clear();
                    _currentPly = 0;
                    _isCustomPosition = false;
                    ChessBoard.Board = new ChessBoard();
                }
            }
            catch (Exception exception)
            {
                ShowAnalysisError(exception.Message);
                EngineStatusText.Text = "ОШИБКА";
                return;
            }
            finally
            {
                _isRestoringPosition = false;
            }

            UpdateMoveHistory();
            UpdateNavigationButtons();

            if (_isPaused)
            {
                SetPausedState();
                return;
            }

            StartAnalysis();
        }

        private void AnalysisView_Unloaded(
            object sender,
            RoutedEventArgs e)
        {
            _isLoaded = false;

            StopAnalysis();
            ChessBoard.ClearAnalysisArrows();
        }

        private void AnalysisView_SizeChanged(
            object sender,
            SizeChangedEventArgs e)
        {
            ApplyHeightLayout(e.NewSize.Height);
        }

        private void ApplyHeightLayout(double height)
        {
            if (height <= 0 ||
                StockfishPanel is null)
            {
                return;
            }

            if (height >= 850)
            {
                ApplyLargeLayout();
                return;
            }

            if (height >= 760)
            {
                ApplyNormalCompactLayout();
                return;
            }

            if (height >= 670)
            {
                ApplyCompactLayout();
                return;
            }

            ApplySmallLayout();
        }

        private void ApplyLargeLayout()
        {
            OpponentPanel.Height = double.NaN;
            OpponentPanel.Padding = new Thickness(10);
            OpponentPanel.Margin = new Thickness(0, 0, 0, 10);

            OpponentAvatarPlaceholder.Width = 42;
            OpponentAvatarPlaceholder.Height = 42;
            OpponentAvatar.Width = 42;
            OpponentAvatar.Height = 42;

            OpponentNameText.FontSize = 14;
            OpponentTitleText.FontSize = 10;
            OpponentRatingText.FontSize = 12;

            MovesHistoryPanel.Padding = new Thickness(9);
            MovesHistoryPanel.Margin = new Thickness(0, 10, 0, 0);
            MoveHistoryScrollViewer.MaxHeight = 75;
            MoveHistory.FontSize = 11;
            MoveHistory.LineHeight = 18;

            MoveNavigationPanel.Margin = new Thickness(0, 10, 0, 0);

            SetNavigationButtonSize(39, 34, 14);

            StockfishPanel.Padding = new Thickness(14);
            StockfishPanel.Margin = new Thickness(0, 0, 0, 9);

            StockfishTitleText.FontSize = 16;
            StockfishIconText.FontSize = 22;
            EngineStatusBadge.Padding = new Thickness(9, 5, 9, 5);

            DepthSettingsPanel.Margin = new Thickness(0, 14, 0, 0);
            DepthLabelText.FontSize = 12;
            DepthValueText.FontSize = 19;
            DepthSlider.Height = 24;
            DepthSlider.Margin = new Thickness(0, 5, 0, 0);
            DepthTicksPanel.Margin = new Thickness(0, 0, 0, 3);

            MultiPvPanel.Margin = new Thickness(0, 10, 0, 0);
            MultiPvLabelText.FontSize = 12;
            MultiPvLabelText.Margin = new Thickness(0, 0, 0, 9);

            SetMultiPvButtonSize(40, 13);

            AnalyzePanel.Margin = new Thickness(0, 12, 0, 0);
            AnalyzeButton.Height = 41;
            AnalyzeButton.MinWidth = 135;
            AnalyzeButton.FontSize = 13;
            AnalyzeButton.Padding = new Thickness(16, 0, 16, 0);

            EvaluationPanel.Padding = new Thickness(14);
            EvaluationPanel.Margin = new Thickness(0, 0, 0, 9);
            EvaluationText.FontSize = 30;
            EvaluationDescription.FontSize = 11;

            VariationsPanel.Padding = new Thickness(13);
            VariationsTitleText.FontSize = 15;

            Variation1Button.Padding = new Thickness(12);
            Variation1Button.Margin = new Thickness(0, 11, 0, 9);
            Variation2Button.Padding = new Thickness(12);
            Variation2Button.Margin = new Thickness(0, 0, 0, 7);
            Variation3Button.Padding = new Thickness(12);

            Variation1MoveText.FontSize = 16;
            Variation2MoveText.FontSize = 15;
            Variation3MoveText.FontSize = 15;

            Variation1PvText.FontSize = 11;
            Variation2PvText.FontSize = 11;
            Variation3PvText.FontSize = 11;
        }

        private void ApplyNormalCompactLayout()
        {
            OpponentPanel.Height = double.NaN;
            OpponentPanel.Padding = new Thickness(8);
            OpponentPanel.Margin = new Thickness(0, 0, 0, 7);

            OpponentAvatarPlaceholder.Width = 36;
            OpponentAvatarPlaceholder.Height = 36;
            OpponentAvatar.Width = 36;
            OpponentAvatar.Height = 36;

            OpponentNameText.FontSize = 13;
            OpponentTitleText.FontSize = 9;
            OpponentRatingText.FontSize = 11;

            MovesHistoryPanel.Padding = new Thickness(7);
            MovesHistoryPanel.Margin = new Thickness(0, 7, 0, 0);
            MoveHistoryScrollViewer.MaxHeight = 58;
            MoveHistory.FontSize = 10;
            MoveHistory.LineHeight = 15;

            MoveNavigationPanel.Margin = new Thickness(0, 7, 0, 0);

            SetNavigationButtonSize(34, 30, 12);

            StockfishPanel.Padding = new Thickness(11);
            StockfishPanel.Margin = new Thickness(0, 0, 0, 6);

            StockfishTitleText.FontSize = 15;
            StockfishIconText.FontSize = 20;
            EngineStatusBadge.Padding = new Thickness(7, 4, 7, 4);

            DepthSettingsPanel.Margin = new Thickness(0, 9, 0, 0);
            DepthLabelText.FontSize = 11;
            DepthValueText.FontSize = 17;
            DepthSlider.Height = 20;
            DepthSlider.Margin = new Thickness(0, 3, 0, 0);
            DepthTicksPanel.Margin = new Thickness(0, 0, 0, 2);

            MultiPvPanel.Margin = new Thickness(0, 7, 0, 0);
            MultiPvLabelText.FontSize = 11;
            MultiPvLabelText.Margin = new Thickness(0, 0, 0, 6);

            SetMultiPvButtonSize(34, 12);

            AnalyzePanel.Margin = new Thickness(0, 8, 0, 0);
            AnalyzeButton.Height = 35;
            AnalyzeButton.MinWidth = 120;
            AnalyzeButton.FontSize = 12;
            AnalyzeButton.Padding = new Thickness(12, 0, 12, 0);

            EvaluationPanel.Padding = new Thickness(11);
            EvaluationPanel.Margin = new Thickness(0, 0, 0, 6);
            EvaluationText.FontSize = 26;
            EvaluationDescription.FontSize = 10;

            VariationsPanel.Padding = new Thickness(10);
            VariationsTitleText.FontSize = 14;

            Variation1Button.Padding = new Thickness(9);
            Variation1Button.Margin = new Thickness(0, 7, 0, 6);
            Variation2Button.Padding = new Thickness(9);
            Variation2Button.Margin = new Thickness(0, 0, 0, 5);
            Variation3Button.Padding = new Thickness(9);

            Variation1MoveText.FontSize = 15;
            Variation2MoveText.FontSize = 14;
            Variation3MoveText.FontSize = 14;

            Variation1PvText.FontSize = 10;
            Variation2PvText.FontSize = 10;
            Variation3PvText.FontSize = 10;
        }

        private void ApplyCompactLayout()
        {
            OpponentPanel.Height = double.NaN;
            OpponentPanel.Padding = new Thickness(6);
            OpponentPanel.Margin = new Thickness(0, 0, 0, 5);

            OpponentAvatarPlaceholder.Width = 30;
            OpponentAvatarPlaceholder.Height = 30;
            OpponentAvatar.Width = 30;
            OpponentAvatar.Height = 30;

            OpponentNameText.FontSize = 12;
            OpponentTitleText.FontSize = 8;
            OpponentRatingText.FontSize = 10;

            MovesHistoryPanel.Padding = new Thickness(6);
            MovesHistoryPanel.Margin = new Thickness(0, 5, 0, 0);
            MoveHistoryScrollViewer.MaxHeight = 42;
            MoveHistory.FontSize = 9;
            MoveHistory.LineHeight = 13;

            MoveNavigationPanel.Margin = new Thickness(0, 5, 0, 0);

            SetNavigationButtonSize(29, 26, 11);

            StockfishPanel.Padding = new Thickness(8);
            StockfishPanel.Margin = new Thickness(0, 0, 0, 5);

            StockfishTitleText.FontSize = 14;
            StockfishIconText.FontSize = 18;
            EngineStatusBadge.Padding = new Thickness(6, 3, 6, 3);

            DepthSettingsPanel.Margin = new Thickness(0, 6, 0, 0);
            DepthLabelText.FontSize = 10;
            DepthValueText.FontSize = 15;
            DepthSlider.Height = 17;
            DepthSlider.Margin = new Thickness(0, 1, 0, 0);
            DepthTicksPanel.Margin = new Thickness(0, 0, 0, 1);

            MultiPvPanel.Margin = new Thickness(0, 5, 0, 0);
            MultiPvLabelText.FontSize = 10;
            MultiPvLabelText.Margin = new Thickness(0, 0, 0, 4);

            SetMultiPvButtonSize(29, 11);

            AnalyzePanel.Margin = new Thickness(0, 5, 0, 0);
            AnalyzeButton.Height = 31;
            AnalyzeButton.MinWidth = 108;
            AnalyzeButton.FontSize = 11;
            AnalyzeButton.Padding = new Thickness(9, 0, 9, 0);

            EvaluationPanel.Padding = new Thickness(9);
            EvaluationPanel.Margin = new Thickness(0, 0, 0, 5);
            EvaluationText.FontSize = 23;
            EvaluationDescription.FontSize = 9;

            VariationsPanel.Padding = new Thickness(8);
            VariationsTitleText.FontSize = 13;

            Variation1Button.Padding = new Thickness(7);
            Variation1Button.Margin = new Thickness(0, 5, 0, 4);
            Variation2Button.Padding = new Thickness(7);
            Variation2Button.Margin = new Thickness(0, 0, 0, 4);
            Variation3Button.Padding = new Thickness(7);

            Variation1MoveText.FontSize = 14;
            Variation2MoveText.FontSize = 13;
            Variation3MoveText.FontSize = 13;

            Variation1PvText.FontSize = 9;
            Variation2PvText.FontSize = 9;
            Variation3PvText.FontSize = 9;
        }

        private void ApplySmallLayout()
        {
            OpponentPanel.Height = double.NaN;
            OpponentPanel.Padding = new Thickness(5);
            OpponentPanel.Margin = new Thickness(0, 0, 0, 4);

            OpponentAvatarPlaceholder.Width = 26;
            OpponentAvatarPlaceholder.Height = 26;
            OpponentAvatar.Width = 26;
            OpponentAvatar.Height = 26;

            OpponentNameText.FontSize = 11;
            OpponentTitleText.FontSize = 8;
            OpponentRatingText.FontSize = 9;

            MovesHistoryPanel.Padding = new Thickness(5);
            MovesHistoryPanel.Margin = new Thickness(0, 4, 0, 0);
            MoveHistoryScrollViewer.MaxHeight = 30;
            MoveHistory.FontSize = 8;
            MoveHistory.LineHeight = 11;

            MoveNavigationPanel.Margin = new Thickness(0, 4, 0, 0);

            SetNavigationButtonSize(25, 23, 10);

            StockfishPanel.Padding = new Thickness(6);
            StockfishPanel.Margin = new Thickness(0, 0, 0, 4);

            StockfishTitleText.FontSize = 13;
            StockfishIconText.FontSize = 16;
            EngineStatusBadge.Padding = new Thickness(5, 2, 5, 2);

            DepthSettingsPanel.Margin = new Thickness(0, 4, 0, 0);
            DepthLabelText.FontSize = 9;
            DepthValueText.FontSize = 13;
            DepthSlider.Height = 15;
            DepthSlider.Margin = new Thickness(0);
            DepthTicksPanel.Margin = new Thickness(0);

            MultiPvPanel.Margin = new Thickness(0, 3, 0, 0);
            MultiPvLabelText.FontSize = 9;
            MultiPvLabelText.Margin = new Thickness(0, 0, 0, 3);

            SetMultiPvButtonSize(25, 10);

            AnalyzePanel.Margin = new Thickness(0, 3, 0, 0);
            AnalyzeButton.Height = 27;
            AnalyzeButton.MinWidth = 96;
            AnalyzeButton.FontSize = 10;
            AnalyzeButton.Padding = new Thickness(7, 0, 7, 0);

            EvaluationPanel.Padding = new Thickness(7);
            EvaluationPanel.Margin = new Thickness(0, 0, 0, 4);
            EvaluationText.FontSize = 20;
            EvaluationDescription.FontSize = 8;

            VariationsPanel.Padding = new Thickness(6);
            VariationsTitleText.FontSize = 12;

            Variation1Button.Padding = new Thickness(5);
            Variation1Button.Margin = new Thickness(0, 4, 0, 3);
            Variation2Button.Padding = new Thickness(5);
            Variation2Button.Margin = new Thickness(0, 0, 0, 3);
            Variation3Button.Padding = new Thickness(5);

            Variation1MoveText.FontSize = 12;
            Variation2MoveText.FontSize = 11;
            Variation3MoveText.FontSize = 11;

            Variation1PvText.FontSize = 8;
            Variation2PvText.FontSize = 8;
            Variation3PvText.FontSize = 8;
        }

        private void SetNavigationButtonSize(
            double width,
            double height,
            double fontSize)
        {
            Button[] buttons =
            [
                FirstMoveButton,
                PreviousMoveButton,
                NextMoveButton,
                LastMoveButton
            ];

            foreach (Button button in buttons)
            {
                button.Width = width;
                button.Height = height;
                button.FontSize = fontSize;
            }
        }

        private void SetMultiPvButtonSize(
            double height,
            double fontSize)
        {
            MultiPv1Button.Height = height;
            MultiPv2Button.Height = height;
            MultiPv3Button.Height = height;

            MultiPv1Button.FontSize = fontSize;
            MultiPv2Button.FontSize = fontSize;
            MultiPv3Button.FontSize = fontSize;
        }

        private void LoadSourceGame()
        {
            if (_sourceGameLoaded || _sourceGame is null)
                return;

            _sourceGameLoaded = true;
            _currentPly = 0;
            _isCustomPosition = false;

            BuildSourceSanMoves();
            RestorePosition(0);
        }

        private void BuildSourceSanMoves()
        {
            _sourceSanMoves.Clear();

            if (_sourceMoves.Count == 0)
                return;

            ChessBoardView formatter = new();

            foreach (string uciMove in _sourceMoves)
            {
                if (!formatter.TryPlayUciMove(uciMove))
                {
                    throw new InvalidOperationException(
                        $"Не удалось прочитать ход партии: {uciMove}");
                }
            }

            _sourceSanMoves.AddRange(formatter.MoveHistory);
        }

        private void NavigateToPly(int ply)
        {
            int targetPly = Math.Clamp(
                ply,
                0,
                NavigationMoves.Count);

            RestorePosition(targetPly);

            if (_isLoaded && !_isPaused)
                StartAnalysis();

            if (_isPaused)
                SetPausedState();
        }

        private void RestorePosition(int targetPly)
        {
            StopAnalysis();

            _isRestoringPosition = true;

            try
            {
                ChessBoard.Board = new ChessBoard();

                IReadOnlyList<string> moves = NavigationMoves;

                for (int i = 0; i < targetPly; i++)
                {
                    string uciMove = moves[i];

                    if (!ChessBoard.TryPlayUciMove(uciMove))
                    {
                        throw new InvalidOperationException(
                            $"Не удалось восстановить ход: {uciMove}");
                    }
                }

                _currentPly = targetPly;
                _isCustomPosition = false;
            }
            finally
            {
                _isRestoringPosition = false;
            }

            UpdateMoveHistory();
            UpdateNavigationButtons();
            ResetAnalysisDisplay();
        }

        private void FirstMoveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigateToPly(0);
        }

        private void PreviousMoveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (IsGameAnalysis && _isCustomPosition)
                return;

            NavigateToPly(_currentPly - 1);
        }

        private void NextMoveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (IsGameAnalysis && _isCustomPosition)
                return;

            NavigateToPly(_currentPly + 1);
        }

        private void LastMoveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigateToPly(NavigationMoves.Count);
        }

        private void UpdateNavigationButtons()
        {
            int totalMoves = NavigationMoves.Count;

            if (IsGameAnalysis && _isCustomPosition)
            {
                FirstMoveButton.IsEnabled = true;
                PreviousMoveButton.IsEnabled = false;
                NextMoveButton.IsEnabled = false;
                LastMoveButton.IsEnabled = true;

                MoveIndexText.Text = "Свободная позиция";
                return;
            }

            FirstMoveButton.IsEnabled = _currentPly > 0;
            PreviousMoveButton.IsEnabled = _currentPly > 0;
            NextMoveButton.IsEnabled = _currentPly < totalMoves;
            LastMoveButton.IsEnabled = _currentPly < totalMoves;

            MoveIndexText.Text = $"Позиция {_currentPly} / {totalMoves}";
        }

        private void ChessBoard_PositionChanged(
            object? sender,
            EventArgs e)
        {
            if (_isRestoringPosition)
                return;

            if (IsGameAnalysis)
            {
                if (ChessBoard.MoveHistory.Count == 0)
                {
                    _currentPly = 0;
                    _isCustomPosition = false;
                }
            }
            else
            {
                int actualPly = ChessBoard.MoveHistory.Count;

                if (actualPly < _currentPly)
                    _currentPly = actualPly;
            }

            UpdateMoveHistory();
            UpdateNavigationButtons();
            ResetAnalysisDisplay();

            if (!_isLoaded)
                return;

            if (_isPaused)
            {
                StopAnalysis();
                ChessBoard.ClearAnalysisArrows();
                SetPausedState();
                return;
            }

            StartAnalysis();
        }

        private void ChessBoard_MoveHistoryChanged(
            object? sender,
            EventArgs e)
        {
            if (!_isRestoringPosition)
                UpdateMoveHistory();
        }

        private void ChessBoard_MoveMade(
            object? sender,
            MoveMadeEventArgs e)
        {
            if (_isRestoringPosition)
                return;

            if (IsGameAnalysis)
            {
                _isCustomPosition = true;
            }
            else
            {
                RegisterFreeMove(e.Move);
            }

            UpdateMoveHistory();
            UpdateNavigationButtons();
        }

        private void RegisterFreeMove(Move move)
        {
            string uciMove = ConvertMoveToUci(move);

            if (_currentPly < _freeMoves.Count &&
                string.Equals(
                    _freeMoves[_currentPly],
                    uciMove,
                    StringComparison.OrdinalIgnoreCase))
            {
                _currentPly++;
                return;
            }

            if (_currentPly < _freeMoves.Count)
            {
                _freeMoves.RemoveRange(
                    _currentPly,
                    _freeMoves.Count - _currentPly);
            }

            _freeMoves.Add(uciMove);
            _currentPly++;
        }

        private static string ConvertMoveToUci(Move move)
        {
            StringBuilder result = new();

            result.Append((char)('a' + move.From.Column - 1));
            result.Append((char)('0' + 9 - move.From.Row));
            result.Append((char)('a' + move.To.Column - 1));
            result.Append((char)('0' + 9 - move.To.Row));

            if (move.Promotion.HasValue)
            {
                result.Append(move.Promotion.Value switch
                {
                    PieceType.Queen => 'q',
                    PieceType.Rook => 'r',
                    PieceType.Bishop => 'b',
                    PieceType.Knight => 'n',
                    _ => throw new ArgumentOutOfRangeException(
                        nameof(move.Promotion))
                });
            }

            return result.ToString();
        }

        private void UpdateMoveHistory()
        {
            if (IsGameAnalysis)
            {
                UpdateSourceGameHistory();
                return;
            }

            IReadOnlyList<string> moves = ChessBoard.MoveHistory;

            MoveHistory.Inlines.Clear();

            if (moves.Count == 0)
            {
                MoveHistory.Text = "Пока нет ходов";
                MovesPlaceholder.Text = "Сделай первый ход";
                return;
            }

            for (int i = 0; i < moves.Count; i++)
            {
                if (i % 2 == 0)
                {
                    if (i > 0)
                        MoveHistory.Inlines.Add(new Run("   "));

                    MoveHistory.Inlines.Add(
                        new Run($"{i / 2 + 1}. "));
                }

                MoveHistory.Inlines.Add(new Run(moves[i]));

                if (i % 2 == 0 && i < moves.Count - 1)
                    MoveHistory.Inlines.Add(new Run(" "));
            }

            MovesPlaceholder.Text = $"{moves.Count} полуходов";
        }

        private void UpdateSourceGameHistory()
        {
            MoveHistory.Inlines.Clear();

            if (_sourceSanMoves.Count == 0)
            {
                MoveHistory.Text = "В партии пока нет ходов";
                MovesPlaceholder.Text = "Начальная позиция";
                return;
            }

            for (int i = 0; i < _sourceSanMoves.Count; i++)
            {
                if (i % 2 == 0)
                {
                    if (i > 0)
                        MoveHistory.Inlines.Add(new Run("   "));

                    MoveHistory.Inlines.Add(
                        new Run($"{i / 2 + 1}. "));
                }

                Run moveRun = new(_sourceSanMoves[i]);

                if (i == _currentPly - 1)
                {
                    moveRun.Background = CreateBrush("#2C5D91");
                    moveRun.Foreground = Brushes.White;
                    moveRun.FontWeight = FontWeights.Bold;
                }
                else
                {
                    moveRun.Foreground = CreateBrush("#B4C7E0");
                }

                MoveHistory.Inlines.Add(moveRun);

                if (i % 2 == 0 && i < _sourceSanMoves.Count - 1)
                    MoveHistory.Inlines.Add(new Run(" "));
            }

            MovesPlaceholder.Text =
                $"Партия · {_sourceSanMoves.Count} полуходов";
        }

        private void AnalyzeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isPaused)
            {
                _isPaused = false;
                StartAnalysis();
                return;
            }

            if (_analysisCancellation is null)
            {
                StartAnalysis();
                return;
            }

            _isPaused = true;

            StopAnalysis();
            ChessBoard.ClearAnalysisArrows();

            SetPausedState();
        }

        private void SetPausedState()
        {
            EngineStatusText.Text = "ПАУЗА";
            EngineStatusBadge.Background = CreateBrush("#493A2C");
            EngineStatusBadge.BorderBrush = CreateBrush("#9B7546");

            AnalyzeButton.Content = "▶  Продолжить";
            AnalyzeButton.ToolTip = "Возобновить анализ";

            EvaluationDescription.Text =
                "Ручной режим — анализ остановлен";
        }

        private void StartAnalysis()
        {
            if (!_isLoaded || _isPaused)
                return;

            StopAnalysis();

            ChessBoard.ClearAnalysisArrows();
            ResetAnalysisDisplay();

            AnalysisErrorText.Visibility = Visibility.Collapsed;

            EngineStatusText.Text = "АНАЛИЗ";
            EngineStatusBadge.Background = CreateBrush("#24466B");
            EngineStatusBadge.BorderBrush = CreateBrush("#4776AB");

            AnalyzeButton.Content = "Ⅱ  Пауза";
            AnalyzeButton.ToolTip = "Приостановить анализ";

            EvaluationDescription.Text =
                "Stockfish анализирует позицию";

            CancellationTokenSource cancellation = new();
            Task? previousAnalysis = _analysisTask;

            _analysisCancellation = cancellation;

            _analysisTask = RunAnalysisAsync(
                cancellation,
                previousAnalysis);
        }

        private void StopAnalysis()
        {
            CancellationTokenSource? cancellation =
                _analysisCancellation;

            _analysisCancellation = null;

            if (cancellation is null)
                return;

            try
            {
                cancellation.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        private async Task RunAnalysisAsync(
            CancellationTokenSource cancellation,
            Task? previousAnalysis)
        {
            CancellationToken token = cancellation.Token;

            try
            {
                if (previousAnalysis is not null)
                {
                    try
                    {
                        await previousAnalysis;
                    }
                    catch
                    {
                    }
                }

                if (token.IsCancellationRequested ||
                    !ReferenceEquals(_analysisCancellation, cancellation))
                {
                    return;
                }

                string fen = GetCurrentFen();

                AnalyzePositionRequest request = new(
                    fen,
                    (int)DepthSlider.Value);

                await foreach (
                    ChessAnalysisUpdate update in
                    _analysisService.AnalyzePositionContinuouslyAsync(
                        request,
                        _selectedMultiPv,
                        token))
                {
                    if (token.IsCancellationRequested ||
                        !ReferenceEquals(_analysisCancellation, cancellation))
                    {
                        break;
                    }

                    await Dispatcher.InvokeAsync(() =>
                    {
                        if (!token.IsCancellationRequested &&
                            ReferenceEquals(_analysisCancellation, cancellation))
                        {
                            DisplayAnalysis(update);
                        }
                    });
                }

                await Dispatcher.InvokeAsync(() =>
                {
                    if (!ReferenceEquals(_analysisCancellation, cancellation))
                        return;

                    _analysisCancellation = null;

                    EngineStatusText.Text = "ГОТОВО";
                    EngineStatusBadge.Background = CreateBrush("#244B3D");
                    EngineStatusBadge.BorderBrush = CreateBrush("#4D9B78");

                    EvaluationDescription.Text = "Анализ завершён";

                    AnalyzeButton.Content = "↻  Анализировать";
                    AnalyzeButton.ToolTip = "Запустить анализ заново";
                });
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    if (!ReferenceEquals(_analysisCancellation, cancellation))
                        return;

                    _analysisCancellation = null;

                    EngineStatusText.Text = "ОШИБКА";
                    EngineStatusBadge.Background = CreateBrush("#512D39");
                    EngineStatusBadge.BorderBrush = CreateBrush("#A64F67");

                    EvaluationDescription.Text =
                        "Не удалось выполнить анализ";

                    ShowAnalysisError(exception.Message);

                    AnalyzeButton.Content = "↻  Повторить";
                    AnalyzeButton.ToolTip = "Повторить анализ";
                });
            }
            finally
            {
                cancellation.Dispose();
            }
        }

        private string GetCurrentFen()
        {
            return _fenConverter.ToFen(CreateFenPosition());
        }

        private FenPosition CreateFenPosition()
        {
            ChessBoard board = ChessBoard.Board;
            var position = board.Position;

            return new FenPosition(
                board.CreateSetup(),
                position.SideToMove,
                ConvertCastlingRights(position.CastlingRights),
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);
        }

        private static string ConvertCastlingRights(
            ChessCastlingRights rights)
        {
            StringBuilder result = new();

            if (rights.HasFlag(ChessCastlingRights.WhiteKingSide))
                result.Append('K');

            if (rights.HasFlag(ChessCastlingRights.WhiteQueenSide))
                result.Append('Q');

            if (rights.HasFlag(ChessCastlingRights.BlackKingSide))
                result.Append('k');

            if (rights.HasFlag(ChessCastlingRights.BlackQueenSide))
                result.Append('q');

            return result.Length == 0 ? "-" : result.ToString();
        }

        private void DisplayAnalysis(ChessAnalysisUpdate update)
        {
            AnalysisDepthText.Text = update.Depth.ToString(
                CultureInfo.InvariantCulture);

            IReadOnlyList<ChessAnalysisVariation> variations =
                update.Variations;

            if (variations.Count == 0)
            {
                ChessBoard.ClearAnalysisArrows();
                return;
            }

            ChessAnalysisVariation bestVariation = variations[0];

            DisplayEvaluation(bestVariation);

            DisplayVariation(
                Variation1Button,
                Variation1MoveText,
                Variation1PvText,
                Variation1ScoreText,
                bestVariation);

            if (variations.Count > 1)
            {
                DisplayVariation(
                    Variation2Button,
                    Variation2MoveText,
                    Variation2PvText,
                    Variation2ScoreText,
                    variations[1]);
            }
            else
            {
                ResetVariation(
                    Variation2Button,
                    Variation2MoveText,
                    Variation2PvText,
                    Variation2ScoreText);
            }

            if (variations.Count > 2)
            {
                DisplayVariation(
                    Variation3Button,
                    Variation3MoveText,
                    Variation3PvText,
                    Variation3ScoreText,
                    variations[2]);
            }
            else
            {
                ResetVariation(
                    Variation3Button,
                    Variation3MoveText,
                    Variation3PvText,
                    Variation3ScoreText);
            }

            UpdateVariationVisibility();
            UpdateAnalysisArrows(variations);
        }

        private void DisplayEvaluation(
            ChessAnalysisVariation variation)
        {
            int? mateIn = variation.MateIn;
            int? centipawns = variation.CentipawnScore;

            if (mateIn.HasValue)
            {
                EvaluationText.Text = $"#{mateIn.Value}";
                EvaluationDescription.Text = mateIn.Value > 0
                    ? "Мат в пользу белых"
                    : "Мат в пользу чёрных";

                return;
            }

            if (!centipawns.HasValue)
            {
                EvaluationText.Text = "—";
                EvaluationDescription.Text = "Оценка недоступна";
                return;
            }

            double score = centipawns.Value / 100.0;

            EvaluationText.Text = FormatEvaluation(score);
            EvaluationDescription.Text =
                GetEvaluationDescription(score);
        }

        private void DisplayVariation(
            Button button,
            TextBlock moveText,
            TextBlock pvText,
            TextBlock scoreText,
            ChessAnalysisVariation variation)
        {
            button.Tag = variation.BestMove;
            button.IsEnabled =
                !string.IsNullOrWhiteSpace(variation.BestMove);

            IReadOnlyList<string> uciMoves =
                variation.PrincipalVariation.Count > 0
                    ? variation.PrincipalVariation
                    : new[] { variation.BestMove };

            IReadOnlyList<string> sanMoves =
                ChessBoard.FormatUciVariation(uciMoves);

            string firstMove = sanMoves.Count > 0
                ? sanMoves[0]
                : variation.BestMove;

            moveText.Text = firstMove;

            pvText.Text = sanMoves.Count > 1
                ? string.Join("  ", sanMoves)
                : firstMove;

            scoreText.Text = FormatVariationScore(variation);
        }

        private void ResetVariation(
            Button button,
            TextBlock moveText,
            TextBlock pvText,
            TextBlock scoreText)
        {
            button.Tag = string.Empty;
            button.IsEnabled = false;

            moveText.Text = "—";
            pvText.Text = "—";
            scoreText.Text = "—";
        }

        private void UpdateAnalysisArrows(
            IReadOnlyList<ChessAnalysisVariation> variations)
        {
            List<(string From, string To)> arrows = [];

            foreach (ChessAnalysisVariation variation in variations)
            {
                string move = variation.BestMove;

                if (string.IsNullOrWhiteSpace(move) ||
                    move.Length < 4 ||
                    move == "0000")
                {
                    continue;
                }

                arrows.Add((move[..2], move.Substring(2, 2)));
            }

            ChessBoard.SetAnalysisArrows(arrows);
        }

        private string FormatVariationScore(
            ChessAnalysisVariation variation)
        {
            if (variation.MateIn.HasValue)
                return $"#{variation.MateIn.Value}";

            if (!variation.CentipawnScore.HasValue)
                return "—";

            return FormatEvaluation(
                variation.CentipawnScore.Value / 100.0);
        }

        private static string FormatEvaluation(double score)
        {
            return score.ToString(
                "+0.00;-0.00;0.00",
                CultureInfo.InvariantCulture);
        }

        private static string GetEvaluationDescription(double score)
        {
            return score switch
            {
                > 1.5 => "Преимущество белых",
                < -1.5 => "Преимущество чёрных",
                > 0.3 => "Небольшое преимущество белых",
                < -0.3 => "Небольшое преимущество чёрных",
                _ => "Примерное равенство"
            };
        }

        private void MultiPvButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button ||
                !int.TryParse(button.Tag?.ToString(), out int multiPv))
            {
                return;
            }

            if (multiPv is < 1 or > 3 ||
                _selectedMultiPv == multiPv)
            {
                return;
            }

            _selectedMultiPv = multiPv;

            UpdateMultiPvButtons();
            UpdateVariationVisibility();

            if (_isLoaded && !_isPaused)
                StartAnalysis();
        }

        private void UpdateMultiPvButtons()
        {
            UpdateMultiPvButton(MultiPv1Button, 1);
            UpdateMultiPvButton(MultiPv2Button, 2);
            UpdateMultiPvButton(MultiPv3Button, 3);
        }

        private void UpdateMultiPvButton(
            Button button,
            int value)
        {
            bool isSelected = _selectedMultiPv == value;

            button.Background = CreateBrush(
                isSelected ? "#2C5D91" : "#172D4B");

            button.BorderBrush = CreateBrush(
                isSelected ? "#8CC4FF" : "#365982");

            button.Foreground = CreateBrush(
                isSelected ? "#FFFFFF" : "#BFD3ED");
        }

        private void UpdateVariationVisibility()
        {
            Variation2Button.Visibility = _selectedMultiPv >= 2
                ? Visibility.Visible
                : Visibility.Collapsed;

            Variation3Button.Visibility = _selectedMultiPv >= 3
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void VariationButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isPaused || sender is not Button button)
                return;

            string? uciMove = button.Tag?.ToString();

            if (string.IsNullOrWhiteSpace(uciMove))
                return;

            if (!ChessBoard.TryPlayUciMove(uciMove))
            {
                ShowAnalysisError(
                    "Не удалось выполнить предложенный ход.");
            }
        }

        private void DepthSlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            if (DepthValueText is null)
                return;

            DepthValueText.Text = ((int)e.NewValue).ToString(
                CultureInfo.InvariantCulture);

            if (_isLoaded && !_isPaused)
                StartAnalysis();
        }

        private void ResetAnalysisDisplay()
        {
            EvaluationText.Text = "—";
            EvaluationDescription.Text = _isPaused
                ? "Ручной режим — анализ остановлен"
                : "Stockfish анализирует позицию";

            AnalysisDepthText.Text = "—";

            ResetVariation(
                Variation1Button,
                Variation1MoveText,
                Variation1PvText,
                Variation1ScoreText);

            ResetVariation(
                Variation2Button,
                Variation2MoveText,
                Variation2PvText,
                Variation2ScoreText);

            ResetVariation(
                Variation3Button,
                Variation3MoveText,
                Variation3PvText,
                Variation3ScoreText);

            AnalysisErrorText.Text = string.Empty;
            AnalysisErrorText.Visibility = Visibility.Collapsed;

            ChessBoard.ClearAnalysisArrows();
        }

        private void ShowAnalysisError(string message)
        {
            AnalysisErrorText.Text = message;
            AnalysisErrorText.Visibility = Visibility.Visible;
        }

        private static SolidColorBrush CreateBrush(string color)
        {
            return new SolidColorBrush(
                (System.Windows.Media.Color)ColorConverter.ConvertFromString(color));
        }
    }
}
