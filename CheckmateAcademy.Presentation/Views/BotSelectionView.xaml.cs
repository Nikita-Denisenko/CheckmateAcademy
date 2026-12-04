using System.Windows;
using System.Windows.Controls;
using CheckmateAcademy.Application.DTOs.Responses.Bots;
using CheckmateAcademy.Application.DTOs.Responses.Games;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Presentation.ViewModels;

namespace CheckmateAcademy.Presentation.Views
{
    public partial class BotSelectionView : UserControl
    {
        public BotSelectionView(
            IBotService botService,
            IGameService gameService,
            Action<GameResponse, BotResponse> gameCreated)
        {
            InitializeComponent();

            var viewModel = new BotSelectionViewModel(
                botService,
                gameService,
                gameCreated);

            DataContext = viewModel;

            SetSelectedColor(viewModel.SelectedColorOption);
        }

        private void ColorOption_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is not RadioButton radioButton ||
                radioButton.Tag is not string option ||
                DataContext is not BotSelectionViewModel viewModel)
            {
                return;
            }

            viewModel.SelectedColorOption = option;
        }

        private void SetSelectedColor(string option)
        {
            WhiteColorRadio.IsChecked = option == "Белыми";
            BlackColorRadio.IsChecked = option == "Чёрными";
            RandomColorRadio.IsChecked = option == "Случайно";
        }
    }
}
