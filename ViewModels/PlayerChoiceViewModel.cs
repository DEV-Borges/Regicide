using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Regicide.ViewModels;

public partial class PlayerChoiceViewModel(int playerIndex, string label, Action<int> onSelect) : ObservableObject
{
    public int PlayerIndex { get; } = playerIndex;
    public string Label { get; } = label;

    [RelayCommand]
    private void Select() => onSelect(PlayerIndex);
}