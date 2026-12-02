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

    public bool IsRoyal => Card.Rank is Rank.Jack or Rank.Queen or Rank.King;
    public bool IsAce => Card.Rank == Rank.Ace;
    public bool IsJester => Card.IsJester;

    public string EmblemBadge => Card.Rank switch
    {
        Rank.Jester => "★",
        Rank.Ace => "🐾",
        Rank.Jack => "⚔",
        Rank.Queen => "♛",
        Rank.King => "👑",
        _ => ""
    };

    public bool HasEmblemBadge => !string.IsNullOrEmpty(EmblemBadge);

    public string PowerTag => Card.IsJester
        ? "BOBO"
        : Card.Rank == Rank.Ace
            ? "ALIADO"
            : Card.Suit switch
            {
                Suit.Hearts => "CURA",
                Suit.Diamonds => "COMPRA",
                Suit.Spades => "ESCUDO",
                Suit.Clubs => "DANO x2",
                _ => ""
            };

    public Color CardBackground => Card.Rank switch
    {
        Rank.Jester => Color.FromArgb("#28173B"),
        Rank.Jack or Rank.Queen or Rank.King => Color.FromArgb("#1E2430"),
        Rank.Ace => Color.FromArgb("#F2FAF7"),
        _ => Color.FromArgb("#FCF9F2")
    };

    public Color DefaultStrokeColor => Card.Rank switch
    {
        Rank.Jester => Color.FromArgb("#C77DFF"),
        Rank.King => Color.FromArgb("#FFD166"),
        Rank.Queen => Color.FromArgb("#C9D6DF"),
        Rank.Jack => Color.FromArgb("#CD8C52"),
        Rank.Ace => Color.FromArgb("#2A9D8F"),
        _ => Color.FromArgb("#CFC5B0")
    };

    public Color InnerFrameColor => Card.Rank switch
    {
        Rank.Jester => Color.FromArgb("#5A2D82"),
        Rank.Jack or Rank.Queen or Rank.King => Color.FromArgb("#4A4435"),
        Rank.Ace => Color.FromArgb("#B7E4D8"),
        _ => Color.FromArgb("#E8E0CE")
    };

    public Color TextColor => Card.IsJester
        ? Color.FromArgb("#E0AAFF")
        : IsRoyal
            ? (Card.IsRed ? Color.FromArgb("#FF6B6B") : Color.FromArgb("#F8F9FA"))
            : (Card.IsRed ? Color.FromArgb("#C1121F") : Color.FromArgb("#1D242B"));

    public Color SubTextColor => (IsRoyal || IsJester)
        ? Color.FromArgb("#B8C4CC")
        : Color.FromArgb("#6C757D");

    public Color MedallionColor => (IsRoyal || IsJester)
        ? Color.FromArgb("#1AFFFFFF")
        : (Card.IsRed ? Color.FromArgb("#16C1121F") : Color.FromArgb("#121D242B"));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StrokeColor))]
    [NotifyPropertyChangedFor(nameof(StrokeThickness))]
    [NotifyPropertyChangedFor(nameof(CardTranslationY))]
    private bool _isSelected;

    public Color StrokeColor => IsSelected ? Color.FromArgb("#F4A261") : DefaultStrokeColor;
    public double StrokeThickness => IsSelected ? 3.5 : ((IsRoyal || IsJester) ? 2.5 : 1.5);
    public double CardTranslationY => IsSelected ? -14 : 0;

    [RelayCommand]
    private void Tap() => onTap?.Invoke(this);
}