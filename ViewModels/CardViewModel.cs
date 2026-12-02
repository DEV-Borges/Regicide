using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Regicide.Models;

namespace Regicide.ViewModels;

public partial class CardViewModel(Card card, Action<CardViewModel>? onTap = null) : ObservableObject
{
    public Card Card { get; } = card;
    public string RankLabel => Card.RankLabel;
    public string SuitSymbol => Card.SuitSymbol;
    public int Value => Card.Value;
    public Color TextColor => Card.IsRed ? Colors.Crimson : Color.FromArgb("#1E1E24");

    [ObservableProperty]
    private bool _isSelected;

    [RelayCommand]
    private void Tap() => onTap?.Invoke(this);
}