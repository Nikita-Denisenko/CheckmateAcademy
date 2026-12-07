
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Requests.Dashboard;
using CheckmateAcademy.Application.DTOs.Responses.Dashboard;
using CheckmateAcademy.Application.Interfaces.Services;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class HomeView : UserControl, INotifyPropertyChanged
    {
        private readonly IDashboardService _dashboardService;
        private readonly ICurrentUserService _currentUserService;
        private readonly Dictionary<TextBlock, double> _originalFontSizes = new();

        private DashboardResponse? _dashboard;
        private bool _isLoading;
        private bool _hasLoaded;
        private bool _isLayoutInitialized;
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
            SizeChanged += OnSizeChanged;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyResponsiveLayout();

            if (_hasLoaded)
                return;

            _hasLoaded = true;
            await LoadDashboardAsync();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyResponsiveLayout();
        }

        private void ApplyResponsiveLayout()
        {
            if (!IsLoaded ||
                ActualWidth <= 0 ||
                ActualHeight <= 0 ||
                PageContentGrid == null)
            {
                return;
            }

            if (!_isLayoutInitialized)
            {
                CaptureOriginalFontSizes(PageContentGrid);
                _isLayoutInitialized = true;
            }

            var width = ActualWidth;
            var height = ActualHeight;

            var isFullLayout = width >= 1300 && height >= 760;
            var isCompactLayout = !isFullLayout &&
                                  width >= 1000 &&
                                  height >= 620;

            var scale = Math.Min(
                width / 1300,
                height / 760);

            scale = Math.Clamp(scale, 0.76, 1.0);

            HeaderRow.Height = new GridLength(
                isFullLayout ? 54 : isCompactLayout ? 46 : 40);

            HeroRow.Height = new GridLength(
                isFullLayout ? 194 : isCompactLayout ? 166 : 145);

            QuickAccessRow.Height = new GridLength(
                isFullLayout ? 180 : isCompactLayout ? 154 : 135);

            PageContentGrid.Margin = isFullLayout
                ? new Thickness(27, 16, 27, 16)
                : isCompactLayout
                    ? new Thickness(18, 10, 18, 10)
                    : new Thickness(12, 7, 12, 7);

            HeroContentGrid.Margin = isFullLayout
                ? new Thickness(30, 18, 24, 18)
                : isCompactLayout
                    ? new Thickness(18, 11, 16, 11)
                    : new Thickness(12, 7, 10, 7);

            if (HeroContentGrid.ColumnDefinitions.Count >= 3)
            {
                HeroContentGrid.ColumnDefinitions[2].Width =
                    new GridLength(
                        isFullLayout ? 170 : isCompactLayout ? 145 : 125);
            }

            QuickActionsGrid.Margin = isFullLayout
                ? new Thickness(0, 9, 0, 0)
                : isCompactLayout
                    ? new Thickness(0, 6, 0, 0)
                    : new Thickness(0, 4, 0, 0);

            PageContentGrid.LayoutTransform = Transform.Identity;

            ApplyFontScale(scale);

            ApplyQuickActionLayout(
                isFullLayout,
                isCompactLayout);

            InvalidateMeasure();
            InvalidateArrange();
        }

        private void CaptureOriginalFontSizes(DependencyObject parent)
        {
            var childCount = VisualTreeHelper.GetChildrenCount(parent);

            for (var i = 0; i < childCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is TextBlock textBlock &&
                    !_originalFontSizes.ContainsKey(textBlock))
                {
                    _originalFontSizes.Add(
                        textBlock,
                        textBlock.FontSize);
                }

                CaptureOriginalFontSizes(child);
            }
        }

        private void ApplyFontScale(double scale)
        {
            foreach (var item in _originalFontSizes)
            {
                if (item.Key.IsLoaded)
                    item.Key.FontSize = item.Value * scale;
            }
        }

        private void ApplyQuickActionLayout(
            bool isFullLayout,
            bool isCompactLayout)
        {
            var padding = isFullLayout
                ? new Thickness(10)
                : isCompactLayout
                    ? new Thickness(7)
                    : new Thickness(5);

            var margin = isFullLayout
                ? new Thickness(6, 0, 6, 0)
                : isCompactLayout
                    ? new Thickness(4, 0, 4, 0)
                    : new Thickness(3, 0, 3, 0);

            foreach (var child in QuickActionsGrid.Children)
            {
                if (child is Button button)
                {
                    button.Padding = padding;
                    button.Margin = margin;
                }
            }
        }

        private async void RetryButton_Click(
            object sender,
            RoutedEventArgs e)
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
                    throw new InvalidOperationException(
                        "Пользователь не авторизован.");

                Dashboard = await _dashboardService.GetDashboardAsync(
                    new GetDashboardRequest(userId.Value),
                    CancellationToken.None);
            }
            catch
            {
                ErrorMessage =
                    "Не удалось загрузить данные главной страницы. Попробуй ещё раз.";
            }
            finally
            {
                IsLoading = false;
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
