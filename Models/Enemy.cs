namespace Regicide.Models;

public class Enemy
{
    public Card Card { get; }
    public int MaxHealth { get; }
    public int BaseAttack { get; }
    public int DamageTaken { get; set; }
    public int Shield { get; set; }
    public bool IsImmunityCancelled { get; set; } // Útil para futuro multiplayer

    public int RemainingHealth => Math.Max(0, MaxHealth - DamageTaken);
    public int CurrentAttack => Math.Max(0, BaseAttack - Shield);
    public bool IsDefeated => DamageTaken >= MaxHealth;

    public Enemy(Card royalCard)
    {
        Card = royalCard;
        (BaseAttack, MaxHealth) = royalCard.Rank switch
        {
            Rank.Jack => (10, 20),
            Rank.Queen => (15, 30),
            Rank.King => (20, 40),
            _ => throw new ArgumentException("Apenas J, Q e K podem ser inimigos.")
        };
    }

    public bool IsImmuneTo(Suit suit) => !IsImmunityCancelled && Card.Suit == suit;
}