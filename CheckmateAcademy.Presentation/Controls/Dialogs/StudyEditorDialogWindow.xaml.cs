
using System.Windows;

namespace CheckmateAcademy.Presentation.Controls.Dialogs
{
    public partial class StudyEditorDialogWindow : Window
    {
        public string StudyName => StudyNameInput.Text.Trim();

        public string? StudyDescription =>
            string.IsNullOrWhiteSpace(StudyDescriptionInput.Text)
                ? null
                : StudyDescriptionInput.Text.Trim();

        public StudyEditorDialogWindow(
            string title,
            string actionText,
            string? studyName = null,
            string? description = null)
        {
            InitializeComponent();

            TitleText.Text = title;
            SaveButton.Content = actionText;

            StudyNameInput.Text = studyName ?? string.Empty;
            StudyDescriptionInput.Text = description ?? string.Empty;

            Loaded += (_, _) =>
            {
                StudyNameInput.Focus();
                StudyNameInput.SelectAll();
            };
        }

        private void SaveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(StudyName))
            {
                ValidationText.Text = "Укажи название студии.";
                ValidationText.Visibility = Visibility.Visible;
                StudyNameInput.Focus();

                return;
            }

            DialogResult = true;
        }

        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
