namespace Regicide.Models;

public class Card(Suit suit, Rank rank)
{
    public Guid Id { get; } = Guid.NewGuid();
    public Suit Suit { get; } = suit;
    public Rank Rank { get; } = rank;

    public bool IsJester => Rank == Rank.Jester;

    public int Value => Rank switch
    {
        Rank.Jester => 0,
        Rank.Ace => 1,
        Rank.Jack => 10,
        Rank.Queen => 15,
        Rank.King => 20,
        _ => (int)Rank
    };

    public string RankLabel => Rank switch
    {
        Rank.Jester => "★",
        Rank.Ace => "A",
        Rank.Jack => "J",
        Rank.Queen => "Q",
        Rank.King => "K",
        _ => ((int)Rank).ToString()
    };

    public string SuitSymbol => IsJester
        ? "🃏"
        : Suit switch
        {
            Suit.Hearts => "♥",
            Suit.Diamonds => "♦",
            Suit.Spades => "♠",
            Suit.Clubs => "♣",
            _ => ""
        };

    public bool IsRed => Suit is Suit.Hearts or Suit.Diamonds;
    public string DisplayName => IsJester ? "🃏Bobo" : $"{RankLabel}{SuitSymbol}";
}