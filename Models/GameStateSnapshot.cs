namespace Regicide.Models;

public record CardDto(Suit Suit, Rank Rank);

public record PlayerDto(int Index, string Name, List<CardDto> Hand);

public record EnemyDto(
    CardDto Card,
    int DamageTaken,
    int Shield,
    bool IsImmunityCancelled
);

public class PlayerState(int index, string name)
{
    public int Index { get; } = index;
    public string Name { get; } = name;
    public List<Card> Hand { get; } = [];
}

public class GameStateSnapshot
{
    public int PlayerCount { get; set; } = 1;
    public int CurrentPlayerIndex { get; set; } = 0;
    public int ConsecutiveYields { get; set; } = 0;
    public List<PlayerDto> Players { get; set; } = [];

    public List<CardDto> CastleDeck { get; set; } = [];
    public List<CardDto> TavernDeck { get; set; } = [];
    public List<CardDto> DiscardPile { get; set; } = [];
    public List<CardDto> PlayedOnTable { get; set; } = [];
    public List<CardDto> Hand { get; set; } = []; // Compatibilidade com saves antigos
    public EnemyDto? CurrentEnemy { get; set; }
    public GamePhase Phase { get; set; }
    public int JestersRemaining { get; set; }
    public string LastLog { get; set; } = "";
    public List<string> ActionHistory { get; set; } = [];
}