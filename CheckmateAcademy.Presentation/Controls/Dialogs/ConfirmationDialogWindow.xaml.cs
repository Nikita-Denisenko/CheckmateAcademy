using System.Windows;

namespace CheckmateAcademy.Presentation.Controls.Dialogs
{
    public partial class ConfirmationDialogWindow : Window
    {
        public ConfirmationDialogWindow(
            string title,
            string message,
            string warning,
            string confirmButtonText)
        {
            InitializeComponent();

            TitleText.Text = title;
            MessageText.Text = message;
            WarningText.Text = warning;
            ConfirmButton.Content = confirmButtonText;
        }

        private void ConfirmButton_Click(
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