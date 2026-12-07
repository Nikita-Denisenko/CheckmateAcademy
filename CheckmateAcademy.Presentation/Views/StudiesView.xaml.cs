
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheckmateAcademy.Application.DTOs.Requests.Studies;
using CheckmateAcademy.Application.DTOs.Responses.Studies;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Presentation.Controls.Dialogs;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class StudiesView : UserControl
    {
        private readonly IStudyService _studyService;
        private readonly Action<int> _openStudy;

        private double _lastAppliedWidth = -1;

        public ObservableCollection<StudyListItemResponse> Studies { get; } = [];

        public StudiesView(
            IStudyService studyService,
            Action<int> openStudy)
        {
            _studyService = studyService ?? throw new ArgumentNullException(nameof(studyService));
            _openStudy = openStudy ?? throw new ArgumentNullException(nameof(openStudy));

            InitializeComponent();

            DataContext = this;
            Loaded += StudiesView_Loaded;
        }

        private async void StudiesView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            ApplyResponsiveLayout();

            Loaded -= StudiesView_Loaded;
            await LoadStudiesAsync();
        }

        private void StudiesView_SizeChanged(
            object sender,
            SizeChangedEventArgs e)
        {
            ApplyResponsiveLayout();
        }

        private void ApplyResponsiveLayout()
        {
            double width = ActualWidth;

            if (width <= 0 || Math.Abs(width - _lastAppliedWidth) < 1)
                return;

            _lastAppliedWidth = width;

            if (width < 700)
            {
                RootGrid.Margin = new Thickness(14, 14, 14, 14);

                HeaderGrid.Margin = new Thickness(0, 0, 0, 16);

                HeaderActions.Orientation = Orientation.Horizontal;
                HeaderActions.HorizontalAlignment = HorizontalAlignment.Left;
                HeaderActions.Margin = new Thickness(0, 12, 0, 0);

                Grid.SetRow(HeaderActions, 1);
                Grid.SetColumn(HeaderActions, 0);

                HeaderTitle.FontSize = 19;
                HeaderDescription.FontSize = 11;

                StudyCountBorder.Padding = new Thickness(9, 7, 9, 7);
                StudyCountBorder.Margin = new Thickness(0, 0, 8, 0);

                CreateStudyButton.Padding = new Thickness(11, 9, 11, 9);
            }
            else if (width < 900)
            {
                RootGrid.Margin = new Thickness(18, 18, 18, 18);

                HeaderGrid.Margin = new Thickness(0, 0, 0, 20);

                HeaderActions.Orientation = Orientation.Horizontal;
                HeaderActions.HorizontalAlignment = HorizontalAlignment.Right;
                HeaderActions.Margin = new Thickness(0);

                Grid.SetRow(HeaderActions, 0);
                Grid.SetColumn(HeaderActions, 1);

                HeaderTitle.FontSize = 21;
                HeaderDescription.FontSize = 12;

                StudyCountBorder.Padding = new Thickness(10, 8, 10, 8);
                StudyCountBorder.Margin = new Thickness(0, 0, 9, 0);

                CreateStudyButton.Padding = new Thickness(13, 10, 13, 10);
            }
            else
            {
                RootGrid.Margin = new Thickness(30, 25, 30, 25);

                HeaderGrid.Margin = new Thickness(0, 0, 0, 25);

                HeaderActions.Orientation = Orientation.Horizontal;
                HeaderActions.HorizontalAlignment = HorizontalAlignment.Right;
                HeaderActions.Margin = new Thickness(0);

                Grid.SetRow(HeaderActions, 0);
                Grid.SetColumn(HeaderActions, 1);

                HeaderTitle.FontSize = 23;
                HeaderDescription.FontSize = 13;

                StudyCountBorder.Padding = new Thickness(13, 9, 13, 9);
                StudyCountBorder.Margin = new Thickness(0, 0, 12, 0);

                CreateStudyButton.Padding = new Thickness(17, 12, 17, 12);
            }

            double cardWidth;
            double cardPadding;
            double cardSpacing;
            double titleFontSize;
            double descriptionFontSize;

            if (width < 700)
            {
                cardWidth = 240;
                cardPadding = 13;
                cardSpacing = 10;
                titleFontSize = 15;
                descriptionFontSize = 11;
            }
            else if (width < 900)
            {
                cardWidth = 260;
                cardPadding = 15;
                cardSpacing = 12;
                titleFontSize = 16;
                descriptionFontSize = 11;
            }
            else if (width < 1100)
            {
                cardWidth = 290;
                cardPadding = 16;
                cardSpacing = 14;
                titleFontSize = 16;
                descriptionFontSize = 12;
            }
            else
            {
                cardWidth = 320;
                cardPadding = 18;
                cardSpacing = 17;
                titleFontSize = 17;
                descriptionFontSize = 12;
            }

            foreach (var card in FindVisualChildren<Border>(this))
            {
                if (card.Name != "StudyCard")
                    continue;

                card.Width = cardWidth;
                card.MinHeight = cardWidth switch
                {
                    <= 240 => 315,
                    <= 260 => 330,
                    <= 290 => 350,
                    _ => 370
                };

                card.Padding = new Thickness(cardPadding);
                card.Margin = new Thickness(0, 0, cardSpacing, cardSpacing);

                foreach (var element in FindVisualChildren<FrameworkElement>(card))
                {
                    switch (element.Name)
                    {
                        case "StudyImageFrame" when element is Border imageFrame:
                            imageFrame.Height = (cardWidth - cardPadding * 2) * 9 / 16;
                            break;

                        case "CardTitle" when element is TextBlock title:
                            title.FontSize = titleFontSize;
                            title.MaxHeight = width < 900 ? 40 : 44;
                            title.Margin = new Thickness(0, 13, 0, 0);
                            break;

                        case "CardDescription" when element is TextBlock description:
                            description.FontSize = descriptionFontSize;
                            description.MaxHeight = width < 900 ? 36 : 42;
                            description.Margin = new Thickness(0, 6, 0, 0);
                            break;

                        case "ChapterBadge" when element is Border badge:
                            badge.Padding = width < 900
                                ? new Thickness(7, 4, 7, 4)
                                : new Thickness(9, 5, 9, 5);
                            break;

                        case "CardFooter" when element is Grid footer:
                            footer.Margin = new Thickness(0, width < 900 ? 12 : 16, 0, 0);
                            break;

                        case "OpenLabel" when element is TextBlock openLabel:
                            openLabel.FontSize = width < 900 ? 10 : 12;
                            break;

                        case "EditButton" when element is Button editButton:
                            editButton.Padding = width < 900
                                ? new Thickness(7, 6, 7, 6)
                                : new Thickness(11, 8, 11, 8);
                            editButton.FontSize = width < 900 ? 9 : 11;
                            editButton.Margin = new Thickness(0, 0, width < 900 ? 5 : 7, 0);
                            break;

                        case "DeleteButton" when element is Button deleteButton:
                            deleteButton.Padding = width < 900
                                ? new Thickness(7, 6, 7, 6)
                                : new Thickness(10, 8, 10, 8);
                            deleteButton.FontSize = width < 900 ? 9 : 11;
                            break;
                    }
                }
            }

            EmptyState.MaxWidth = width < 700 ? 360 : 440;
            EmptyState.Padding = width < 700
                ? new Thickness(20)
                : new Thickness(35);
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent)
            where T : DependencyObject
        {
            if (parent == null)
                yield break;

            int childCount = VisualTreeHelper.GetChildrenCount(parent);

            for (int i = 0; i < childCount; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);

                if (child is T result)
                    yield return result;

                foreach (var descendant in FindVisualChildren<T>(child))
                    yield return descendant;
            }
        }

        private async Task LoadStudiesAsync()
        {
            try
            {
                var studies = await _studyService.GetStudiesAsync(
                    new GetStudiesRequest(),
                    CancellationToken.None);

                Studies.Clear();

                foreach (var study in studies)
                    Studies.Add(study);

                StudyCountText.Text = FormatStudyCount(Studies.Count);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    exception.Message,
                    "Не удалось загрузить студии",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void CreateStudy_Click(
            object sender,
            RoutedEventArgs e)
        {
            var dialog = new StudyEditorDialogWindow(
                "Новая студия",
                "Создать студию");

            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                await _studyService.CreateStudyAsync(
                    new CreateStudyRequest(
                        dialog.StudyName,
                        dialog.StudyDescription),
                    CancellationToken.None);

                await LoadStudiesAsync();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    exception.Message,
                    "Не удалось создать студию",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void EditStudy_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button { Tag: StudyListItemResponse study })
                return;

            var dialog = new StudyEditorDialogWindow(
                "Редактирование студии",
                "Сохранить изменения",
                study.Name,
                study.Description);

            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                await _studyService.UpdateStudyInfoAsync(
                    new UpdateStudyInfoRequest(
                        study.Id,
                        dialog.StudyName,
                        dialog.StudyDescription),
                    CancellationToken.None);

                await LoadStudiesAsync();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    exception.Message,
                    "Не удалось изменить студию",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void DeleteStudy_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button { Tag: StudyListItemResponse study })
                return;

            var dialog = new ConfirmStudyDeleteWindow(study.Name)
            {
                Owner = Window.GetWindow(this)
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                await _studyService.DeleteStudyAsync(
                    new DeleteStudyRequest(study.Id),
                    CancellationToken.None);

                await LoadStudiesAsync();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    exception.Message,
                    "Не удалось удалить студию",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OpenStudy_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button { Tag: StudyListItemResponse study })
                _openStudy(study.Id);
        }

        private static string FormatStudyCount(int count)
        {
            int lastTwoDigits = count % 100;

            if (lastTwoDigits is >= 11 and <= 14)
                return $"{count} студий";

            var studyCount = count % 10;

            return studyCount switch
            {
                1 => $"{count} студия",
                2 or 3 or 4 => $"{count} студии",
                _ => $"{count} студий"
            };
        }
    }
}
