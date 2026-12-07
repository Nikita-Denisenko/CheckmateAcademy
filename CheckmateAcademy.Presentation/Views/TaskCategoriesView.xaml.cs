
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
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
