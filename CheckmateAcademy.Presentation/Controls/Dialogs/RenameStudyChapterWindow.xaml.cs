using System.Windows;

namespace CheckmateAcademy.Presentation.Controls.Dialogs
{
    public partial class RenameStudyChapterWindow : Window
    {
        public string ChapterTitle => ChapterTitleInput.Text.Trim();

        public RenameStudyChapterWindow(string chapterTitle)
        {
            InitializeComponent();

            ChapterTitleInput.Text = chapterTitle;

            Loaded += (_, _) =>
            {
                ChapterTitleInput.Focus();
                ChapterTitleInput.SelectAll();
            };
        }

        private void SaveButton_Click(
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