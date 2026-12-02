namespace Regicide.Models;

public enum Suit
{
    None = 0, // Usado pela carta Bobo da Corte no multiplayer
    Hearts = 1,
    Diamonds = 2,
    Spades = 3,
    Clubs = 4
}

public static class SuitHelper
{
    public static readonly Suit[] StandardSuits =
    [
        Suit.Hearts,
        Suit.Diamonds,
        Suit.Spades,
        Suit.Clubs
    ];
}

public enum Rank
{
    Jester = 0,
    Ace = 1,
    Two = 2, Three = 3, Four = 4, Five = 5,
    Six = 6, Seven = 7, Eight = 8, Nine = 9, Ten = 10,
    Jack = 11, Queen = 12, King = 13
}

public enum GamePhase
{
    PlayerAttack,
    EnemyCounterAttack,
    ChoosingJesterTarget, // Multiplayer: escolher quem joga o próximo turno
    Victory,
    Defeat
}

public enum VictoryMedal
{
    None,
    Gold,
    Silver,
    Bronze
}

public enum AnimationKind
{
    None,
    EnemyHit,
    EnemyDefeated,
    EnemyExactKill,
    EnemyCounterAttack,
    PlayerDefended,
    JesterPlayed,
    InvalidMove
}

public record GameAnimationEvent(
    AnimationKind Kind,
    string FloatingText,
    string HexColor,
    bool FollowUpCounterAttack = false
);