using System.Windows;
using System.Windows.Media;

namespace CheckmateAcademy.Presentation.Controls.Dialogs
{
    public partial class MessageDialogWindow : Window
    {
        public MessageDialogWindow(
            string title,
            string message,
            string buttonText,
            bool isError = false)
        {
            InitializeComponent();

            TitleText.Text = title;
            MessageText.Text = message;
            CloseButton.Content = buttonText;

            if (isError)
            {
                HeaderText.Text = "ОШИБКА";
                HeaderText.Foreground = new SolidColorBrush(
                    Color.FromRgb(218, 125, 133));
            }
        }

        private void CloseButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }
    }
}
