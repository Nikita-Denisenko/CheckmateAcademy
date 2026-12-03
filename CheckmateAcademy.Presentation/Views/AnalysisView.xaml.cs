
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.ValueObjects.Game;
using ChessColor = CheckmateAcademy.Domain.Enums.Color;
using ChessCastlingRights = CheckmateAcademy.Domain.Enums.CastlingRights;

namespace CheckmateAcademy.Presentation.Views;

public partial class AnalysisView : UserControl
{
    private readonly IChessAnalysisService _analysisService;
    private readonly IFenConverter _fenConverter;

    private CancellationTokenSource? _analysisCancellation;

    private bool _isLoaded;
    private bool _isPaused;
    private bool _isChangingDepth;

    private int _selectedMultiPv = 3;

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

        Loaded += AnalysisView_Loaded;
        Unloaded += AnalysisView_Unloaded;

        UpdateMoveHistory();
        UpdateMultiPvButtons();
        UpdateVariationVisibility();
    }

    private void AnalysisView_Loaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;

        UpdateMoveHistory();

        if (_isPaused)
        {
            SetPausedState();
            return;
        }

        StartAnalysis();
    }

    private void AnalysisView_Unloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        StopAnalysis();
        ChessBoard.ClearAnalysisArrows();
    }

    private void ChessBoard_PositionChanged(object? sender, EventArgs e)
    {
        UpdateMoveHistory();
        ResetAnalysisDisplay();

        if (!_isLoaded)
            return;

        if (_isPaused)
        {
            ChessBoard.ClearAnalysisArrows();
            SetPausedState();
            return;
        }

        StartAnalysis();
    }

    private void ChessBoard_MoveHistoryChanged(object? sender, EventArgs e)
    {
        UpdateMoveHistory();
    }

    private void UpdateMoveHistory()
    {
        IReadOnlyList<string> moves = ChessBoard.MoveHistory;

        if (moves.Count == 0)
        {
            MoveHistory.Text = "Пока нет ходов";
            MovesPlaceholder.Text = "Сделай первый ход";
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
        MovesPlaceholder.Text = $"{moves.Count} ходов";
    }

    private void AnalyzeButton_Click(object sender, RoutedEventArgs e)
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

        EvaluationDescription.Text = "Ручной режим — анализ остановлен";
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

        EvaluationDescription.Text = "Stockfish анализирует позицию";

        CancellationTokenSource cancellation = new();
        _analysisCancellation = cancellation;

        _ = RunAnalysisAsync(cancellation);
    }

    private void StopAnalysis()
    {
        CancellationTokenSource? cancellation = _analysisCancellation;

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
        CancellationTokenSource cancellation)
    {
        CancellationToken token = cancellation.Token;

        try
        {
            FenPosition fenPosition = CreateFenPosition();
            string fen = _fenConverter.ToFen(fenPosition);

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
                if (token.IsCancellationRequested)
                    break;

                if (!ReferenceEquals(_analysisCancellation, cancellation))
                    break;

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

                EvaluationDescription.Text = "Не удалось выполнить анализ";

                AnalysisErrorText.Text = exception.Message;
                AnalysisErrorText.Visibility = Visibility.Visible;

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
        var board = ChessBoard.Board;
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

    private void DisplayEvaluation(ChessAnalysisVariation variation)
    {
        int? mateIn = GetWhitePerspectiveMate(variation.MateIn);
        int? centipawns = GetWhitePerspectiveScore(
            variation.CentipawnScore);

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
        EvaluationDescription.Text = GetEvaluationDescription(score);
    }

    private void DisplayVariation(
        Button button,
        TextBlock moveText,
        TextBlock pvText,
        TextBlock scoreText,
        ChessAnalysisVariation variation)
    {
        button.Tag = variation.BestMove;
        button.IsEnabled = !string.IsNullOrWhiteSpace(variation.BestMove);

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
        List<(string From, string To)> arrows = new();

        foreach (ChessAnalysisVariation variation in variations)
        {
            string move = variation.BestMove;

            if (string.IsNullOrWhiteSpace(move) || move.Length < 4)
                continue;

            if (move == "0000")
                continue;

            string from = move[..2];
            string to = move.Substring(2, 2);

            arrows.Add((from, to));
        }

        ChessBoard.SetAnalysisArrows(arrows);
    }

    private string FormatVariationScore(
        ChessAnalysisVariation variation)
    {
        int? mateIn = GetWhitePerspectiveMate(variation.MateIn);

        if (mateIn.HasValue)
            return $"#{mateIn.Value}";

        int? centipawns = GetWhitePerspectiveScore(
            variation.CentipawnScore);

        if (!centipawns.HasValue)
            return "—";

        return FormatEvaluation(centipawns.Value / 100.0);
    }

    private int? GetWhitePerspectiveScore(int? score)
    {
        return score;
    }

    private int? GetWhitePerspectiveMate(int? mateIn)
    {
        return mateIn;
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

    private void MultiPvButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button ||
            !int.TryParse(button.Tag?.ToString(), out int multiPv))
        {
            return;
        }

        if (multiPv is < 1 or > 3 || _selectedMultiPv == multiPv)
            return;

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

    private void UpdateMultiPvButton(Button button, int value)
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

    private void VariationButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isPaused)
            return;

        if (sender is not Button button)
            return;

        string? uciMove = button.Tag?.ToString();

        if (string.IsNullOrWhiteSpace(uciMove))
            return;

        if (!ChessBoard.TryPlayUciMove(uciMove))
        {
            AnalysisErrorText.Text =
                "Этот ход больше не является допустимым для текущей позиции.";

            AnalysisErrorText.Visibility = Visibility.Visible;
        }
    }

    private void DepthSlider_ValueChanged(
        object sender,
        RoutedPropertyChangedEventArgs<double> e)
    {
        if (DepthValueText is null)
            return;

        int depth = (int)e.NewValue;

        DepthValueText.Text = depth.ToString(
            CultureInfo.InvariantCulture);

        if (_isLoaded && !_isPaused)
            StartAnalysis();
    }

    private void ResetAnalysisDisplay()
    {
        EvaluationText.Text = "—";
        EvaluationDescription.Text = _isPaused
            ? "Ручной режим — анализ остановлен"
            : "Ожидание анализа";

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

    private static SolidColorBrush CreateBrush(string color)
    {
        return new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(color));
    }
}
