using System.Windows;

namespace CheckmateAcademy.Presentation.Controls.Dialogs
{
    public partial class ConfirmStudyDeleteWindow : Window
    {
        public ConfirmStudyDeleteWindow(string studyName)
        {
            InitializeComponent();

            StudyNameText.Text = $"«{studyName}»";
        }

        private void DeleteButton_Click(
            object sender,
            RoutedEventArgs e)
        {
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
