
using System;
using System.Windows;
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
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Loaded -= MainWindow_Loaded;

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
