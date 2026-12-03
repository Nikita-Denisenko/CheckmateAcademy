
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;
using CheckmateAcademy.Domain.ValueObjects.Game;
using ChessColor = CheckmateAcademy.Domain.Enums.Color;

namespace CheckmateAcademy.Presentation;

public partial class ChessBoardView : UserControl
{
    private readonly Border[,] _squares = new Border[8, 8];
    private readonly TextBlock[,] _pieceTexts = new TextBlock[8, 8];
    private readonly Ellipse[,] _moveMarkers = new Ellipse[8, 8];

    private readonly Stack<MoveHistoryEntry> _redoStack = new();
    private readonly List<MoveHistoryEntry> _moveHistory = [];

    private readonly Canvas _analysisArrowCanvas = new()
    {
        IsHitTestVisible = false,
        ClipToBounds = true
    };

    private readonly List<(string From, string To)> _analysisArrows = [];

    private readonly Brush[] _analysisArrowBrushes =
    [
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(40, 145, 255)),
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(40, 205, 180)),
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(235, 174, 76))
    ];

    private static readonly Brush LightSquareBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(238, 222, 195));

    private static readonly Brush DarkSquareBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(174, 130, 96));

    private static readonly Brush WhitePieceBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));

    private static readonly Brush BlackPieceBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(38, 43, 53));

    private static readonly Brush WhitePieceOutlineBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(83, 91, 105));

    private static readonly Brush BlackPieceOutlineBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(238, 226, 205));

    private static readonly Brush CoordinateLightBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(116, 87, 64));

    private static readonly Brush CoordinateDarkBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 220, 193));

    private static readonly Brush LegalMoveBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromArgb(125, 22, 101, 52));

    private static readonly Brush SelectedSquareBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(65, 157, 255));

    private static readonly Brush LastMoveBrush =
        new SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 250, 204, 21));

    private readonly System.Windows.Media.Effects.DropShadowEffect _whitePieceShadow = new()
    {
        Color = Colors.Black,
        BlurRadius = 4,
        ShadowDepth = 1,
        Direction = 270,
        Opacity = 0.75
    };

    private readonly System.Windows.Media.Effects.DropShadowEffect _blackPieceShadow = new()
    {
        Color = Colors.Black,
        BlurRadius = 4,
        ShadowDepth = 1,
        Direction = 270,
        Opacity = 0.55
    };

    private BoardPosition? _selectedPosition;
    private List<Move> _pendingPromotion = [];
    private BoardPosition? _dragStartPosition;
    private Point _dragStartPoint;

    public static readonly DependencyProperty BoardProperty =
        DependencyProperty.Register(
            nameof(Board),
            typeof(ChessBoard),
            typeof(ChessBoardView),
            new PropertyMetadata(null, OnBoardChanged));

    public ChessBoard Board
    {
        get => (ChessBoard)GetValue(BoardProperty);
        set => SetValue(BoardProperty, value);
    }

    public IReadOnlyList<string> MoveHistory =>
        _moveHistory.Select(entry => entry.San).ToArray();

    public event EventHandler<MoveMadeEventArgs>? MoveMade;

    public event EventHandler? PositionChanged;

    public event EventHandler? MoveHistoryChanged;

    public ChessBoardView()
    {
        InitializeComponent();

        BuildBoard();

        Board = new ChessBoard();
    }

    private static void OnBoardChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is not ChessBoardView view)
            return;

        view._selectedPosition = null;
        view._pendingPromotion.Clear();
        view._redoStack.Clear();
        view._moveHistory.Clear();

        if (view.BoardGrid is not null)
        {
            view.PromotionPanel.Visibility = Visibility.Collapsed;

            view.ClearAnalysisArrows();
            view.RenderBoard();

            view.PositionChanged?.Invoke(view, EventArgs.Empty);
            view.MoveHistoryChanged?.Invoke(view, EventArgs.Empty);
        }
    }

    private void BuildBoard()
    {
        BoardGrid.Children.Clear();
        BoardGrid.RowDefinitions.Clear();
        BoardGrid.ColumnDefinitions.Clear();

        for (var i = 0; i < 8; i++)
        {
            BoardGrid.RowDefinitions.Add(
                new RowDefinition
                {
                    Height = new GridLength(1, GridUnitType.Star)
                });

            BoardGrid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(1, GridUnitType.Star)
                });
        }

        for (var row = 1; row <= 8; row++)
        {
            for (var column = 1; column <= 8; column++)
            {
                var position = new BoardPosition(row, column);
                var isLightSquare = (row + column) % 2 == 0;

                var pieceText = new TextBlock
                {
                    FontFamily = new FontFamily("Segoe UI Symbol"),
                    FontSize = 66,
                    FontWeight = FontWeights.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    IsHitTestVisible = false,
                    Effect = _whitePieceShadow,
                    Opacity = 1
                };

                var marker = new Ellipse
                {
                    Width = 17,
                    Height = 17,
                    Fill = LegalMoveBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false,
                    Visibility = Visibility.Collapsed
                };

                var squareContent = new Grid();

                squareContent.Children.Add(marker);
                squareContent.Children.Add(pieceText);

                if (column == 1)
                {
                    var rankLabel = new TextBlock
                    {
                        Text = (9 - row).ToString(),
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Foreground = isLightSquare
                            ? CoordinateLightBrush
                            : CoordinateDarkBrush,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(5, 3, 0, 0),
                        IsHitTestVisible = false
                    };

                    squareContent.Children.Add(rankLabel);
                }

                if (row == 8)
                {
                    var fileLabel = new TextBlock
                    {
                        Text = ((char)('a' + column - 1)).ToString(),
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Foreground = isLightSquare
                            ? CoordinateLightBrush
                            : CoordinateDarkBrush,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Margin = new Thickness(0, 0, 5, 3),
                        IsHitTestVisible = false
                    };

                    squareContent.Children.Add(fileLabel);
                }

                var square = new Border
                {
                    Background = GetSquareBrush(row, column),
                    BorderThickness = new Thickness(0),
                    Child = squareContent,
                    AllowDrop = true,
                    Tag = position,
                    Cursor = Cursors.Hand,
                    SnapsToDevicePixels = true
                };

                square.MouseLeftButtonDown += Square_MouseLeftButtonDown;
                square.MouseMove += Square_MouseMove;
                square.MouseLeftButtonUp += Square_MouseLeftButtonUp;
                square.Drop += Square_Drop;
                square.DragOver += Square_DragOver;

                Grid.SetRow(square, row - 1);
                Grid.SetColumn(square, column - 1);

                BoardGrid.Children.Add(square);

                _squares[row - 1, column - 1] = square;
                _pieceTexts[row - 1, column - 1] = pieceText;
                _moveMarkers[row - 1, column - 1] = marker;
            }
        }

        Grid.SetRow(_analysisArrowCanvas, 0);
        Grid.SetColumn(_analysisArrowCanvas, 0);
        Grid.SetRowSpan(_analysisArrowCanvas, 8);
        Grid.SetColumnSpan(_analysisArrowCanvas, 8);

        Panel.SetZIndex(_analysisArrowCanvas, 100);

        BoardGrid.Children.Add(_analysisArrowCanvas);

        _analysisArrowCanvas.SizeChanged +=
            (_, _) => RenderAnalysisArrows();
    }

    public void SetAnalysisArrows(
        IReadOnlyList<(string From, string To)> arrows)
    {
        _analysisArrows.Clear();

        if (arrows is not null)
        {
            _analysisArrows.AddRange(
                arrows.Where(arrow =>
                    IsValidSquare(arrow.From) &&
                    IsValidSquare(arrow.To)));
        }

        RenderAnalysisArrows();
    }

    public void ClearAnalysisArrows()
    {
        _analysisArrows.Clear();
        _analysisArrowCanvas.Children.Clear();
    }

    public IReadOnlyList<string> FormatUciVariation(
        IReadOnlyList<string> uciMoves)
    {
        if (uciMoves is null || uciMoves.Count == 0)
            return [];

        var variationBoard = new ChessBoard();

        foreach (var historyEntry in _moveHistory)
            variationBoard.MakeMove(historyEntry.Move);

        var sanMoves = new List<string>(uciMoves.Count);

        foreach (var uciMove in uciMoves)
        {
            if (!TryResolveUciMove(
                    variationBoard,
                    uciMove,
                    out var move))
            {
                break;
            }

            var san = CreateSan(variationBoard, move);

            variationBoard.MakeMove(move);

            san += GetMoveSuffix(variationBoard);

            sanMoves.Add(san);
        }

        return sanMoves;
    }

    private static bool TryResolveUciMove(
        ChessBoard board,
        string uci,
        out Move move)
    {
        move = null!;

        if (string.IsNullOrWhiteSpace(uci) ||
            uci.Length is not (4 or 5))
        {
            return false;
        }

        var fromFile = char.ToLowerInvariant(uci[0]);
        var fromRank = uci[1];
        var toFile = char.ToLowerInvariant(uci[2]);
        var toRank = uci[3];

        if (fromFile is < 'a' or > 'h' ||
            toFile is < 'a' or > 'h' ||
            fromRank is < '1' or > '8' ||
            toRank is < '1' or > '8')
        {
            return false;
        }

        var from = new BoardPosition(
            9 - (fromRank - '0'),
            fromFile - 'a' + 1);

        var to = new BoardPosition(
            9 - (toRank - '0'),
            toFile - 'a' + 1);

        var legalMoves = board.GetLegalMoves(from)
            .Where(candidate => candidate.To == to)
            .ToList();

        if (uci.Length == 5)
        {
            var promotion = char.ToLowerInvariant(uci[4]) switch
            {
                'q' => PieceType.Queen,
                'r' => PieceType.Rook,
                'b' => PieceType.Bishop,
                'n' => PieceType.Knight,
                _ => (PieceType?)null
            };

            if (!promotion.HasValue)
                return false;

            legalMoves = legalMoves
                .Where(candidate =>
                    candidate.Promotion == promotion.Value)
                .ToList();
        }
        else if (legalMoves.Any(candidate => candidate.Promotion.HasValue))
        {
            legalMoves = legalMoves
                .Where(candidate =>
                    candidate.Promotion == PieceType.Queen)
                .ToList();
        }

        if (legalMoves.Count != 1)
            return false;

        move = legalMoves[0];
        return true;
    }

    private void RenderAnalysisArrows()
    {
        _analysisArrowCanvas.Children.Clear();

        var width = _analysisArrowCanvas.ActualWidth;
        var height = _analysisArrowCanvas.ActualHeight;

        if (width <= 0 || height <= 0)
            return;

        foreach (var (arrow, index) in _analysisArrows.Select(
                     (arrow, index) => (arrow, index)))
        {
            var start = GetSquareCenter(arrow.From, width, height);
            var end = GetSquareCenter(arrow.To, width, height);

            var direction = end - start;

            if (direction.Length < 1)
                continue;

            direction.Normalize();

            var shortenedEnd = end - direction * 13;
            var arrowBase = shortenedEnd - direction * 17;

            var perpendicular = new Vector(
                -direction.Y,
                direction.X);

            const double headWidth = 9;

            var brush = _analysisArrowBrushes[
                index % _analysisArrowBrushes.Length];

            var line = new Line
            {
                X1 = start.X,
                Y1 = start.Y,
                X2 = arrowBase.X,
                Y2 = arrowBase.Y,
                Stroke = brush,
                StrokeThickness = 7,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Opacity = 0.85
            };

            var arrowHead = new Polygon
            {
                Fill = brush,
                Points = new PointCollection
                {
                    shortenedEnd,
                    arrowBase + perpendicular * headWidth,
                    arrowBase - perpendicular * headWidth
                },
                Opacity = 0.9
            };

            _analysisArrowCanvas.Children.Add(line);
            _analysisArrowCanvas.Children.Add(arrowHead);
        }
    }

    private static Point GetSquareCenter(
        string square,
        double width,
        double height)
    {
        var column = square[0] - 'a' + 1;
        var rank = square[1] - '0';
        var row = 9 - rank;

        return new Point(
            (column - 0.5) * width / 8,
            (row - 0.5) * height / 8);
    }

    private static bool IsValidSquare(string square)
    {
        return square is { Length: 2 } &&
               square[0] is >= 'a' and <= 'h' &&
               square[1] is >= '1' and <= '8';
    }

    private static Brush GetSquareBrush(int row, int column)
    {
        return (row + column) % 2 == 0
            ? LightSquareBrush
            : DarkSquareBrush;
    }

    private void RenderBoard()
    {
        if (Board is null || BoardGrid is null)
            return;

        var legalMoves = Board.GetLegalMoves();

        for (var row = 1; row <= 8; row++)
        {
            for (var column = 1; column <= 8; column++)
            {
                var position = new BoardPosition(row, column);
                var piece = Board.GetPieceAt(position);

                var square = _squares[row - 1, column - 1];
                var pieceText = _pieceTexts[row - 1, column - 1];
                var marker = _moveMarkers[row - 1, column - 1];

                pieceText.Text = piece is null
                    ? string.Empty
                    : GetPieceGlyph(piece);

                var isWhitePiece = piece?.Color == ChessColor.White;

                pieceText.Foreground = isWhitePiece
                    ? WhitePieceBrush
                    : BlackPieceBrush;

                pieceText.Effect = isWhitePiece
                    ? _whitePieceShadow
                    : _blackPieceShadow;

                pieceText.Opacity = 1;

                var isSelected = _selectedPosition == position;

                var isLastMove = Board.LastMove is not null &&
                    (Board.LastMove.From == position ||
                     Board.LastMove.To == position);

                square.BorderThickness = isSelected
                    ? new Thickness(3)
                    : isLastMove
                        ? new Thickness(2)
                        : new Thickness(0);

                square.BorderBrush = isSelected
                    ? SelectedSquareBrush
                    : LastMoveBrush;

                var isLegalTarget = _selectedPosition.HasValue &&
                    legalMoves.Any(move =>
                        move.From == _selectedPosition.Value &&
                        move.To == position);

                marker.Visibility = isLegalTarget
                    ? Visibility.Visible
                    : Visibility.Collapsed;

                marker.Width = piece is null ? 18 : 66;
                marker.Height = piece is null ? 18 : 66;

                if (piece is not null && isLegalTarget)
                {
                    marker.Fill = Brushes.Transparent;
                    marker.Stroke = LegalMoveBrush;
                    marker.StrokeThickness = 5;
                }
                else
                {
                    marker.Fill = LegalMoveBrush;
                    marker.Stroke = Brushes.Transparent;
                    marker.StrokeThickness = 0;
                }
            }
        }

        UpdateStatus();
        UpdateToolbar();
    }

    private static string GetPieceGlyph(Piece piece)
    {
        return piece switch
        {
            King => "♚",
            Queen => "♛",
            Rook => "♜",
            Bishop => "♝",
            Knight => "♞",
            Pawn => "♟",
            _ => string.Empty
        };
    }

    private void Square_MouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        if (sender is not Border square ||
            square.Tag is not BoardPosition position ||
            _pendingPromotion.Count > 0)
        {
            return;
        }

        _dragStartPosition = position;
        _dragStartPoint = e.GetPosition(BoardGrid);

        var piece = Board.GetPieceAt(position);

        if (_selectedPosition.HasValue)
        {
            var selectedPiece = Board.GetPieceAt(_selectedPosition.Value);

            if (selectedPiece is not null &&
                selectedPiece.Color == Board.Position.SideToMove &&
                selectedPiece.Color == piece?.Color)
            {
                _selectedPosition = position;
                RenderBoard();
                return;
            }

            var matchingMoves = Board.GetLegalMoves(_selectedPosition.Value)
                .Where(move => move.To == position)
                .ToList();

            if (matchingMoves.Count > 0)
            {
                TryExecuteMove(matchingMoves);
                return;
            }
        }

        if (piece is not null &&
            piece.Color == Board.Position.SideToMove)
        {
            _selectedPosition = position;
        }
        else
        {
            _selectedPosition = null;
        }

        RenderBoard();
    }

    private void Square_MouseMove(
        object sender,
        MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed ||
            !_dragStartPosition.HasValue ||
            _pendingPromotion.Count > 0)
        {
            return;
        }

        var currentPoint = e.GetPosition(BoardGrid);
        var difference = _dragStartPoint - currentPoint;

        if (Math.Abs(difference.X) <
                SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(difference.Y) <
                SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var from = _dragStartPosition.Value;
        var piece = Board.GetPieceAt(from);

        if (piece is null ||
            piece.Color != Board.Position.SideToMove)
        {
            return;
        }

        _selectedPosition = from;
        RenderBoard();

        var data = new DataObject(typeof(BoardPosition), from);

        DragDrop.DoDragDrop(
            (DependencyObject)sender,
            data,
            DragDropEffects.Move);

        _dragStartPosition = null;
    }

    private void Square_MouseLeftButtonUp(
        object sender,
        MouseButtonEventArgs e)
    {
        _dragStartPosition = null;
    }

    private void Square_DragOver(
        object sender,
        DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(typeof(BoardPosition))
            ? DragDropEffects.Move
            : DragDropEffects.None;

        e.Handled = true;
    }

    private void Square_Drop(
        object sender,
        DragEventArgs e)
    {
        if (sender is not Border square ||
            square.Tag is not BoardPosition target ||
            !e.Data.GetDataPresent(typeof(BoardPosition)))
        {
            return;
        }

        var source =
            (BoardPosition)e.Data.GetData(typeof(BoardPosition))!;

        var moves = Board.GetLegalMoves(source)
            .Where(move => move.To == target)
            .ToList();

        if (moves.Count > 0)
            TryExecuteMove(moves);

        _dragStartPosition = null;
    }

    private void TryExecuteMove(List<Move> moves)
    {
        if (moves.Count == 0)
            return;

        if (moves.Count > 1 &&
            moves.All(move => move.Promotion.HasValue))
        {
            _pendingPromotion = moves;
            PromotionPanel.Visibility = Visibility.Visible;
            RenderBoard();
            return;
        }

        ApplyMove(moves[0]);
    }

    private void ApplyMove(Move move)
    {
        try
        {
            var san = CreateSan(Board, move);

            Board.MakeMove(move);

            san += GetMoveSuffix(Board);

            _moveHistory.Add(new MoveHistoryEntry(move, san));
            _redoStack.Clear();

            _selectedPosition = null;
            _pendingPromotion.Clear();

            PromotionPanel.Visibility = Visibility.Collapsed;

            ClearAnalysisArrows();
            RenderBoard();

            MoveMade?.Invoke(
                this,
                new MoveMadeEventArgs(move, Board));

            PositionChanged?.Invoke(this, EventArgs.Empty);
            MoveHistoryChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            _selectedPosition = null;
            _pendingPromotion.Clear();

            PromotionPanel.Visibility = Visibility.Collapsed;

            RenderBoard();

            StatusText.Text = exception.Message;
        }
    }

    private static string CreateSan(
        ChessBoard board,
        Move move)
    {
        var piece = board.GetPieceAt(move.From);

        if (piece is null)
            throw new DomainException("Piece was not found.");

        if (move.Type == MoveType.Castling)
            return move.To.Column == 7 ? "O-O" : "O-O-O";

        var isCapture =
            board.GetPieceAt(move.To) is not null ||
            move.Type == MoveType.EnPassant;

        var notation = new StringBuilder();

        var pieceLetter = GetSanPieceLetter(piece);

        if (pieceLetter != '\0')
        {
            notation.Append(pieceLetter);

            AppendDisambiguation(notation, board, move, piece);
        }
        else if (isCapture)
        {
            notation.Append((char)('a' + move.From.Column - 1));
        }

        if (isCapture)
            notation.Append('x');

        notation.Append(GetSquareName(move.To));

        if (move.Promotion.HasValue)
        {
            notation.Append('=');
            notation.Append(GetPromotionLetter(move.Promotion.Value));
        }

        return notation.ToString();
    }

    private static void AppendDisambiguation(
        StringBuilder notation,
        ChessBoard board,
        Move move,
        Piece movingPiece)
    {
        var competingMoves = board.GetLegalMoves()
            .Where(candidate =>
                candidate.From != move.From &&
                candidate.To == move.To)
            .Where(candidate =>
            {
                var candidatePiece = board.GetPieceAt(candidate.From);

                return candidatePiece is not null &&
                       candidatePiece.Color == movingPiece.Color &&
                       candidatePiece.GetType() == movingPiece.GetType();
            })
            .ToArray();

        if (competingMoves.Length == 0)
            return;

        var sameFile = competingMoves.Any(candidate =>
            candidate.From.Column == move.From.Column);

        var sameRank = competingMoves.Any(candidate =>
            candidate.From.Row == move.From.Row);

        if (!sameFile)
        {
            notation.Append((char)('a' + move.From.Column - 1));
            return;
        }

        if (!sameRank)
        {
            notation.Append((char)('0' + 9 - move.From.Row));
            return;
        }

        notation.Append((char)('a' + move.From.Column - 1));
        notation.Append((char)('0' + 9 - move.From.Row));
    }

    private static string GetMoveSuffix(ChessBoard board)
    {
        var sideToMove = board.Position.SideToMove;

        if (board.IsCheckmate(sideToMove))
            return "#";

        if (board.IsKingInCheck(sideToMove))
            return "+";

        return string.Empty;
    }

    private static char GetSanPieceLetter(Piece piece)
    {
        return piece switch
        {
            King => 'K',
            Queen => 'Q',
            Rook => 'R',
            Bishop => 'B',
            Knight => 'N',
            _ => '\0'
        };
    }

    private static char GetPromotionLetter(PieceType pieceType)
    {
        return pieceType switch
        {
            PieceType.Queen => 'Q',
            PieceType.Rook => 'R',
            PieceType.Bishop => 'B',
            PieceType.Knight => 'N',
            _ => throw new ArgumentOutOfRangeException(nameof(pieceType))
        };
    }

    private static string GetSquareName(BoardPosition position)
    {
        var file = (char)('a' + position.Column - 1);
        var rank = (char)('0' + 9 - position.Row);

        return string.Concat(file, rank);
    }

    private void PromotionButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.Tag is not string value ||
            !Enum.TryParse<PieceType>(value, out var pieceType))
        {
            return;
        }

        var move = _pendingPromotion.FirstOrDefault(
            item => item.Promotion == pieceType);

        if (move is not null)
            ApplyMove(move);
    }

    private void CancelPromotionButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        _pendingPromotion.Clear();
        PromotionPanel.Visibility = Visibility.Collapsed;
        RenderBoard();
    }

    private void UndoButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        Undo();
    }

    private void RedoButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        Redo();
    }

    private void RestartButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        Board = new ChessBoard();
    }

    public void Undo()
    {
        if (Board.LastMove is null || _moveHistory.Count == 0)
            return;

        try
        {
            var historyEntry = _moveHistory[^1];

            Board.UndoMove();

            _moveHistory.RemoveAt(_moveHistory.Count - 1);
            _redoStack.Push(historyEntry);

            _selectedPosition = null;
            _pendingPromotion.Clear();

            PromotionPanel.Visibility = Visibility.Collapsed;

            ClearAnalysisArrows();
            RenderBoard();

            PositionChanged?.Invoke(this, EventArgs.Empty);
            MoveHistoryChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            StatusText.Text = exception.Message;
        }
    }

    public void Redo()
    {
        if (_redoStack.Count == 0)
            return;

        var historyEntry = _redoStack.Pop();

        try
        {
            Board.MakeMove(historyEntry.Move);

            _moveHistory.Add(historyEntry);

            _selectedPosition = null;
            _pendingPromotion.Clear();

            PromotionPanel.Visibility = Visibility.Collapsed;

            ClearAnalysisArrows();
            RenderBoard();

            MoveMade?.Invoke(
                this,
                new MoveMadeEventArgs(historyEntry.Move, Board));

            PositionChanged?.Invoke(this, EventArgs.Empty);
            MoveHistoryChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            _redoStack.Push(historyEntry);
            StatusText.Text = exception.Message;
        }
    }

    private void UpdateToolbar()
    {
        UndoButton.IsEnabled = Board.LastMove is not null;
        RedoButton.IsEnabled = _redoStack.Count > 0;
    }

    public bool TryPlayUciMove(string uci)
    {
        if (!TryResolveUciMove(Board, uci, out var move))
            return false;

        ApplyMove(move);
        return true;
    }

    private void UpdateStatus()
    {
        var sideToMove = Board.Position.SideToMove;

        if (Board.IsCheckmate(sideToMove))
        {
            StatusText.Text = sideToMove == ChessColor.White
                ? "Мат. Победили чёрные."
                : "Мат. Победили белые.";

            return;
        }

        if (Board.IsStalemate(sideToMove))
        {
            StatusText.Text = "Пат. Ничья.";
            return;
        }

        var side = sideToMove == ChessColor.White
            ? "Ход белых"
            : "Ход чёрных";

        StatusText.Text = Board.IsKingInCheck(sideToMove)
            ? $"{side} · Шах"
            : side;
    }

    private sealed record MoveHistoryEntry(Move Move, string San);
}

public sealed class MoveMadeEventArgs : EventArgs
{
    public Move Move { get; }

    public ChessBoard Board { get; }

    public MoveMadeEventArgs(Move move, ChessBoard board)
    {
        Move = move;
        Board = board;
    }
}
