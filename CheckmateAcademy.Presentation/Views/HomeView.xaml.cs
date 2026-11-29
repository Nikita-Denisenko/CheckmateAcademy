
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using CheckmateAcademy.Application.DTOs.Requests.Dashboard;
using CheckmateAcademy.Application.DTOs.Responses.Dashboard;
using CheckmateAcademy.Application.Interfaces.Services;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class HomeView : UserControl, INotifyPropertyChanged
    {
        private readonly IDashboardService _dashboardService;
        private readonly ICurrentUserService _currentUserService;

        private DashboardResponse? _dashboard;
        private bool _isLoading;
        private bool _hasLoaded;
        private string? _errorMessage;

        public event PropertyChangedEventHandler? PropertyChanged;

        public DashboardResponse? Dashboard
        {
            get => _dashboard;
            private set
            {
                _dashboard = value;
                OnPropertyChanged();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        public string? ErrorMessage
        {
            get => _errorMessage;
            private set
            {
                _errorMessage = value;
                OnPropertyChanged();
            }
        }

        public HomeView(
            IDashboardService dashboardService,
            ICurrentUserService currentUserService)
        {
            InitializeComponent();

            _dashboardService = dashboardService;
            _currentUserService = currentUserService;

            DataContext = this;
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_hasLoaded)
                return;

            _hasLoaded = true;
            await LoadDashboardAsync();
        }

        private async void RetryButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadDashboardAsync();
        }

        private async Task LoadDashboardAsync()
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;

                var userId = _currentUserService.UserId;

                if (!userId.HasValue)
                    throw new InvalidOperationException("Пользователь не авторизован.");

                Dashboard = await _dashboardService.GetDashboardAsync(
                    new GetDashboardRequest(userId.Value),
                    CancellationToken.None);
            }
            catch
            {
                ErrorMessage = "Не удалось загрузить данные главной страницы. Попробуй ещё раз.";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
