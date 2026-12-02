using Regicide.Models;

namespace Regicide.Services;

public class RegicideEngine
{
    private readonly Random _rng = new();
    public const int SoloMaxHandSize = 8;

    public List<Card> CastleDeck { get; private set; } = [];
    public List<Card> TavernDeck { get; private set; } = []; // Índice 0 = topo
    public List<Card> DiscardPile { get; private set; } = [];
    public List<Card> PlayedOnTable { get; private set; } = [];
    public List<Card> Hand { get; private set; } = [];
    public List<string> ActionHistory { get; private set; } = [];

    public Enemy? CurrentEnemy { get; private set; }
    public GamePhase Phase { get; private set; }
    public int JestersRemaining { get; private set; }
    public int JestersUsed => 2 - JestersRemaining;
    public string LastLog { get; private set; } = "";

    public void StartNewSoloGame()
    {
        CastleDeck.Clear();
        TavernDeck.Clear();
        DiscardPile.Clear();
        PlayedOnTable.Clear();
        Hand.Clear();
        ActionHistory.Clear();
        JestersRemaining = 2;

        // 1. Castelo: 4 Valetes, 4 Rainhas, 4 Reis
        var jacks = CreateCardsByRank(Rank.Jack);
        var queens = CreateCardsByRank(Rank.Queen);
        var kings = CreateCardsByRank(Rank.King);
        Shuffle(jacks);
        Shuffle(queens);
        Shuffle(kings);

        CastleDeck.AddRange(jacks);
        CastleDeck.AddRange(queens);
        CastleDeck.AddRange(kings);

        // 2. Taverna: Ases e 2 a 10
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            for (int r = 1; r <= 10; r++)
                TavernDeck.Add(new Card(suit, (Rank)r));
        }
        Shuffle(TavernDeck);

        // 3. Primeiro inimigo e mão inicial
        RevealNextEnemy();
        DrawUpTo(SoloMaxHandSize);

        Phase = GamePhase.PlayerAttack;
        RecordLog($"Batalha iniciada contra {CurrentEnemy!.Card.DisplayName}!");
    }

    public GameStateSnapshot ExportSnapshot() => new()
    {
        CastleDeck = CastleDeck.Select(ToDto).ToList(),
        TavernDeck = TavernDeck.Select(ToDto).ToList(),
        DiscardPile = DiscardPile.Select(ToDto).ToList(),
        PlayedOnTable = PlayedOnTable.Select(ToDto).ToList(),
        Hand = Hand.Select(ToDto).ToList(),
        CurrentEnemy = CurrentEnemy is null
            ? null
            : new EnemyDto(
                ToDto(CurrentEnemy.Card),
                CurrentEnemy.DamageTaken,
                CurrentEnemy.Shield,
                CurrentEnemy.IsImmunityCancelled),
        Phase = Phase,
        JestersRemaining = JestersRemaining,
        LastLog = LastLog,
        ActionHistory = [.. ActionHistory]
    };

    public void RestoreSnapshot(GameStateSnapshot snapshot)
    {
        CastleDeck = snapshot.CastleDeck.Select(FromDto).ToList();
        TavernDeck = snapshot.TavernDeck.Select(FromDto).ToList();
        DiscardPile = snapshot.DiscardPile.Select(FromDto).ToList();
        PlayedOnTable = snapshot.PlayedOnTable.Select(FromDto).ToList();
        Hand = snapshot.Hand.Select(FromDto).ToList();
        ActionHistory = [.. snapshot.ActionHistory];
        Phase = snapshot.Phase;
        JestersRemaining = snapshot.JestersRemaining;
        LastLog = snapshot.LastLog;

        if (snapshot.CurrentEnemy is { } e)
        {
            CurrentEnemy = new Enemy(FromDto(e.Card))
            {
                DamageTaken = e.DamageTaken,
                Shield = e.Shield,
                IsImmunityCancelled = e.IsImmunityCancelled
            };
        } else
        {
            CurrentEnemy = null;
        }
    }

    public bool CanPlayCards(IReadOnlyList<Card> selected, out string reason)
    {
        if (Phase != GamePhase.PlayerAttack)
        {
            reason = "Não é a fase de ataque.";
            return false;
        }

        if (selected.Count == 0)
        {
            reason = "Selecione ao menos 1 carta.";
            return false;
        }

        if (selected.Count == 1)
        {
            reason = "";
            return true;
        }

        // Companheiro Animal: Ás + 1 outra carta
        if (selected.Count == 2 && selected.Any(c => c.Rank == Rank.Ace))
        {
            reason = "";
            return true;
        }

        // Combo: cartas iguais (2 a 5) somando até 10
        bool allSameNumber = selected.All(c => c.Rank == selected[0].Rank);
        bool validComboRank = selected[0].Rank is >= Rank.Two and <= Rank.Five;
        int totalValue = selected.Sum(c => c.Value);

        if (allSameNumber && validComboRank && totalValue <= 10)
        {
            reason = "";
            return true;
        }

        reason = "Jogada inválida. Use 1 carta, Ás + 1 carta, ou combo de cartas iguais somando até 10.";
        return false;
    }

    public bool PlayCards(IReadOnlyList<Card> selected)
    {
        if (!CanPlayCards(selected, out var reason) || CurrentEnemy is null)
        {
            LastLog = reason;
            return false;
        }

        string playedNames = string.Join(" + ", selected.Select(c => c.DisplayName));

        foreach (var card in selected)
        {
            Hand.Remove(card);
            PlayedOnTable.Add(card);
        }

        int attackValue = selected.Sum(c => c.Value);
        var activeSuits = selected
            .Select(c => c.Suit)
            .Distinct()
            .Where(s => !CurrentEnemy.IsImmuneTo(s))
            .ToHashSet();

        var effectsLog = new List<string>();

        if (activeSuits.Contains(Suit.Hearts))
        {
            int healed = HealTavern(attackValue);
            effectsLog.Add($"♥ curou {healed}");
        }

        if (activeSuits.Contains(Suit.Diamonds))
        {
            int drawn = DrawCards(attackValue);
            effectsLog.Add($"♦ comprou {drawn}");
        }

        if (activeSuits.Contains(Suit.Spades))
        {
            CurrentEnemy.Shield += attackValue;
            effectsLog.Add($"♠ escudo +{attackValue}");
        }

        int finalDamage = attackValue;
        if (activeSuits.Contains(Suit.Clubs))
        {
            finalDamage *= 2;
            effectsLog.Add("♣ dano x2");
        }

        CurrentEnemy.DamageTaken += finalDamage;
        string effectSummary = effectsLog.Count > 0 ? $" ({string.Join(", ", effectsLog)})" : "";

        if (CurrentEnemy.IsDefeated)
        {
            bool exactKill = CurrentEnemy.DamageTaken == CurrentEnemy.MaxHealth;
            var defeatedCard = CurrentEnemy.Card;

            DiscardPile.AddRange(PlayedOnTable);
            PlayedOnTable.Clear();

            if (exactKill)
                TavernDeck.Insert(0, defeatedCard);
            else
                DiscardPile.Add(defeatedCard);

            if (CastleDeck.Count == 0)
            {
                Phase = GamePhase.Victory;
                RecordLog($"Jogou {playedNames}: {defeatedCard.DisplayName} derrotado! Vitória {GetVictoryMedal()}!");
                return true;
            }

            RevealNextEnemy();
            Phase = GamePhase.PlayerAttack;
            RecordLog(exactKill
                ? $"Jogou {playedNames} — DANO EXATO! {defeatedCard.DisplayName} foi para o topo da Taverna! Próximo: {CurrentEnemy!.Card.DisplayName}."
                : $"Jogou {playedNames} — {defeatedCard.DisplayName} derrotado{effectSummary}! Próximo: {CurrentEnemy!.Card.DisplayName}.");

            CheckEmptyHandDefeat();
            return true;
        }

        if (CurrentEnemy.CurrentAttack == 0)
        {
            Phase = GamePhase.PlayerAttack;
            RecordLog($"Jogou {playedNames} ({finalDamage} dano{effectSummary}). Ataque inimigo bloqueado!");
            CheckEmptyHandDefeat();
            return true;
        }

        Phase = GamePhase.EnemyCounterAttack;
        RecordLog($"Jogou {playedNames} ({finalDamage} dano{effectSummary}). Descarte {CurrentEnemy.CurrentAttack} de dano.");
        CheckCounterAttackDefeat();
        return true;
    }

    public bool DiscardForDamage(IReadOnlyList<Card> selected)
    {
        if (Phase != GamePhase.EnemyCounterAttack || CurrentEnemy is null)
            return false;

        int discardedValue = selected.Sum(c => c.Value);
        if (discardedValue < CurrentEnemy.CurrentAttack)
        {
            LastLog = $"Valor insuficiente ({discardedValue}/{CurrentEnemy.CurrentAttack}). Selecione mais cartas.";
            return false;
        }

        string discardedNames = string.Join(", ", selected.Select(c => c.DisplayName));

        foreach (var card in selected)
        {
            Hand.Remove(card);
            DiscardPile.Add(card);
        }

        Phase = GamePhase.PlayerAttack;
        RecordLog($"Descartou {discardedNames} ({discardedValue}) para absorver {CurrentEnemy.CurrentAttack} de dano.");
        CheckEmptyHandDefeat();
        return true;
    }

    public bool UseSoloJester()
    {
        if (JestersRemaining <= 0 || Phase is GamePhase.Victory or GamePhase.Defeat)
            return false;

        JestersRemaining--;
        DiscardPile.AddRange(Hand);
        Hand.Clear();
        int drawn = DrawUpTo(SoloMaxHandSize);

        RecordLog($"🃏 Bobo da Corte usado! Mão renovada com {drawn} cartas ({JestersRemaining} restantes).");

        if (Phase == GamePhase.EnemyCounterAttack)
            CheckCounterAttackDefeat();
        else
            CheckEmptyHandDefeat();

        return true;
    }

    private void RecordLog(string message)
    {
        LastLog = message;
        int step = ActionHistory.Count + 1;
        ActionHistory.Insert(0, $"#{step:00} • {message}");
    }

    private void RevealNextEnemy()
    {
        var next = CastleDeck[0];
        CastleDeck.RemoveAt(0);
        CurrentEnemy = new Enemy(next);
    }

    private int HealTavern(int count)
    {
        if (DiscardPile.Count == 0)
            return 0;
        Shuffle(DiscardPile);
        int toHeal = Math.Min(count, DiscardPile.Count);

        for (int i = 0; i < toHeal; i++)
        {
            var card = DiscardPile[^1];
            DiscardPile.RemoveAt(DiscardPile.Count - 1);
            TavernDeck.Add(card);
        }
        return toHeal;
    }

    private int DrawCards(int count)
    {
        int drawn = 0;
        while (drawn < count && Hand.Count < SoloMaxHandSize && TavernDeck.Count > 0)
        {
            var top = TavernDeck[0];
            TavernDeck.RemoveAt(0);
            Hand.Add(top);
            drawn++;
        }
        return drawn;
    }

    private int DrawUpTo(int targetSize) => DrawCards(Math.Max(0, targetSize - Hand.Count));

    private void CheckEmptyHandDefeat()
    {
        if (Hand.Count == 0 && JestersRemaining == 0)
        {
            Phase = GamePhase.Defeat;
            RecordLog("Derrota! Você ficou sem cartas na mão e sem Bobos da Corte.");
        }
    }

    private void CheckCounterAttackDefeat()
    {
        if (CurrentEnemy is null)
            return;
        int maxPossibleDefense = Hand.Sum(c => c.Value);
        if (maxPossibleDefense < CurrentEnemy.CurrentAttack)
        {
            if (JestersRemaining == 0)
            {
                Phase = GamePhase.Defeat;
                RecordLog($"Derrota! Sua mão soma {maxPossibleDefense}, insuficiente para {CurrentEnemy.CurrentAttack} de dano.");
            } else
            {
                LastLog = $"Mão insuficiente ({maxPossibleDefense}/{CurrentEnemy.CurrentAttack}). Use um Bobo da Corte para sobreviver!";
            }
        }
    }

    private string GetVictoryMedal() => JestersUsed switch
    {
        0 => "OURO",
        1 => "PRATA",
        _ => "BRONZE"
    };

    private static CardDto ToDto(Card c) => new(c.Suit, c.Rank);

    private static Card FromDto(CardDto dto) => new(dto.Suit, dto.Rank);

    private static List<Card> CreateCardsByRank(Rank rank) =>
        Enum.GetValues<Suit>().Select(s => new Card(s, rank)).ToList();

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}