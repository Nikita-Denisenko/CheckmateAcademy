using System.Windows;

namespace CheckmateAcademy.Presentation.Controls.Dialogs
{
    public partial class CreateStudyChapterWindow : Window
    {
        public string ChapterTitle => ChapterTitleInput.Text.Trim();

        public CreateStudyChapterWindow()
        {
            InitializeComponent();

            Loaded += (_, _) => ChapterTitleInput.Focus();
        }

        private void CreateButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ChapterTitle))
            {
                ChapterTitleInput.Focus();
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