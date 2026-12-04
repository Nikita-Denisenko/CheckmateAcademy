using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.Games;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Presentation.Models;
using ChessCastlingRights = CheckmateAcademy.Domain.Enums.CastlingRights;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class AnalysisView : UserControl
    {
        private readonly IChessAnalysisService _analysisService;
        private readonly IFenConverter _fenConverter;
        private readonly GameResponse? _sourceGame;

        private CancellationTokenSource? _analysisCancellation;
        private Task? _analysisTask;

        private AnalysisMoveNode? _rootNode;
        private AnalysisMoveNode? _selectedNode;

        private bool _isLoaded;
        private bool _isPaused;
        private bool _isRestoringPosition;
        private bool _sourceGameLoaded;

        private int _selectedMultiPv = 3;

        private bool IsGameAnalysis => _sourceGame is not null;

        public AnalysisView(
            IChessAnalysisService analysisService,
            IFenConverter fenConverter)
        {
            ArgumentNullException.ThrowIfNull(analysisService);
            ArgumentNullException.ThrowIfNull(fenConverter);

            _analysisService = analysisService;
            _fenConverter = fenConverter;

            InitializeComponent();

            ChessBoard.PositionChanged += ChessBoard_PositionChanged;
            ChessBoard.MoveHistoryChanged += ChessBoard_MoveHistoryChanged;
            ChessBoard.MoveMade += ChessBoard_MoveMade;

            Loaded += AnalysisView_Loaded;
            Unloaded += AnalysisView_Unloaded;

            UpdateMultiPvButtons();
            UpdateVariationVisibility();

            MoveTilesScrollViewer.Visibility = Visibility.Collapsed;
            MoveHistoryScrollViewer.Visibility = Visibility.Visible;

            UpdateMoveHistory();
        }

        public AnalysisView(
            IChessAnalysisService analysisService,
            IFenConverter fenConverter,
            GameResponse game)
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

            MoveTilesScrollViewer.Visibility = Visibility.Visible;
            MoveHistoryScrollViewer.Visibility = Visibility.Collapsed;
        }

        private void AnalysisView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            _isLoaded = true;

            try
            {
                if (IsGameAnalysis)
                    LoadSourceGame();
                else
                    ChessBoard.Board = new ChessBoard();
            }
            catch (Exception exception)
            {
                ShowAnalysisError(exception.Message);
                EngineStatusText.Text = "ОШИБКА";
                return;
            }

            UpdateMoveHistory();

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

        private void LoadSourceGame()
        {
            if (_sourceGameLoaded || _sourceGame is null)
                return;

            _isRestoringPosition = true;

            try
            {
                ChessBoard.Board = new ChessBoard();

                _rootNode = new AnalysisMoveNode(GetCurrentFen());
                _selectedNode = _rootNode;

                AnalysisMoveNode currentNode = _rootNode;

                foreach (string uciMove in _sourceGame.Moves)
                {
                    if (!ChessBoard.TryPlayUciMove(uciMove))
                    {
                        throw new InvalidOperationException(
                            $"Не удалось восстановить ход партии: {uciMove}");
                    }

                    IReadOnlyList<string> history = ChessBoard.MoveHistory;

                    if (history.Count == 0)
                    {
                        throw new InvalidOperationException(
                            "История доски не содержит восстановленный ход.");
                    }

                    currentNode = currentNode.AddChild(
                        uciMove,
                        history[^1],
                        GetCurrentFen(),
                        AnalysisMoveSource.MainLine);
                }

                _selectedNode = currentNode;
                _sourceGameLoaded = true;

                UpdateMoveTiles();
            }
            finally
            {
                _isRestoringPosition = false;
            }
        }

        private string GetCurrentFen()
        {
            return _fenConverter.ToFen(CreateFenPosition());
        }

        private void ChessBoard_PositionChanged(
            object? sender,
            EventArgs e)
        {
            if (_isRestoringPosition)
                return;

            UpdateMoveHistory();
            SynchronizeSelectedNode();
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

        private void SynchronizeSelectedNode()
        {
            if (!IsGameAnalysis || _selectedNode is null)
                return;

            string currentFen = GetCurrentFen();

            AnalysisMoveNode? current = _selectedNode;

            while (current is not null)
            {
                if (string.Equals(
                        current.Fen,
                        currentFen,
                        StringComparison.Ordinal))
                {
                    _selectedNode = current;
                    UpdateMoveTiles();
                    return;
                }

                current = current.Parent;
            }

            AnalysisMoveNode? matchingNode = FindNodeByFen(
                _rootNode,
                currentFen);

            if (matchingNode is not null)
            {
                _selectedNode = matchingNode;
                UpdateMoveTiles();
            }
        }

        private static AnalysisMoveNode? FindNodeByFen(
            AnalysisMoveNode? node,
            string fen)
        {
            if (node is null)
                return null;

            if (string.Equals(node.Fen, fen, StringComparison.Ordinal))
                return node;

            foreach (AnalysisMoveNode child in node.Children)
            {
                AnalysisMoveNode? result = FindNodeByFen(child, fen);

                if (result is not null)
                    return result;
            }

            return null;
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
            if (_isRestoringPosition ||
                !IsGameAnalysis ||
                _selectedNode is null)
            {
                return;
            }

            IReadOnlyList<string> history = ChessBoard.MoveHistory;

            if (history.Count == 0)
                return;

            string uciMove = ToUci(e.Move);
            string sanMove = history[^1];

            AnalysisMoveNode child = _selectedNode.AddChild(
                uciMove,
                sanMove,
                GetCurrentFen(),
                AnalysisMoveSource.User);

            _selectedNode = child;

            UpdateMoveTiles();
            UpdateMoveHistory();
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

        private void SelectNode(AnalysisMoveNode node)
        {
            if (_rootNode is null)
                return;

            StopAnalysis();
            _isRestoringPosition = true;

            try
            {
                ChessBoard.Board = new ChessBoard();

                foreach (AnalysisMoveNode pathNode in node.GetPathFromRoot())
                {
                    if (!ChessBoard.TryPlayUciMove(pathNode.UciMove!))
                    {
                        throw new InvalidOperationException(
                            $"Не удалось перейти к ходу {pathNode.SanMove}.");
                    }
                }

                _selectedNode = node;
            }
            catch (Exception exception)
            {
                ShowAnalysisError(exception.Message);
                return;
            }
            finally
            {
                _isRestoringPosition = false;
            }

            UpdateMoveTiles();
            UpdateMoveHistory();
            ResetAnalysisDisplay();

            if (_isLoaded && !_isPaused)
                StartAnalysis();

            if (_isPaused)
                SetPausedState();
        }

        private void UpdateMoveTiles()
        {
            if (!IsGameAnalysis || _rootNode is null)
                return;

            MoveTilesPanel.Children.Clear();

            SetSelectedFlags(_rootNode);

            StackPanel mainLinePanel = new()
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            AnalysisMoveNode current = _rootNode;

            while (true)
            {
                AnalysisMoveNode? next = current.Children.FirstOrDefault(
                    node => node.Source == AnalysisMoveSource.MainLine);

                if (next is null)
                    break;

                AddMoveTile(mainLinePanel, next);
                current = next;
            }

            MoveTilesPanel.Children.Add(mainLinePanel);

            AddUserBranches(_rootNode, 0);
        }

        private void SetSelectedFlags(AnalysisMoveNode node)
        {
            node.IsSelected = ReferenceEquals(node, _selectedNode);

            foreach (AnalysisMoveNode child in node.Children)
                SetSelectedFlags(child);
        }

        private void AddUserBranches(
            AnalysisMoveNode parent,
            int depth)
        {
            foreach (AnalysisMoveNode branch in parent.Children.Where(
                         node => node.Source == AnalysisMoveSource.User))
            {
                StackPanel branchContainer = new()
                {
                    Margin = new Thickness(12 + depth * 12, 5, 0, 0)
                };

                TextBlock branchLabel = new()
                {
                    Text = $"Вариант после {parent.DisplayText}",
                    Foreground = CreateBrush("#7799BD"),
                    FontSize = 9,
                    Margin = new Thickness(0, 0, 0, 3)
                };

                branchContainer.Children.Add(branchLabel);

                WrapPanel branchMoves = new()
                {
                    Orientation = Orientation.Horizontal
                };

                AnalysisMoveNode current = branch;

                while (true)
                {
                    AddMoveTile(branchMoves, current);

                    AnalysisMoveNode? next = current.Children.FirstOrDefault(
                        node => node.Source == AnalysisMoveSource.User);

                    if (next is null)
                        break;

                    current = next;
                }

                branchContainer.Children.Add(branchMoves);

                MoveTilesPanel.Children.Add(branchContainer);

                AddUserBranches(branch, depth + 1);
            }
        }

        private void AddMoveTile(
            Panel panel,
            AnalysisMoveNode node)
        {
            bool isWhiteMove = node.Ply % 2 == 1;
            bool isSelected = node.IsSelected;

            Button button = new()
            {
                Tag = node,
                Margin = new Thickness(2, 1, 2, 1),
                Padding = new Thickness(7, 4, 7, 4),
                MinWidth = 48,
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = CreateBrush(
                    isSelected
                        ? "#315F91"
                        : isWhiteMove
                            ? "#243B57"
                            : "#172B43"),
                BorderBrush = CreateBrush(
                    isSelected ? "#8CC4FF" : "#345477"),
                BorderThickness = new Thickness(1),
                ToolTip = node.DisplayText,
                Content = CreateMoveTileContent(node, isWhiteMove)
            };

            button.Click += MoveTile_Click;

            panel.Children.Add(button);
        }

        private UIElement CreateMoveTileContent(
            AnalysisMoveNode node,
            bool isWhiteMove)
        {
            StackPanel content = new()
            {
                Orientation = Orientation.Horizontal
            };

            TextBlock number = new()
            {
                Text = $"{node.MoveNumber}{(isWhiteMove ? "." : "...")}",
                Foreground = CreateBrush("#8CA8C8"),
                FontSize = 9,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };

            TextBlock san = new()
            {
                Text = node.SanMove,
                Foreground = CreateBrush("#F1F6FF"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };

            content.Children.Add(number);
            content.Children.Add(san);

            return content;
        }

        private void MoveTile_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button { Tag: AnalysisMoveNode node })
                SelectNode(node);
        }

        private void UpdateMoveHistory()
        {
            IReadOnlyList<string> moves = ChessBoard.MoveHistory;

            if (moves.Count == 0)
            {
                MoveHistory.Text = "Пока нет ходов";
                MovesPlaceholder.Text = "Начальная позиция";
                return;
            }

            StringBuilder builder = new();

            for (int i = 0; i < moves.Count; i++)
            {
                if (i % 2 == 0)
                {
                    if (builder.Length > 0)
                        builder.Append("   ");

                    builder.Append(i / 2 + 1);
                    builder.Append(". ");
                }

                builder.Append(moves[i]);

                if (i % 2 == 0 && i < moves.Count - 1)
                    builder.Append(' ');
            }

            MoveHistory.Text = builder.ToString();
            MovesPlaceholder.Text = $"{moves.Count} полуходов";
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