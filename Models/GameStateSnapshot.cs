namespace Regicide.Models;

public record CardDto(Suit Suit, Rank Rank);

public record EnemyDto(
    CardDto Card,
    int DamageTaken,
    int Shield,
    bool IsImmunityCancelled
);

public class GameStateSnapshot
{
    public List<CardDto> CastleDeck { get; set; } = [];
    public List<CardDto> TavernDeck { get; set; } = [];
    public List<CardDto> DiscardPile { get; set; } = [];
    public List<CardDto> PlayedOnTable { get; set; } = [];
    public List<CardDto> Hand { get; set; } = [];
    public EnemyDto? CurrentEnemy { get; set; }
    public GamePhase Phase { get; set; }
    public int JestersRemaining { get; set; }
    public string LastLog { get; set; } = "";
    public List<string> ActionHistory { get; set; } = [];
}