
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheckmateAcademy.Application.DTOs.Requests.Profile;
using CheckmateAcademy.Application.DTOs.Responses.Profile;
using CheckmateAcademy.Application.Interfaces.Services;
using Microsoft.Win32;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class ProfileView : UserControl
    {
        private readonly IUserService _userService;
        private readonly ICurrentUserService _currentUserService;
        private readonly Dictionary<FrameworkElement, double> _originalFontSizes = new();

        private UserProfileResponse? _profile;
        private string? _pendingAvatarPath;
        private bool _removeAvatar;
        private bool _isLoaded;
        private bool _fontSizesCaptured;

        public event Action<ImageSource?>? AvatarChanged;

        public ImageSource? AvatarSource => ProfileAvatarImage.Source;

        public ProfileView(
            IUserService userService,
            ICurrentUserService currentUserService)
        {
            InitializeComponent();

            _userService = userService;
            _currentUserService = currentUserService;
        }

        private async void ProfileView_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateResponsiveLayout();

            if (_isLoaded)
                return;

            if (_currentUserService.UserId is not int userId)
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;

                MessageBox.Show(
                    "Не удалось определить текущего пользователя.",
                    "Профиль",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            _isLoaded = true;
            LoadingOverlay.Visibility = Visibility.Visible;

            try
            {
                _profile = await _userService.GetUserProfileAsync(
                    new GetUserProfileRequest(userId),
                    CancellationToken.None);

                DisplayProfile(_profile);
                SetEditing(false);

                LoadingOverlay.Visibility = Visibility.Collapsed;
            }
            catch (Exception exception)
            {
                _isLoaded = false;
                LoadingOverlay.Visibility = Visibility.Collapsed;

                MessageBox.Show(
                    $"Не удалось загрузить профиль.\n{exception.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ProfileView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateResponsiveLayout();
        }

        private void UpdateResponsiveLayout()
        {
            if (PageRoot is null || ActualWidth <= 0 || ActualHeight <= 0)
                return;

            var layoutGrid = PageRoot.Children
                .OfType<Grid>()
                .FirstOrDefault(grid => !ReferenceEquals(grid, LoadingOverlay));

            if (layoutGrid is null || layoutGrid.RowDefinitions.Count < 3)
                return;

            var width = ActualWidth;
            var height = ActualHeight;

            var isCompact = width < 1100;
            var isSmall = width < 900;
            var isVerySmall = width < 760;
            var isShort = height < 760;

            var outerMargin = isVerySmall ? 10 : isSmall ? 14 : isCompact ? 20 : 27;
            var verticalMargin = isShort ? 9 : 16;

            layoutGrid.Margin = new Thickness(
                outerMargin,
                verticalMargin,
                outerMargin,
                isShort ? 10 : 17);

            layoutGrid.RowDefinitions[0].Height = new GridLength(
                isShort
                    ? isVerySmall ? 108 : 120
                    : 150);

            layoutGrid.RowDefinitions[1].Height = new GridLength(
                isShort
                    ? isVerySmall ? 76 : 84
                    : 104);

            var headerBorder = layoutGrid.Children
                .OfType<Border>()
                .FirstOrDefault(border => Grid.GetRow(border) == 0);

            var statsBorder = layoutGrid.Children
                .OfType<Border>()
                .FirstOrDefault(border => Grid.GetRow(border) == 1);

            var contentGrid = layoutGrid.Children
                .OfType<Grid>()
                .FirstOrDefault(grid => Grid.GetRow(grid) == 2);

            if (headerBorder?.Child is Grid headerGrid)
            {
                headerGrid.Margin = isCompact
                    ? new Thickness(18, 12, 17, 12)
                    : new Thickness(25, 18, 24, 18);

                if (headerGrid.ColumnDefinitions.Count >= 3)
                {
                    headerGrid.ColumnDefinitions[0].Width = new GridLength(
                        isVerySmall ? 78 : isSmall ? 88 : isCompact ? 100 : 112);
                }

                var avatarGrid = AvatarPlaceholder.Parent as Grid;
                var avatarBorder = avatarGrid?.Parent as Border;

                if (avatarBorder is not null)
                {
                    var avatarSize = isVerySmall ? 66 : isSmall ? 76 : isCompact ? 86 : 96;

                    avatarBorder.Width = avatarSize;
                    avatarBorder.Height = avatarSize;
                }
            }

            if (statsBorder is not null)
            {
                statsBorder.Padding = isCompact
                    ? new Thickness(5)
                    : new Thickness(8);
            }

            if (contentGrid is not null)
            {
                contentGrid.Margin = new Thickness(0, isShort ? 9 : 14, 0, 0);

                var leftGrid = contentGrid.Children
                    .OfType<Grid>()
                    .FirstOrDefault(grid => Grid.GetColumn(grid) == 0);

                var rightGrid = contentGrid.Children
                    .OfType<Grid>()
                    .FirstOrDefault(grid => Grid.GetColumn(grid) == 1);

                var columnGap = isVerySmall ? 5 : isSmall ? 6 : 9;

                if (leftGrid is not null)
                {
                    leftGrid.Margin = new Thickness(0, 0, columnGap, 0);
                }

                if (rightGrid is not null)
                {
                    rightGrid.Margin = new Thickness(columnGap, 0, 0, 0);
                }

                var tilePadding = isVerySmall
                    ? new Thickness(12)
                    : isSmall
                        ? new Thickness(14)
                        : isCompact
                            ? new Thickness(17)
                            : new Thickness(21);

                foreach (var border in FindVisualChildren<Border>(contentGrid))
                {
                    if (ReferenceEquals(border.Style, Resources["ProfileTile"]))
                        border.Padding = tilePadding;
                }
            }

            ApplyResponsiveFontSizes(
                isVerySmall ? 0.82 :
                isSmall ? 0.88 :
                isCompact ? 0.94 : 1.0);

            var buttonPadding = isVerySmall
                ? new Thickness(11, 8, 11, 8)
                : isSmall
                    ? new Thickness(13, 9, 13, 9)
                    : isCompact
                        ? new Thickness(16, 10, 16, 10)
                        : new Thickness(19, 12, 19, 12);

            EditButton.Padding = buttonPadding;
            SaveButton.Padding = buttonPadding;
            CancelButton.Padding = buttonPadding;
        }

        private void ApplyResponsiveFontSizes(double scale)
        {
            if (!_fontSizesCaptured)
            {
                foreach (var element in FindVisualChildren<FrameworkElement>(PageRoot))
                {
                    if (element is TextBlock || element is Control)
                    {
                        _originalFontSizes[element] = element switch
                        {
                            TextBlock textBlock => textBlock.FontSize,
                            Control control => control.FontSize,
                            _ => 14
                        };
                    }
                }

                _fontSizesCaptured = true;
            }

            foreach (var pair in _originalFontSizes)
            {
                pair.Key.SetValue(
                    Control.FontSizeProperty,
                    pair.Value * scale);
            }
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent)
            where T : DependencyObject
        {
            var count = VisualTreeHelper.GetChildrenCount(parent);

            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T result)
                    yield return result;

                foreach (var descendant in FindVisualChildren<T>(child))
                    yield return descendant;
            }
        }

        private void DisplayProfile(UserProfileResponse profile)
        {
            var fullName = $"{profile.Name} {profile.Surname}".Trim();

            FullNameText.Text = string.IsNullOrWhiteSpace(fullName)
                ? "Игрок академии"
                : fullName;

            BirthDateSummaryText.Text =
                $"Дата рождения · {profile.BirthDate:dd.MM.yyyy}";

            NameDisplayText.Text = profile.Name;
            SurnameDisplayText.Text = profile.Surname;
            BirthDateDisplayText.Text = profile.BirthDate.ToString("dd.MM.yyyy");

            AboutInfoDisplayText.Text = string.IsNullOrWhiteSpace(profile.AboutInfo)
                ? "Информация пока не добавлена"
                : profile.AboutInfo;

            NameTextBox.Text = profile.Name;
            SurnameTextBox.Text = profile.Surname;
            BirthDateTextBox.Text = profile.BirthDate.ToString("dd.MM.yyyy");
            AboutInfoTextBox.Text = profile.AboutInfo ?? string.Empty;

            PointsText.Text = profile.TotalPoints.ToString("N0");
            TasksText.Text = profile.SolvedTasksCount.ToString("N0");
            FollowersText.Text = profile.FollowersCount.ToString("N0");
            GamesText.Text = profile.GamesQuantity.ToString("N0");
            StudiesText.Text = profile.StudiesQuantity.ToString("N0");

            FideRatingDisplayText.Text = profile.FideRating?.ToString() ?? "—";
            RusRatingDisplayText.Text = profile.RusRating?.ToString() ?? "—";

            FideRatingTextBox.Text = profile.FideRating?.ToString() ?? string.Empty;
            RusRatingTextBox.Text = profile.RusRating?.ToString() ?? string.Empty;

            SetAvatar(profile.AvatarUrl);
        }

        private void SetAvatar(string? avatarPath)
        {
            ProfileAvatarImage.Source = null;
            ProfileAvatarImage.Visibility = Visibility.Collapsed;
            AvatarPlaceholder.Visibility = Visibility.Visible;

            AvatarChanged?.Invoke(null);

            if (string.IsNullOrWhiteSpace(avatarPath))
            {
                UpdateAvatarRemoveButton();
                return;
            }

            try
            {
                Uri? avatarUri = null;

                if (Uri.TryCreate(avatarPath, UriKind.Absolute, out var absoluteUri) &&
                    (absoluteUri.IsFile ||
                     absoluteUri.Scheme == Uri.UriSchemeHttp ||
                     absoluteUri.Scheme == Uri.UriSchemeHttps))
                {
                    avatarUri = absoluteUri;
                }
                else if (File.Exists(avatarPath))
                {
                    avatarUri = new Uri(Path.GetFullPath(avatarPath), UriKind.Absolute);
                }

                if (avatarUri is null)
                {
                    UpdateAvatarRemoveButton();
                    return;
                }

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = avatarUri;
                bitmap.EndInit();
                bitmap.Freeze();

                ProfileAvatarImage.Source = bitmap;
                ProfileAvatarImage.Visibility = Visibility.Visible;
                AvatarPlaceholder.Visibility = Visibility.Collapsed;

                AvatarChanged?.Invoke(bitmap);
            }
            catch
            {
                ProfileAvatarImage.Source = null;
                ProfileAvatarImage.Visibility = Visibility.Collapsed;
                AvatarPlaceholder.Visibility = Visibility.Visible;

                AvatarChanged?.Invoke(null);
            }

            UpdateAvatarRemoveButton();
        }

        private void UpdateAvatarRemoveButton()
        {
            if (AvatarRemoveButton is null)
                return;

            AvatarRemoveButton.Visibility =
                ProfileEditPanel.Visibility == Visibility.Visible &&
                ProfileAvatarImage.Source is not null
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (_profile is null)
                return;

            DisplayProfile(_profile);
            SetEditing(true);

            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    NameTextBox.Focus();
                    NameTextBox.SelectAll();
                }),
                System.Windows.Threading.DispatcherPriority.Input);
        }

        private void AvatarChangeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_profile is null)
                return;

            var dialog = new OpenFileDialog
            {
                Title = "Выбрать фотографию профиля",
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var avatarDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CheckmateAcademy",
                    "Avatars");

                Directory.CreateDirectory(avatarDirectory);

                var extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
                var newAvatarPath = Path.Combine(
                    avatarDirectory,
                    $"{Guid.NewGuid():N}{extension}");

                File.Copy(dialog.FileName, newAvatarPath, false);

                DeletePendingAvatar();

                _pendingAvatarPath = newAvatarPath;
                _removeAvatar = false;

                SetAvatar(_pendingAvatarPath);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Не удалось загрузить фотографию.\n{exception.Message}",
                    "Ошибка загрузки",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void AvatarRemoveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_profile is null || ProfileAvatarImage.Source is null)
                return;

            DeletePendingAvatar();

            _removeAvatar = true;

            SetAvatar(null);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (_profile is null)
                return;

            DeletePendingAvatar();
            _removeAvatar = false;

            DisplayProfile(_profile);
            SetEditing(false);
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_profile is null)
                return;

            if (string.IsNullOrWhiteSpace(NameTextBox.Text) ||
                string.IsNullOrWhiteSpace(SurnameTextBox.Text))
            {
                ShowValidationError("Имя и фамилия обязательны для заполнения.");
                return;
            }

            if (!DateTime.TryParseExact(
                    BirthDateTextBox.Text,
                    "dd.MM.yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var birthDate) ||
                birthDate > DateTime.Now)
            {
                ShowValidationError(
                    "Укажи корректную дату рождения в формате ДД.ММ.ГГГГ.");

                return;
            }

            if (!TryParseRating(FideRatingTextBox.Text, out var fideRating))
            {
                ShowValidationError("Укажи корректный рейтинг FIDE.");
                return;
            }

            if (!TryParseRating(RusRatingTextBox.Text, out var rusRating))
            {
                ShowValidationError("Укажи корректный рейтинг РШФ.");
                return;
            }

            var previousAvatarPath = _profile.AvatarUrl;
            var avatarPath = _removeAvatar
                ? null
                : _pendingAvatarPath ?? _profile.AvatarUrl;

            try
            {
                SetButtonsEnabled(false);

                var request = new UpdateUserProfileRequest(
                    _profile.Id,
                    NameTextBox.Text.Trim(),
                    SurnameTextBox.Text.Trim(),
                    birthDate,
                    NormalizeOptionalValue(AboutInfoTextBox.Text),
                    avatarPath,
                    fideRating,
                    rusRating);

                _profile = await _userService.UpdateUserProfileAsync(
                    request,
                    CancellationToken.None);

                if (_removeAvatar ||
                    (!string.IsNullOrWhiteSpace(_pendingAvatarPath) &&
                     !string.Equals(
                         previousAvatarPath,
                         _pendingAvatarPath,
                         StringComparison.OrdinalIgnoreCase)))
                {
                    DeleteStoredAvatar(previousAvatarPath);
                }

                _pendingAvatarPath = null;
                _removeAvatar = false;

                DisplayProfile(_profile);
                SetEditing(false);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Не удалось сохранить изменения.\n{exception.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                SetButtonsEnabled(true);
            }
        }

        private void SetEditing(bool editing)
        {
            ProfileDisplayPanel.Visibility = editing
                ? Visibility.Collapsed
                : Visibility.Visible;

            ProfileEditPanel.Visibility = editing
                ? Visibility.Visible
                : Visibility.Collapsed;

            RatingDisplayPanel.Visibility = editing
                ? Visibility.Collapsed
                : Visibility.Visible;

            RatingEditPanel.Visibility = editing
                ? Visibility.Visible
                : Visibility.Collapsed;

            EditButton.Visibility = editing
                ? Visibility.Collapsed
                : Visibility.Visible;

            SaveButton.Visibility = editing
                ? Visibility.Visible
                : Visibility.Collapsed;

            CancelButton.Visibility = editing
                ? Visibility.Visible
                : Visibility.Collapsed;

            AvatarChangeButton.Visibility = editing
                ? Visibility.Visible
                : Visibility.Collapsed;

            UpdateAvatarRemoveButton();
        }

        private void SetButtonsEnabled(bool enabled)
        {
            SaveButton.IsEnabled = enabled;
            CancelButton.IsEnabled = enabled;
            EditButton.IsEnabled = enabled;
            AvatarChangeButton.IsEnabled = enabled;
            AvatarRemoveButton.IsEnabled = enabled;
        }

        private void DeletePendingAvatar()
        {
            if (string.IsNullOrWhiteSpace(_pendingAvatarPath))
                return;

            try
            {
                if (File.Exists(_pendingAvatarPath))
                    File.Delete(_pendingAvatarPath);
            }
            catch
            {
            }

            _pendingAvatarPath = null;
        }

        private static void DeleteStoredAvatar(string? avatarPath)
        {
            if (string.IsNullOrWhiteSpace(avatarPath))
                return;

            try
            {
                string? localPath = null;

                if (Uri.TryCreate(avatarPath, UriKind.Absolute, out var uri))
                {
                    if (uri.IsFile)
                        localPath = uri.LocalPath;
                }
                else if (Path.IsPathRooted(avatarPath))
                {
                    localPath = avatarPath;
                }

                if (string.IsNullOrWhiteSpace(localPath))
                    return;

                var avatarDirectory = Path.GetFullPath(
                    Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "CheckmateAcademy",
                        "Avatars"));

                var fullPath = Path.GetFullPath(localPath);
                var directoryPrefix = avatarDirectory.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

                if (!fullPath.StartsWith(
                        directoryPrefix,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (File.Exists(fullPath))
                    File.Delete(fullPath);
            }
            catch
            {
            }
        }

        private static bool TryParseRating(string value, out int? rating)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim() == "—")
            {
                rating = null;
                return true;
            }

            if (int.TryParse(value, out var parsed) && parsed >= 0)
            {
                rating = parsed;
                return true;
            }

            rating = null;
            return false;
        }

        private static string? NormalizeOptionalValue(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        private static void ShowValidationError(string message)
        {
            MessageBox.Show(
                message,
                "Проверка данных",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
