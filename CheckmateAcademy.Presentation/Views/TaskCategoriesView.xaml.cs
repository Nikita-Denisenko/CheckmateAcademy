
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CheckmateAcademy.Application.DTOs.Requests.ChessTaskCategories;
using CheckmateAcademy.Application.Interfaces.Services;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class TaskCategoriesView : UserControl, INotifyPropertyChanged
    {
        private readonly IChessTaskCategoryService _categoryService;
        private CategoryCardViewModel? _selectedCategory;

        public ObservableCollection<CategoryCardViewModel> Categories { get; } = [];

        public event PropertyChangedEventHandler? PropertyChanged;

        public event Action<int?>? CategorySelected;

        public TaskCategoriesView(IChessTaskCategoryService categoryService)
        {
            InitializeComponent();

            _categoryService = categoryService;
            DataContext = this;

            Loaded += TaskCategoriesView_Loaded;
            SizeChanged += TaskCategoriesView_SizeChanged;
        }

        private async void TaskCategoriesView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            Loaded -= TaskCategoriesView_Loaded;

            try
            {
                var response = await _categoryService.GetCategoriesAsync(
                    new GetChessTaskCategoriesRequest(),
                    CancellationToken.None);

                Categories.Clear();

                Categories.Add(new CategoryCardViewModel
                {
                    Id = null,
                    Name = "Сборная солянка",
                    Description = "Задачи из всех категорий. Проверь свои шахматные навыки!",
                    Count = response.Categories.Sum(category => category.TasksCount),
                    Image = LoadCategoryImage("Assets/Categories/Mix.png"),
                    IsMix = true
                });

                foreach (var category in response.Categories)
                {
                    Categories.Add(new CategoryCardViewModel
                    {
                        Id = category.Id,
                        Name = category.Name,
                        Description = category.Description,
                        Count = category.TasksCount,
                        Image = LoadCategoryImage(category.ImagePath),
                        IsMix = false
                    });
                }

                await Dispatcher.InvokeAsync(
                    UpdateCategoryCardSizes,
                    DispatcherPriority.Loaded);
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "Не удалось загрузить категории задач.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void TaskCategoriesView_SizeChanged(
            object sender,
            SizeChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(
                UpdateCategoryCardSizes,
                DispatcherPriority.Loaded);
        }


        private void UpdateCategoryCardSizes()
        {
            if (!IsLoaded || CategoryCards.ActualWidth <= 0)
                return;

            const double spacing = 18;

            var availableWidth = CategoryCards.ActualWidth;

            int columns;
            double cardWidth;
            double cardHeight;
            double imageWidth;

            if (availableWidth >= 1376)
            {
                columns = 3;
                cardWidth = 440;
                cardHeight = 225;
                imageWidth = 170;
            }
            else if (availableWidth >= 920)
            {
                columns = 2;
                cardWidth = 360;
                cardHeight = 190;
                imageWidth = 140;
            }
            else
            {
                columns = 1;
                cardWidth = Math.Min(300, availableWidth);
                cardWidth = Math.Max(240, cardWidth);
                cardHeight = 170;
                imageWidth = cardWidth * 0.36;
            }

            var maxCardWidth = (availableWidth - spacing * (columns - 1)) / columns;
            cardWidth = Math.Min(cardWidth, maxCardWidth);

            foreach (var button in FindVisualChildren<Button>(CategoryCards))
            {
                if (button.Tag is not CategoryCardViewModel)
                    continue;

                button.Width = cardWidth;
                button.Height = cardHeight;

                var cardGrid = FindVisualChildren<Grid>(button)
                    .FirstOrDefault(grid => grid.ColumnDefinitions.Count == 2);

                if (cardGrid is not null)
                {
                    cardGrid.ColumnDefinitions[0].Width =
                        new GridLength(Math.Min(imageWidth, cardWidth * 0.4));
                }
            }
        }


        private static IEnumerable<T> FindVisualChildren<T>(
            DependencyObject parent)
            where T : DependencyObject
        {
            var childrenCount = VisualTreeHelper.GetChildrenCount(parent);

            for (var i = 0; i < childrenCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T result)
                    yield return result;

                foreach (var descendant in FindVisualChildren<T>(child))
                    yield return descendant;
            }
        }

        private static BitmapImage? LoadCategoryImage(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
                return null;

            try
            {
                var normalizedPath = imagePath
                    .Replace('\\', '/')
                    .TrimStart('/');

                var uri = new Uri(
                    $"pack://application:,,,/{normalizedPath}",
                    UriKind.Absolute);

                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = uri;
                image.EndInit();
                image.Freeze();

                return image;
            }
            catch
            {
                return null;
            }
        }

        private void CategoryCard_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not CategoryCardViewModel category)
            {
                return;
            }

            if (_selectedCategory is not null)
                _selectedCategory.IsSelected = false;

            _selectedCategory = category;
            category.IsSelected = true;

            CategorySelected?.Invoke(category.Id);
        }

        private void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }

    public sealed class CategoryCardViewModel : INotifyPropertyChanged
    {
        private bool _isSelected;

        public int? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Count { get; set; }
        public BitmapImage? Image { get; set; }
        public bool IsMix { get; set; }

        public string CountLabel
        {
            get
            {
                var remainder100 = Count % 100;
                var remainder10 = Count % 10;

                var word = remainder100 is >= 11 and <= 14
                    ? "задач"
                    : remainder10 switch
                    {
                        1 => "задача",
                        >= 2 and <= 4 => "задачи",
                        _ => "задач"
                    };

                return $"{Count} {word}";
            }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
