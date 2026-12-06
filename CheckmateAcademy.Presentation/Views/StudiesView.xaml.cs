using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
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
            Loaded -= StudiesView_Loaded;
            await LoadStudiesAsync();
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