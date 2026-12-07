
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Requests.ChessTasks;
using CheckmateAcademy.Application.DTOs.Responses.ChessTasks;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class ChessTaskView : UserControl
    {
        private readonly IChessTaskService _taskService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IFenConverter _fenConverter;
        private readonly ISanConverter _sanConverter;

        private readonly int? _categoryId;

        private ChessTaskResponse? _currentTask;
        private ChessBoard? _boardBeforeMove;

        private bool _isProcessing;

        public ChessTaskView(
            IChessTaskService taskService,
            ICurrentUserService currentUserService,
            IFenConverter fenConverter,
            ISanConverter sanConverter,
            int? categoryId)
        {
            InitializeComponent();

            _taskService = taskService;
            _currentUserService = currentUserService;
            _fenConverter = fenConverter;
            _sanConverter = sanConverter;
            _categoryId = categoryId;

            TaskBoard.MoveMade += TaskBoard_MoveMade;

            Loaded += ChessTaskView_Loaded;
        }

        private async void ChessTaskView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            Loaded -= ChessTaskView_Loaded;

            await LoadNextTaskAsync();
        }

        private async Task LoadNextTaskAsync()
        {
            if (_isProcessing)
                return;

            _isProcessing = true;
            SetLoadingState(true);

            try
            {
                var userId = _currentUserService.UserId;

                if (!userId.HasValue)
                    throw new InvalidOperationException(
                        "Пользователь не авторизован.");

                var task = await _taskService.GetNextChessTaskAsync(
                    new GetNextChessTaskRequest
                    {
                        UserId = userId.Value,
                        CategoryId = _categoryId
                    },
                    CancellationToken.None);

                if (task is null)
                {
                    ShowAllTasksCompleted();
                    return;
                }

                DisplayTask(task);
            }
            catch (Exception)
            {
                ShowMessage(
                    "Не удалось загрузить задачу.",
                    "#EF4444");
            }
            finally
            {
                _isProcessing = false;
                SetLoadingState(false);
            }
        }

        private void DisplayTask(ChessTaskResponse task)
        {
            _currentTask = task;

            TaskTitleText.Text = task.Title;
            TaskDescriptionText.Text = task.Description;
            CategoryName.Text = task.CategoryName;

            InstructionText.Text = "Найди лучший ход";

            var board = CreateBoardFromFen(task.Fen);

            TaskBoard.Board = board;
            TaskBoard.SetFlipped(board.Position.SideToMove == Domain.Enums.Color.Black);
            _boardBeforeMove = CloneBoard(board);

            MessageBorder.Visibility = Visibility.Collapsed;
            NextTaskButton.Visibility = Visibility.Collapsed;

            TaskBoard.IsEnabled = true;
        }

        private async void TaskBoard_MoveMade(
            object? sender,
            MoveMadeEventArgs e)
        {
            if (_isProcessing ||
                _currentTask is null ||
                _boardBeforeMove is null)
            {
                return;
            }

            _isProcessing = true;
            TaskBoard.IsEnabled = false;

            try
            {
                var san = _sanConverter.ToSan(
                    e.Move,
                    _boardBeforeMove);

                var userId = _currentUserService.UserId;

                if (!userId.HasValue)
                    throw new InvalidOperationException(
                        "Пользователь не авторизован.");

                var response = await _taskService.SolveChessTaskAsync(
                    new SolveChessTaskRequest
                    {
                        UserId = userId.Value,
                        TaskId = _currentTask.Id,
                        Move = san
                    },
                    CancellationToken.None);

                var updatedBoard = CreateBoardFromFen(response.Fen);

                TaskBoard.Board = updatedBoard;
                _boardBeforeMove = CloneBoard(updatedBoard);

                ShowMessage(
                    response.Message,
                    response.IsCorrect ? "#4ADE80" : "#F87171");

                if (response.IsCompleted)
                {
                    TaskBoard.IsEnabled = false;
                    NextTaskButton.Visibility = Visibility.Visible;
                }
                else
                {
                    TaskBoard.IsEnabled = true;
                }
            }
            catch (Exception)
            {
                TaskBoard.Board = CloneBoard(_boardBeforeMove);

                ShowMessage(
                    "Не удалось обработать ход.",
                    "#F87171");

                TaskBoard.IsEnabled = true;
            }
            finally
            {
                _isProcessing = false;
            }
        }

        private async void NextTaskButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            await LoadNextTaskAsync();
        }

        private ChessBoard CreateBoardFromFen(string fen)
        {
            var position = _fenConverter.FromFen(fen);

            var castlingRights = default(CastlingRights);

            if (position.CastlingAvailability.Contains('K'))
                castlingRights |= CastlingRights.WhiteKingSide;

            if (position.CastlingAvailability.Contains('Q'))
                castlingRights |= CastlingRights.WhiteQueenSide;

            if (position.CastlingAvailability.Contains('k'))
                castlingRights |= CastlingRights.BlackKingSide;

            if (position.CastlingAvailability.Contains('q'))
                castlingRights |= CastlingRights.BlackQueenSide;

            var chessPosition = new ChessPosition(
                position.SideToMove,
                castlingRights,
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);

            return new ChessBoard(
                position.Setup,
                chessPosition);
        }

        private static ChessBoard CloneBoard(ChessBoard board)
        {
            return new ChessBoard(
                board.CreateSetup(),
                board.Position);
        }

        private void ShowMessage(string message, string color)
        {
            MessageText.Text = message;
            MessageText.Foreground = new SolidColorBrush(
                (System.Windows.Media.Color)ColorConverter.ConvertFromString(color));

            MessageBorder.Visibility = Visibility.Visible;
        }

        private void ShowAllTasksCompleted()
        {
            _currentTask = null;
            _boardBeforeMove = null;

            TaskBoard.IsEnabled = false;

            TaskTitleText.Text = "Отличная работа!";
            TaskDescriptionText.Text =
                "Ты решил все доступные задачи в этой категории. " +
                "Возвращайся позже — новые задачи обязательно появятся.";

            CategoryName.Text = "Все задачи решены";
            InstructionText.Text = "На сегодня всё!";

            MessageBorder.Visibility = Visibility.Collapsed;
            NextTaskButton.Visibility = Visibility.Collapsed;
        }

        private void SetLoadingState(bool isLoading)
        {
            LoadingText.Visibility = isLoading
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }
}
