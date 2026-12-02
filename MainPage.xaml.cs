using Regicide.ViewModels;

namespace Regicide;

public partial class MainPage : ContentPage
{
    public MainPage(GameViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}