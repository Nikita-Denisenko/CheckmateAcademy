
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CheckmateAcademy.Presentation.ViewModels;
using CheckmateAcademy.Presentation.Views;

namespace CheckmateAcademy.Presentation
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();

            DataContext = viewModel;
            Loaded += MainWindow_Loaded;
            SizeChanged += MainWindow_SizeChanged;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Loaded -= MainWindow_Loaded;
            ApplyResponsiveLayout();
            UpdateWindowSizeText();

            if (DataContext is not MainViewModel viewModel)
                return;

            try
            {
                var avatar = await viewModel.LoadProfileAvatarAsync();
                SetProfileAvatar(avatar);
            }
            catch
            {
                SetProfileAvatar(null);
            }
        }

        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyResponsiveLayout();
            UpdateWindowSizeText();
        }

        private void UpdateWindowSizeText()
        {
            if (WindowSizeText == null)
                return;

            var source = PresentationSource.FromVisual(this);

            var scaleX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1;
            var scaleY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1;

            var width = (int)Math.Round(ActualWidth * scaleX);
            var height = (int)Math.Round(ActualHeight * scaleY);

            WindowSizeText.Text = $"{width} × {height} px";
        }

        private void ApplyResponsiveLayout()
        {
            if (!IsLoaded || ActualWidth <= 0 || ActualHeight <= 0)
                return;

            var width = ActualWidth;
            var height = ActualHeight;

            var isFullLayout = width >= 1400 && height >= 850;
            var isNarrowLayout = width < 1100;
            var isVeryNarrowLayout = width < 950;

            var isShortLayout = height < 720;
            var isVeryShortLayout = height < 620;
            var isExtremelyShortLayout = height < 540;

            SidebarColumn.Width = new GridLength(
                isFullLayout ? 246 :
                isVeryNarrowLayout ? 165 :
                isNarrowLayout ? 180 : 220);

            SidebarGrid.Margin = isFullLayout
                ? new Thickness(19, 24, 19, 18)
                : isExtremelyShortLayout
                    ? new Thickness(8, 6, 8, 6)
                    : isShortLayout
                        ? new Thickness(9, 8, 9, 8)
                        : isNarrowLayout
                            ? new Thickness(9, 12, 9, 10)
                            : new Thickness(14, 16, 14, 12);

            SidebarSpacerRow.Height = new GridLength(
                isFullLayout ? 35 :
                isExtremelyShortLayout ? 0 :
                isVeryShortLayout ? 2 :
                isShortLayout ? 5 : 16);

            HeaderRow.Height = new GridLength(
                isFullLayout ? 80 :
                isExtremelyShortLayout ? 48 :
                isShortLayout ? 54 : 68);

            HeaderGrid.Margin = isFullLayout
                ? new Thickness(30, 0, 30, 0)
                : isVeryNarrowLayout
                    ? new Thickness(7, 0, 7, 0)
                    : isNarrowLayout
                        ? new Thickness(10, 0, 10, 0)
                        : new Thickness(18, 0, 18, 0);

            ProfileDropdown.Margin = isFullLayout
                ? new Thickness(0, 68, 30, 0)
                : new Thickness(0, 58, isNarrowLayout ? 8 : 18, 0);

            AcademyPromoCard.Visibility = isFullLayout
            ? Visibility.Visible
            : Visibility.Collapsed;

            SidebarFooterCard.Visibility = isFullLayout
                ? Visibility.Visible
                : Visibility.Collapsed;

            SidebarFooterCard.Padding = isShortLayout
                ? new Thickness(5)
                : new Thickness(11);

            var navigationStyle = (Style)FindResource("NavigationButton");

            UpdateNavigationButtons(
                this,
                navigationStyle,
                isFullLayout,
                isNarrowLayout,
                isShortLayout,
                isVeryShortLayout,
                isExtremelyShortLayout);
        }

        private static void UpdateNavigationButtons(
            DependencyObject parent,
            Style navigationStyle,
            bool isFullLayout,
            bool isNarrowLayout,
            bool isShortLayout,
            bool isVeryShortLayout,
            bool isExtremelyShortLayout)
        {
            if (parent is not Visual && parent is not System.Windows.Media.Media3D.Visual3D)
                return;

            var padding = isFullLayout
                ? new Thickness(15, 12, 15, 12)
                : isExtremelyShortLayout
                    ? new Thickness(6, 2, 6, 2)
                    : isVeryShortLayout
                        ? new Thickness(7, 3, 7, 3)
                        : isShortLayout
                            ? new Thickness(8, 4, 8, 4)
                            : isNarrowLayout
                                ? new Thickness(7, 6, 7, 6)
                                : new Thickness(12, 9, 12, 9);

            var margin = isFullLayout
                ? new Thickness(0, 3, 0, 3)
                : isShortLayout
                    ? new Thickness(0)
                    : new Thickness(0, 2, 0, 2);

            var fontSize = isFullLayout
                ? 15
                : isExtremelyShortLayout
                    ? 11
                    : isNarrowLayout
                        ? 12
                        : 14;

            var childCount = VisualTreeHelper.GetChildrenCount(parent);

            for (var i = 0; i < childCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is Button button && button.Style == navigationStyle)
                {
                    button.Padding = padding;
                    button.Margin = margin;
                    button.FontSize = fontSize;
                }

                UpdateNavigationButtons(
                    child,
                    navigationStyle,
                    isFullLayout,
                    isNarrowLayout,
                    isShortLayout,
                    isVeryShortLayout,
                    isExtremelyShortLayout);
            }
        }

        private static void UpdateNavigationButtons(
            DependencyObject parent,
            Style navigationStyle,
            bool isFullLayout,
            bool isNarrowLayout,
            bool isShortLayout,
            bool isVeryShortLayout)
        {
            if (parent is not Visual && parent is not System.Windows.Media.Media3D.Visual3D)
                return;

            var padding = isFullLayout
                ? new Thickness(15, 12, 15, 12)
                : isVeryShortLayout
                    ? new Thickness(8, 3, 8, 3)
                    : isShortLayout
                        ? new Thickness(9, 5, 9, 5)
                        : isNarrowLayout
                            ? new Thickness(9, 7, 9, 7)
                            : new Thickness(12, 9, 12, 9);

            var margin = isFullLayout
                ? new Thickness(0, 3, 0, 3)
                : isVeryShortLayout || isShortLayout
                    ? new Thickness(0)
                    : new Thickness(0, 2, 0, 2);

            var fontSize = isFullLayout
                ? 15
                : isVeryShortLayout
                    ? 12
                    : isNarrowLayout
                        ? 13
                        : 14;

            var childCount = VisualTreeHelper.GetChildrenCount(parent);

            for (var i = 0; i < childCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is Button button && button.Style == navigationStyle)
                {
                    button.Padding = padding;
                    button.Margin = margin;
                    button.FontSize = fontSize;
                }

                UpdateNavigationButtons(
                    child,
                    navigationStyle,
                    isFullLayout,
                    isNarrowLayout,
                    isShortLayout,
                    isVeryShortLayout);
            }
        }

        private void ProfileButton_Checked(object sender, RoutedEventArgs e)
        {
            ProfileDropdown.Visibility = Visibility.Visible;

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new QuadraticEase
                {
                    EasingMode = EasingMode.EaseOut
                }
            };

            var slide = new DoubleAnimation(-7, 0, TimeSpan.FromMilliseconds(170))
            {
                EasingFunction = new CubicEase
                {
                    EasingMode = EasingMode.EaseOut
                }
            };

            ProfileDropdown.BeginAnimation(OpacityProperty, fade);

            if (ProfileDropdown.RenderTransform is TranslateTransform transform)
            {
                transform.BeginAnimation(TranslateTransform.YProperty, slide);
            }
        }

        private void ProfileButton_Unchecked(object sender, RoutedEventArgs e)
        {
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(110))
            {
                EasingFunction = new QuadraticEase
                {
                    EasingMode = EasingMode.EaseIn
                }
            };

            fade.Completed += (_, _) =>
            {
                if (ProfileButton.IsChecked != true)
                {
                    ProfileDropdown.Visibility = Visibility.Collapsed;
                }
            };

            ProfileDropdown.BeginAnimation(OpacityProperty, fade);
        }

        private void ProfileMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel viewModel)
                return;

            if (viewModel.NavigateCommand.CanExecute("Profile"))
            {
                viewModel.NavigateCommand.Execute("Profile");
            }

            if (viewModel.CurrentView is ProfileView profileView)
            {
                profileView.AvatarChanged -= ProfileView_AvatarChanged;
                profileView.AvatarChanged += ProfileView_AvatarChanged;

                SetProfileAvatar(profileView.AvatarSource);
            }

            ProfileButton.IsChecked = false;
        }

        private void ProfileView_AvatarChanged(ImageSource? avatar)
        {
            SetProfileAvatar(avatar);
        }

        private void SetProfileAvatar(ImageSource? avatar)
        {
            ProfileMenuAvatarImage.Source = avatar;

            var hasAvatar = avatar is not null;

            ProfileMenuAvatarImage.Visibility = hasAvatar
                ? Visibility.Visible
                : Visibility.Collapsed;

            ProfileMenuAvatarPlaceholder.Visibility = hasAvatar
                ? Visibility.Collapsed
                : Visibility.Visible;
        }
    }
}
