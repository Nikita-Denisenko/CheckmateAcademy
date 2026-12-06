
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CheckmateAcademy.Presentation
{
    public partial class ChessBoardView
    {
        public void ConfigureForStudy()
        {
            UndoButton.Visibility = Visibility.Collapsed;
            RedoButton.Visibility = Visibility.Collapsed;

            foreach (Button button in FindVisualChildren<Button>(this))
            {
                if (button.Content is string content &&
                    content == "Сбросить")
                {
                    button.Visibility = Visibility.Collapsed;
                }
            }
        }

        private static IEnumerable<T> FindVisualChildren<T>(
            DependencyObject parent)
            where T : DependencyObject
        {
            int childrenCount = VisualTreeHelper.GetChildrenCount(parent);

            for (int i = 0; i < childrenCount; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);

                if (child is T result)
                    yield return result;

                foreach (T descendant in FindVisualChildren<T>(child))
                    yield return descendant;
            }
        }
    }
}
