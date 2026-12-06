using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Requests.Studies;
using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.Studies;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Presentation.Controls.Dialogs;
using ChessCastlingRights = CheckmateAcademy.Domain.Enums.CastlingRights;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class StudyView : UserControl
    {
        private readonly IStudyService _studyService;
        private readonly IChessAnalysisService _analysisService;
        private readonly IFenConverter _fenConverter;
        private readonly int _studyId;
        private readonly Action _back;

        private StudyResponse? _study;
        private StudyChapterResponse? _chapter;

        private int? _selectedParentNodeId;
        private IReadOnlyList<StudyMoveNodeResponse> _selectedPath = [];

        private int? _selectedBranchRootId;
        private IReadOnlyList<StudyMoveNodeResponse> _selectedBranchParentPath = [];

        private CancellationTokenSource? _analysisCancellation;
        private Task? _analysisTask;

        private bool _isLoaded;
        private bool _isRestoringPosition;
        private bool _isSavingMove;
        private bool _isPaused;
        private int _selectedMultiPv = 3;

        public StudyView(
            IStudyService studyService,
            IChessAnalysisService analysisService,
            IFenConverter fenConverter,
            int studyId,
            Action back)
        {
            _studyService = studyService ?? throw new ArgumentNullException(nameof(studyService));
            _analysisService = analysisService ?? throw new ArgumentNullException(nameof(analysisService));
            _fenConverter = fenConverter ?? throw new ArgumentNullException(nameof(fenConverter));
            _studyId = studyId;
            _back = back ?? throw new ArgumentNullException(nameof(back));

            InitializeComponent();

            DepthSlider.Value = DepthSlider.Maximum;

            StudyBoard.ConfigureForStudy();
            StudyBoard.MoveMade += StudyBoard_MoveMade;

            UpdateMultiPvButtons();
            UpdateNavigationButtons();

            Loaded += StudyView_Loaded;
            Unloaded += StudyView_Unloaded;
        }

        private async void StudyView_Loaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = true;
            Loaded -= StudyView_Loaded;

            await LoadStudyAsync();

            if (_chapter is not null && !_isPaused)
                StartAnalysis();
        }

        private void StudyView_Unloaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = false;
            StopAnalysis();
            StudyBoard.ClearAnalysisArrows();
            StudyBoard.MoveMade -= StudyBoard_MoveMade;
        }

        private async Task LoadStudyAsync(int? selectedChapterId = null)
        {
            try
            {
                _study = await _studyService.GetStudyAsync(
                    new GetStudyRequest(_studyId),
                    CancellationToken.None);

                StudyNameInput.Text = _study.Name;
                StudyDescriptionInput.Text = _study.Description ?? string.Empty;

                ChaptersList.ItemsSource = _study.Chapters;

                StudyChapterResponse? selectedChapter =
                    selectedChapterId.HasValue
                        ? _study.Chapters.FirstOrDefault(x => x.Id == selectedChapterId.Value)
                        : null;

                selectedChapter ??= _study.Chapters
                    .OrderBy(x => x.Order)
                    .FirstOrDefault();

                if (selectedChapter is null)
                {
                    StopAnalysis();

                    _chapter = null;
                    _selectedParentNodeId = null;
                    _selectedPath = [];
                    ClearNavigationBranch();

                    ChaptersList.SelectedItem = null;
                    DeleteChapterButton.IsEnabled = false;

                    MoveLinesPanel.Children.Clear();
                    StudyBoard.Board = new ChessBoard();

                    ResetAnalysisDisplay();
                    UpdateNavigationButtons();
                    return;
                }

                ChaptersList.SelectedItem = selectedChapter;
                SelectChapter(selectedChapter);
            }
            catch (Exception exception)
            {
                ShowError(exception.Message, "Не удалось загрузить студию");
            }
        }

        private void ChaptersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ChaptersList.SelectedItem is StudyChapterResponse chapter &&
                chapter.Id != _chapter?.Id)
            {
                SelectChapter(chapter);
            }
        }

        private void SelectChapter(StudyChapterResponse chapter)
        {
            StopAnalysis();

            _chapter = chapter;
            _selectedParentNodeId = null;
            _selectedPath = [];
            ClearNavigationBranch();

            DeleteChapterButton.IsEnabled = chapter.Order != 1;

            StudyBoard.Board = CreateBoard(chapter.InitialPosition);

            RefreshMoveLines();
            ResetAnalysisDisplay();
            UpdateNavigationButtons();

            if (_isLoaded && !_isPaused)
                StartAnalysis();
        }

        private async void SaveStudyInfo_Click(object sender, RoutedEventArgs e)
        {
            string name = StudyNameInput.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                ShowInformation("Название студии не может быть пустым.");
                return;
            }

            try
            {
                await _studyService.UpdateStudyInfoAsync(
                    new UpdateStudyInfoRequest(
                        _studyId,
                        name,
                        NormalizeText(StudyDescriptionInput.Text)),
                    CancellationToken.None);

                await LoadStudyAsync(_chapter?.Id);
            }
            catch (Exception exception)
            {
                ShowError(exception.Message, "Не удалось сохранить студию");
            }
        }

        private async void CreateChapter_Click(object sender, RoutedEventArgs e)
        {
            CreateStudyChapterWindow window = new()
            {
                Owner = Window.GetWindow(this)
            };

            if (window.ShowDialog() != true)
                return;

            string title = window.ChapterTitle;

            if (string.IsNullOrWhiteSpace(title))
                return;

            try
            {
                StudyResponse response = await _studyService.CreateStudyChapterAsync(
                    new CreateStudyChapterRequest(_studyId, title),
                    CancellationToken.None);

                _study = response;

                StudyChapterResponse? createdChapter = response.Chapters
                    .OrderByDescending(x => x.Order)
                    .FirstOrDefault();

                await LoadStudyAsync(createdChapter?.Id);
            }
            catch (Exception exception)
            {
                ShowError(exception.Message, "Не удалось создать главу");
            }
        }

        private async void SaveChapterTitle_Click(object sender, RoutedEventArgs e)
        {
            if (_chapter is null)
                return;

            RenameStudyChapterWindow window = new(_chapter.Title)
            {
                Owner = Window.GetWindow(this)
            };

            if (window.ShowDialog() != true)
                return;

            string title = window.ChapterTitle;

            if (string.IsNullOrWhiteSpace(title))
                return;

            try
            {
                await _studyService.UpdateStudyChapterInfoAsync(
                    new UpdateStudyChapterInfoRequest(
                        _studyId,
                        _chapter.Id,
                        title),
                    CancellationToken.None);

                await LoadStudyAsync(_chapter.Id);
            }
            catch (Exception exception)
            {
                ShowError(exception.Message, "Не удалось переименовать главу");
            }
        }

        private async void DeleteChapter_Click(object sender, RoutedEventArgs e)
        {
            if (_chapter is null || _chapter.Order == 1)
                return;

            ConfirmationDialogWindow window = new(
                "Удаление главы",
                $"Ты действительно хочешь удалить главу «{_chapter.Title}»?",
                "Глава и все сохранённые в ней ходы будут удалены без возможности восстановления.",
                "Удалить главу")
            {
                Owner = Window.GetWindow(this)
            };

            if (window.ShowDialog() != true)
                return;

            int chapterId = _chapter.Id;

            try
            {
                StopAnalysis();

                await _studyService.DeleteStudyChapterAsync(
                    new DeleteStudyChapterRequest(_studyId, chapterId),
                    CancellationToken.None);

                await LoadStudyAsync();
            }
            catch (Exception exception)
            {
                ShowError(exception.Message, "Не удалось удалить главу");
            }
        }

        private async void StudyBoard_MoveMade(object? sender, MoveMadeEventArgs e)
        {
            if (_chapter is null || _isRestoringPosition || _isSavingMove)
                return;

            _isSavingMove = true;
            StopAnalysis();

            Move move = e.Move;
            int? parentNodeId = _selectedParentNodeId;
            int chapterId = _chapter.Id;

            try
            {
                StudyResponse response = await _studyService.MakeMoveAsync(
                    new MakeStudyMoveRequest(
                        _studyId,
                        chapterId,
                        parentNodeId,
                        move.From.Row,
                        move.From.Column,
                        move.To.Row,
                        move.To.Column,
                        move.Type,
                        move.Promotion,
                        null),
                    CancellationToken.None);

                _study = response;
                _chapter = response.Chapters.First(x => x.Id == chapterId);

                StudyMoveNodeResponse? createdNode = FindNewMove(
                    _chapter.Moves,
                    parentNodeId,
                    move);

                if (createdNode is null)
                {
                    throw new InvalidOperationException(
                        "Сохранённый ход не найден в дереве вариантов.");
                }

                StudyMoveTreeItem? createdItem = FindTreeItem(
                    _chapter.Moves,
                    createdNode.Id);

                _selectedParentNodeId = createdNode.Id;
                _selectedPath = createdItem?.Path ?? [];
                SelectNavigationBranch(_selectedPath);

                RefreshMoveLines();
                UpdateNavigationButtons();

                if (_isLoaded && !_isPaused)
                    StartAnalysis();
            }
            catch (Exception exception)
            {
                ShowError(exception.Message, "Не удалось сохранить ход");
                RestoreSelectedPosition();
            }
            finally
            {
                _isSavingMove = false;
            }
        }

        private void RefreshMoveLines()
        {
            MoveLinesPanel.Children.Clear();

            if (_chapter is null)
            {
                UpdateNavigationButtons();
                return;
            }

            if (_chapter.Moves.Count == 0)
            {
                MoveLinesPanel.Children.Add(new TextBlock
                {
                    Text = "Пока нет ходов. Сделай первый ход на доске.",
                    Foreground = Brush("#B4C7E0"),
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(5, 8, 5, 8)
                });

                UpdateNavigationButtons();
                return;
            }

            RenderMoveTree(_chapter.Moves, [], MoveLinesPanel);
            UpdateNavigationButtons();
        }

        private void RenderMoveTree(
            IReadOnlyList<StudyMoveNodeResponse> availableMoves,
            IReadOnlyList<StudyMoveNodeResponse> parentPath,
            Panel target)
        {
            if (availableMoves.Count == 0)
                return;

            WrapPanel mainLine = new()
            {
                Orientation = Orientation.Horizontal
            };

            IReadOnlyList<StudyMoveNodeResponse> currentMoves = availableMoves;
            IReadOnlyList<StudyMoveNodeResponse> currentPath = parentPath;
            int lineIndex = 0;

            while (currentMoves.Count > 0)
            {
                StudyMoveNodeResponse mainMove = currentMoves[0];
                IReadOnlyList<StudyMoveNodeResponse> mainMovePath =
                    currentPath.Append(mainMove).ToArray();

                StudyMoveTreeItem mainItem = new(mainMove, mainMovePath);
                StackPanel moveGroup = new()
                {
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 0, 2, 3)
                };

                WrapPanel moveRow = new()
                {
                    Orientation = Orientation.Horizontal
                };

                string prefix = GetMoveNumberPrefix(mainItem, lineIndex);

                if (!string.IsNullOrEmpty(prefix))
                {
                    moveRow.Children.Add(new TextBlock
                    {
                        Text = prefix,
                        Foreground = Brush("#8BAFD5"),
                        FontSize = 11,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(3, 0, 1, 0)
                    });
                }

                moveRow.Children.Add(CreateMoveButton(mainItem));
                moveGroup.Children.Add(moveRow);

                for (int i = 1; i < currentMoves.Count; i++)
                {
                    StudyMoveNodeResponse alternative = currentMoves[i];
                    StackPanel branchContent = new()
                    {
                        Margin = new Thickness(8, 2, 0, 3)
                    };

                    Border branchBorder = new()
                    {
                        BorderBrush = Brush("#42658A"),
                        BorderThickness = new Thickness(2, 0, 0, 0),
                        Padding = new Thickness(7, 2, 0, 2),
                        Child = branchContent
                    };

                    branchContent.Children.Add(new TextBlock
                    {
                        Text = "ВАРИАНТ",
                        Foreground = Brush("#6F91B8"),
                        FontSize = 9,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(2, 0, 0, 2)
                    });

                    moveGroup.Children.Add(branchBorder);
                    RenderMoveTree([alternative], currentPath, branchContent);
                }

                mainLine.Children.Add(moveGroup);

                currentPath = mainMovePath;
                currentMoves = mainMove.NextMoves;
                lineIndex++;
            }

            target.Children.Add(mainLine);
        }

        private Button CreateMoveButton(StudyMoveTreeItem item)
        {
            bool isSelected = _selectedParentNodeId == item.Node.Id;

            Button moveButton = new()
            {
                Content = item.Node.Move.Notation,
                Tag = item,
                Style = (Style)FindResource("MoveButton"),
                Background = isSelected
                    ? Brush("#2C5D91")
                    : Brushes.Transparent,
                BorderBrush = isSelected
                    ? Brush("#8CC4FF")
                    : Brushes.Transparent,
                Foreground = isSelected
                    ? Brushes.White
                    : Brush("#DCEBFF"),
                ToolTip = item.Node.Move.Comment ?? "Перейти к позиции",
                FontWeight = isSelected
                    ? FontWeights.Bold
                    : FontWeights.SemiBold
            };

            moveButton.Click += MoveButton_Click;
            return moveButton;
        }

        private string GetMoveNumberPrefix(
            StudyMoveTreeItem item,
            int lineIndex)
        {
            if (_chapter is null)
                return string.Empty;

            int initialPly = _chapter.InitialPosition.SideToMove == Domain.Enums.Color.White
                ? 0
                : 1;

            int ply = initialPly + item.Path.Count - 1;
            int moveNumber = _chapter.InitialPosition.FullmoveNumber + ply / 2;
            bool isWhiteMove = ply % 2 == 0;

            if (isWhiteMove)
                return $"{moveNumber}.";

            return lineIndex == 0
                ? $"{moveNumber}..."
                : string.Empty;
        }

        private void MoveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_chapter is null ||
                sender is not Button { Tag: StudyMoveTreeItem item })
            {
                return;
            }

            SelectNavigationBranch(item.Path);
            NavigateToPath(item.Path);
        }

        private void FirstMove_Click(object sender, RoutedEventArgs e)
        {
            IReadOnlyList<StudyMoveNodeResponse> startPath =
                _selectedBranchRootId.HasValue
                    ? _selectedBranchParentPath
                    : [];

            NavigateToPath(startPath);
        }

        private void PreviousMove_Click(object sender, RoutedEventArgs e)
        {
            int branchStartPly = GetNavigationBranchStartPly();

            if (_selectedPath.Count <= branchStartPly)
                return;

            NavigateToPath(
                _selectedPath.Take(_selectedPath.Count - 1).ToArray());
        }

        private void NextMove_Click(object sender, RoutedEventArgs e)
        {
            if (_chapter is null)
                return;

            if (_selectedBranchRootId.HasValue &&
                _selectedPath.Count == _selectedBranchParentPath.Count)
            {
                StudyMoveNodeResponse? branchRoot = FindNode(
                    _chapter.Moves,
                    _selectedBranchRootId.Value);

                if (branchRoot is not null)
                {
                    NavigateToPath(
                        _selectedBranchParentPath.Append(branchRoot).ToArray());
                }

                return;
            }

            IReadOnlyList<StudyMoveNodeResponse> nextMoves =
                _selectedPath.Count == 0
                    ? _chapter.Moves
                    : _selectedPath[^1].NextMoves;

            if (nextMoves.Count == 0)
                return;

            NavigateToPath(
                _selectedPath.Append(nextMoves[0]).ToArray());
        }

        private void LastMove_Click(object sender, RoutedEventArgs e)
        {
            if (_chapter is null)
                return;

            List<StudyMoveNodeResponse> path = _selectedPath.ToList();

            if (_selectedBranchRootId.HasValue &&
                path.Count == _selectedBranchParentPath.Count)
            {
                StudyMoveNodeResponse? branchRoot = FindNode(
                    _chapter.Moves,
                    _selectedBranchRootId.Value);

                if (branchRoot is null)
                    return;

                path.Add(branchRoot);
            }

            IReadOnlyList<StudyMoveNodeResponse> nextMoves =
                path.Count == 0
                    ? _chapter.Moves
                    : path[^1].NextMoves;

            while (nextMoves.Count > 0)
            {
                StudyMoveNodeResponse nextNode = nextMoves[0];
                path.Add(nextNode);
                nextMoves = nextNode.NextMoves;
            }

            if (path.Count > _selectedPath.Count)
                NavigateToPath(path);
        }

        private void NavigateToPath(IReadOnlyList<StudyMoveNodeResponse> path)
        {
            if (_chapter is null)
                return;

            try
            {
                StopAnalysis();

                _selectedPath = path.ToArray();
                _selectedParentNodeId = _selectedPath.Count == 0
                    ? null
                    : _selectedPath[^1].Id;

                StudyBoard.Board = CreateBoard(
                    _chapter.InitialPosition,
                    _selectedPath);

                RefreshMoveLines();
                ResetAnalysisDisplay();
                UpdateNavigationButtons();

                if (_isLoaded && !_isPaused)
                    StartAnalysis();
            }
            catch (Exception exception)
            {
                ShowError(exception.Message, "Не удалось перейти к позиции");
            }
        }

        private void SelectNavigationBranch(
            IReadOnlyList<StudyMoveNodeResponse> path)
        {
            ClearNavigationBranch();

            if (_chapter is null || path.Count == 0)
                return;

            for (int i = path.Count - 1; i >= 0; i--)
            {
                IReadOnlyList<StudyMoveNodeResponse> siblings =
                    i == 0
                        ? _chapter.Moves
                        : path[i - 1].NextMoves;

                if (siblings.Count == 0 || siblings[0].Id == path[i].Id)
                    continue;

                _selectedBranchRootId = path[i].Id;
                _selectedBranchParentPath = path.Take(i).ToArray();
                return;
            }
        }

        private void ClearNavigationBranch()
        {
            _selectedBranchRootId = null;
            _selectedBranchParentPath = [];
        }

        private int GetNavigationBranchStartPly()
        {
            return _selectedBranchRootId.HasValue
                ? _selectedBranchParentPath.Count
                : 0;
        }

        private bool IsSelectedPathInsideBranch()
        {
            if (!_selectedBranchRootId.HasValue)
                return true;

            if (_selectedPath.Count < _selectedBranchParentPath.Count)
                return false;

            for (int i = 0; i < _selectedBranchParentPath.Count; i++)
            {
                if (_selectedPath[i].Id != _selectedBranchParentPath[i].Id)
                    return false;
            }

            return _selectedPath.Count == _selectedBranchParentPath.Count ||
                   _selectedPath[_selectedBranchParentPath.Count].Id == _selectedBranchRootId.Value;
        }

        private void UpdateNavigationButtons()
        {
            if (FirstMoveButton is null)
                return;

            if (!IsSelectedPathInsideBranch())
                ClearNavigationBranch();

            int branchStartPly = GetNavigationBranchStartPly();
            bool hasPrevious = _selectedPath.Count > branchStartPly;

            bool hasNext;

            if (_chapter is null)
            {
                hasNext = false;
            }
            else if (_selectedBranchRootId.HasValue &&
                     _selectedPath.Count == branchStartPly)
            {
                hasNext = FindNode(_chapter.Moves, _selectedBranchRootId.Value) is not null;
            }
            else
            {
                IReadOnlyList<StudyMoveNodeResponse> nextMoves =
                    _selectedPath.Count == 0
                        ? _chapter.Moves
                        : _selectedPath[^1].NextMoves;

                hasNext = nextMoves.Count > 0;
            }

            FirstMoveButton.IsEnabled = hasPrevious;
            PreviousMoveButton.IsEnabled = hasPrevious;
            NextMoveButton.IsEnabled = hasNext;
            LastMoveButton.IsEnabled = hasNext;
        }

        private async void DeleteMoveBranch_Click(object sender, RoutedEventArgs e)
        {
            if (_chapter is null || !_selectedParentNodeId.HasValue)
            {
                ShowInformation("Сначала выбери ход, который нужно удалить.");
                return;
            }

            ConfirmationDialogWindow window = new(
                "Удаление варианта",
                "Удалить выбранный ход и все его продолжения?",
                "Это действие нельзя отменить. Остальные варианты партии останутся без изменений.",
                "Удалить вариант")
            {
                Owner = Window.GetWindow(this)
            };

            if (window.ShowDialog() != true)
                return;

            int nodeId = _selectedParentNodeId.Value;
            int chapterId = _chapter.Id;

            int? parentId = _selectedPath.Count > 1
                ? _selectedPath[^2].Id
                : null;

            IReadOnlyList<StudyMoveNodeResponse> parentPath =
                _selectedPath.Count > 1
                    ? _selectedPath.Take(_selectedPath.Count - 1).ToArray()
                    : [];

            try
            {
                StopAnalysis();

                StudyResponse response = await _studyService.DeleteMoveBranchAsync(
                    new DeleteStudyMoveBranchRequest(
                        _studyId,
                        chapterId,
                        nodeId),
                    CancellationToken.None);

                _study = response;
                _chapter = response.Chapters.First(x => x.Id == chapterId);

                _selectedParentNodeId = parentId;
                _selectedPath = parentPath;
                SelectNavigationBranch(parentPath);

                RestoreSelectedPosition();
                RefreshMoveLines();
                UpdateNavigationButtons();

                if (_isLoaded && !_isPaused)
                    StartAnalysis();
            }
            catch (Exception exception)
            {
                ShowError(exception.Message, "Не удалось удалить вариант");
            }
        }

        private void RestoreSelectedPosition()
        {
            if (_chapter is null)
                return;

            try
            {
                StudyBoard.Board = CreateBoard(
                    _chapter.InitialPosition,
                    _selectedPath);
            }
            catch
            {
                _selectedParentNodeId = null;
                _selectedPath = [];
                ClearNavigationBranch();
                StudyBoard.Board = CreateBoard(_chapter.InitialPosition);
            }

            RefreshMoveLines();
            ResetAnalysisDisplay();
            UpdateNavigationButtons();
        }

        private void AnalyzeButton_Click(object sender, RoutedEventArgs e)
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
            StudyBoard.ClearAnalysisArrows();

            EngineStatusText.Text = "ПАУЗА";
            EvaluationDescription.Text = "Анализ остановлен";
            AnalyzeButton.Content = "Продолжить";
        }

        private void StartAnalysis()
        {
            if (!_isLoaded || _isPaused || _chapter is null)
                return;

            StopAnalysis();
            StudyBoard.ClearAnalysisArrows();
            ResetAnalysisDisplay();

            AnalysisErrorText.Visibility = Visibility.Collapsed;

            EngineStatusText.Text = "АНАЛИЗ";
            EvaluationDescription.Text = "Stockfish анализирует позицию";
            AnalyzeButton.Content = "Пауза";

            CancellationTokenSource cancellation = new();
            Task? previousTask = _analysisTask;

            _analysisCancellation = cancellation;
            _analysisTask = RunAnalysisAsync(cancellation, previousTask);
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
            CancellationTokenSource cancellation,
            Task? previousTask)
        {
            CancellationToken token = cancellation.Token;

            try
            {
                if (previousTask is not null)
                {
                    try
                    {
                        await previousTask;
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
                    AnalyzeButton.Content = "Повторить анализ";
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
                    EvaluationDescription.Text = "Не удалось выполнить анализ";
                    AnalysisErrorText.Text = exception.Message;
                    AnalysisErrorText.Visibility = Visibility.Visible;
                    AnalyzeButton.Content = "Повторить анализ";
                });
            }
            finally
            {
                cancellation.Dispose();
            }
        }

        private string GetCurrentFen()
        {
            ChessBoard board = StudyBoard.Board;
            var position = board.Position;

            FenPosition fenPosition = new(
                board.CreateSetup(),
                position.SideToMove,
                ConvertCastlingRights(position.CastlingRights),
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);

            return _fenConverter.ToFen(fenPosition);
        }

        private static string ConvertCastlingRights(ChessCastlingRights rights)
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

            return result.Length == 0
                ? "-"
                : result.ToString();
        }

        private void DisplayAnalysis(ChessAnalysisUpdate update)
        {
            AnalysisDepthText.Text = update.Depth.ToString(
                CultureInfo.InvariantCulture);

            IReadOnlyList<ChessAnalysisVariation> variations = update.Variations;

            if (variations.Count == 0)
            {
                StudyBoard.ClearAnalysisArrows();
                return;
            }

            ChessAnalysisVariation bestVariation = variations[0];

            if (bestVariation.MateIn.HasValue)
            {
                EvaluationText.Text = $"#{bestVariation.MateIn.Value}";
                EvaluationDescription.Text = bestVariation.MateIn.Value > 0
                    ? "Мат в пользу белых"
                    : "Мат в пользу чёрных";
            }
            else if (bestVariation.CentipawnScore.HasValue)
            {
                double score = bestVariation.CentipawnScore.Value / 100.0;

                EvaluationText.Text = score.ToString(
                    "+0.00;-0.00;0.00",
                    CultureInfo.InvariantCulture);

                EvaluationDescription.Text = score switch
                {
                    > 1.5 => "Преимущество белых",
                    < -1.5 => "Преимущество чёрных",
                    > 0.3 => "Небольшое преимущество белых",
                    < -0.3 => "Небольшое преимущество чёрных",
                    _ => "Примерное равенство"
                };
            }

            DisplayVariation(Variation1Text, variations, 0);
            DisplayVariation(Variation2Text, variations, 1);
            DisplayVariation(Variation3Text, variations, 2);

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

            StudyBoard.SetAnalysisArrows(arrows);
        }

        private void DisplayVariation(
            TextBlock textBlock,
            IReadOnlyList<ChessAnalysisVariation> variations,
            int index)
        {
            if (index >= variations.Count)
            {
                textBlock.Text = "—";
                return;
            }

            ChessAnalysisVariation variation = variations[index];

            IReadOnlyList<string> uciMoves =
                variation.PrincipalVariation.Count > 0
                    ? variation.PrincipalVariation
                    : [variation.BestMove];

            IReadOnlyList<string> sanMoves =
                StudyBoard.FormatUciVariation(uciMoves);

            string score = variation.MateIn.HasValue
                ? $"#{variation.MateIn.Value}"
                : variation.CentipawnScore.HasValue
                    ? (variation.CentipawnScore.Value / 100.0).ToString(
                        "+0.00;-0.00;0.00",
                        CultureInfo.InvariantCulture)
                    : "—";

            textBlock.Text = $"{score}   {string.Join("  ", sanMoves)}";
        }

        private void MultiPvButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button ||
                !int.TryParse(button.Tag?.ToString(), out int multiPv) ||
                multiPv is < 1 or > 3 ||
                _selectedMultiPv == multiPv)
            {
                return;
            }

            _selectedMultiPv = multiPv;
            UpdateMultiPvButtons();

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
            bool selected = _selectedMultiPv == value;

            button.Background = Brush(selected ? "#2C5D91" : "#1A304D");
            button.BorderBrush = Brush(selected ? "#8CC4FF" : "#42658A");
            button.Foreground = Brush(selected ? "#FFFFFF" : "#C5D8EE");
        }

        private void DepthSlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded || !_isLoaded || _isPaused)
                return;

            StartAnalysis();
        }

        private void ResetAnalysisDisplay()
        {
            EvaluationText.Text = "—";
            EvaluationDescription.Text = "Stockfish анализирует позицию";
            AnalysisDepthText.Text = "—";
            EngineStatusText.Text = "ОЖИДАНИЕ";

            Variation1Text.Text = "—";
            Variation2Text.Text = "—";
            Variation3Text.Text = "—";

            AnalysisErrorText.Text = string.Empty;
            AnalysisErrorText.Visibility = Visibility.Collapsed;

            StudyBoard.ClearAnalysisArrows();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            StopAnalysis();
            _back();
        }

        private static ChessBoard CreateBoard(
            FenPositionResponse position,
            IReadOnlyList<StudyMoveNodeResponse>? path = null)
        {
            var pieces = position.Setup.Pieces.Select(piece =>
                new PieceSetup
                {
                    Type = piece.Type,
                    Color = piece.Color,
                    Position = new BoardPosition(piece.Row, piece.Column),
                    HasMoved = piece.HasMoved
                });

            BoardPosition? enPassantTarget = null;

            if (position.EnPassantRow.HasValue &&
                position.EnPassantColumn.HasValue)
            {
                enPassantTarget = new BoardPosition(
                    position.EnPassantRow.Value,
                    position.EnPassantColumn.Value);
            }

            ChessPosition chessPosition = new(
                position.SideToMove,
                position.Setup.CastlingRights,
                enPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);

            ChessBoard board = new(
                new ChessBoardSetup(pieces),
                chessPosition);

            if (path is null)
                return board;

            foreach (StudyMoveNodeResponse node in path)
            {
                StudyMoveResponse move = node.Move;

                Move? legalMove = board.GetLegalMoves().FirstOrDefault(candidate =>
                    candidate.From.Row == move.FromRow &&
                    candidate.From.Column == move.FromColumn &&
                    candidate.To.Row == move.ToRow &&
                    candidate.To.Column == move.ToColumn &&
                    candidate.Type == move.Type &&
                    candidate.Promotion == move.Promotion);

                if (legalMove is null)
                {
                    throw new InvalidOperationException(
                        $"Не удалось восстановить ход {move.Notation}.");
                }

                board.MakeMove(legalMove);
            }

            return board;
        }

        private static StudyMoveNodeResponse? FindNewMove(
            IReadOnlyList<StudyMoveNodeResponse> roots,
            int? parentNodeId,
            Move move)
        {
            IReadOnlyList<StudyMoveNodeResponse> candidates = roots;

            if (parentNodeId.HasValue)
            {
                StudyMoveNodeResponse? parent = FindNode(
                    roots,
                    parentNodeId.Value);

                if (parent is null)
                    return null;

                candidates = parent.NextMoves;
            }

            return candidates.FirstOrDefault(node =>
                node.Move.FromRow == move.From.Row &&
                node.Move.FromColumn == move.From.Column &&
                node.Move.ToRow == move.To.Row &&
                node.Move.ToColumn == move.To.Column &&
                node.Move.Type == move.Type &&
                node.Move.Promotion == move.Promotion);
        }

        private static StudyMoveNodeResponse? FindNode(
            IReadOnlyList<StudyMoveNodeResponse> nodes,
            int id)
        {
            foreach (StudyMoveNodeResponse node in nodes)
            {
                if (node.Id == id)
                    return node;

                StudyMoveNodeResponse? result = FindNode(
                    node.NextMoves,
                    id);

                if (result is not null)
                    return result;
            }

            return null;
        }

        private static StudyMoveTreeItem? FindTreeItem(
            IReadOnlyList<StudyMoveNodeResponse> roots,
            int id)
        {
            return FindTreeItemRecursive(roots, [], id);
        }

        private static StudyMoveTreeItem? FindTreeItemRecursive(
            IReadOnlyList<StudyMoveNodeResponse> nodes,
            IReadOnlyList<StudyMoveNodeResponse> parentPath,
            int id)
        {
            foreach (StudyMoveNodeResponse node in nodes)
            {
                IReadOnlyList<StudyMoveNodeResponse> path =
                    parentPath.Append(node).ToArray();

                if (node.Id == id)
                    return new StudyMoveTreeItem(node, path);

                StudyMoveTreeItem? result = FindTreeItemRecursive(
                    node.NextMoves,
                    path,
                    id);

                if (result is not null)
                    return result;
            }

            return null;
        }

        private static string? NormalizeText(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        private static SolidColorBrush Brush(string color)
        {
            return new SolidColorBrush(
                (System.Windows.Media.Color)ColorConverter.ConvertFromString(color));
        }

        private void ShowInformation(string message)
        {
            MessageDialogWindow window = new(
                "Редактор студии",
                message,
                "Понятно")
            {
                Owner = Window.GetWindow(this)
            };

            window.ShowDialog();
        }

        private void ShowError(string message, string title)
        {
            MessageDialogWindow window = new(
                title,
                message,
                "Закрыть",
                true)
            {
                Owner = Window.GetWindow(this)
            };

            window.ShowDialog();
        }
    }

    public sealed class StudyMoveTreeItem
    {
        public StudyMoveNodeResponse Node { get; }

        public IReadOnlyList<StudyMoveNodeResponse> Path { get; }

        public StudyMoveTreeItem(
            StudyMoveNodeResponse node,
            IReadOnlyList<StudyMoveNodeResponse> path)
        {
            Node = node;
            Path = path;
        }
    }
}