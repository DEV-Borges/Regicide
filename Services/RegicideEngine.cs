using Regicide.Models;

namespace Regicide.Services;

public record ActionResult(
    bool Success,
    GameAnimationEvent? Animation = null,
    bool TurnChanged = false,
    bool EnemyDefeated = false,
    bool ExactKill = false,
    bool MatchEnded = false
);

public class RegicideEngine
{
    private readonly Random _rng = new();

    public int PlayerCount { get; private set; } = 1;
    public int CurrentPlayerIndex { get; private set; } = 0;
    public int ConsecutiveYields { get; private set; } = 0;

    public bool IsSolo => PlayerCount == 1;
    public bool IsMultiplayer => PlayerCount > 1;

    public int MaxHandSize => PlayerCount switch
    {
        1 => 8,
        2 => 7,
        3 => 6,
        _ => 5
    };

    public List<PlayerState> Players { get; private set; } = [];
    public PlayerState? CurrentPlayer => Players.Count > CurrentPlayerIndex ? Players[CurrentPlayerIndex] : null;
    public List<Card> Hand => CurrentPlayer?.Hand ?? [];

    public List<Card> CastleDeck { get; private set; } = [];
    public List<Card> TavernDeck { get; private set; } = []; // Índice 0 = topo
    public List<Card> DiscardPile { get; private set; } = [];
    public List<Card> PlayedOnTable { get; private set; } = [];
    public List<string> ActionHistory { get; private set; } = [];

    public Enemy? CurrentEnemy { get; private set; }
    public GamePhase Phase { get; private set; }
    public int JestersRemaining { get; private set; } // Apenas no Modo Solo
    public int JestersUsed => 2 - JestersRemaining;
    public string LastLog { get; private set; } = "";

    public bool CanYield => IsMultiplayer
        && Phase == GamePhase.PlayerAttack
        && ConsecutiveYields < PlayerCount - 1;

    public VictoryMedal CurrentVictoryMedal =>
        !IsSolo || Phase != GamePhase.Victory
            ? VictoryMedal.None
            : JestersUsed switch
            {
                0 => VictoryMedal.Gold,
                1 => VictoryMedal.Silver,
                _ => VictoryMedal.Bronze
            };

    public void StartNewGame(int playerCount = 1)
    {
        PlayerCount = Math.Clamp(playerCount, 1, 4);
        CurrentPlayerIndex = 0;
        ConsecutiveYields = 0;

        Players.Clear();
        for (int i = 0; i < PlayerCount; i++)
            Players.Add(new PlayerState(i, PlayerCount == 1 ? "Você" : $"Jogador {i + 1}"));

        CastleDeck.Clear();
        TavernDeck.Clear();
        DiscardPile.Clear();
        PlayedOnTable.Clear();
        ActionHistory.Clear();

        JestersRemaining = IsSolo ? 2 : 0;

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

        // 2. Taverna: Ases e 2 a 10 + Bobos (3J = 1 Bobo, 4J = 2 Bobos)
        foreach (Suit suit in SuitHelper.StandardSuits)
        {
            for (int r = 1; r <= 10; r++)
                TavernDeck.Add(new Card(suit, (Rank)r));
        }

        int deckJesters = PlayerCount switch
        {
            3 => 1,
            4 => 2,
            _ => 0
        };
        for (int i = 0; i < deckJesters; i++)
            TavernDeck.Add(new Card(Suit.None, Rank.Jester));

        Shuffle(TavernDeck);

        // 3. Primeiro inimigo e distribuição inicial das mãos
        RevealNextEnemy();
        foreach (var player in Players)
            DrawForPlayer(player, MaxHandSize);

        Phase = GamePhase.PlayerAttack;
        string modeLabel = IsSolo ? "Modo Solo" : $"Multiplayer ({PlayerCount}J)";
        RecordLog($"{modeLabel} iniciado contra {CurrentEnemy!.Card.DisplayName}!");
    }

    public GameStateSnapshot ExportSnapshot() => new()
    {
        PlayerCount = PlayerCount,
        CurrentPlayerIndex = CurrentPlayerIndex,
        ConsecutiveYields = ConsecutiveYields,
        Players = Players.Select(p => new PlayerDto(p.Index, p.Name, p.Hand.Select(ToDto).ToList())).ToList(),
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

    public bool RestoreSnapshot(GameStateSnapshot snapshot)
    {
        if (snapshot.CurrentEnemy is null)
            return false;

        PlayerCount = Math.Clamp(snapshot.PlayerCount, 1, 4);
        CurrentPlayerIndex = Math.Clamp(snapshot.CurrentPlayerIndex, 0, PlayerCount - 1);
        ConsecutiveYields = snapshot.ConsecutiveYields;

        Players.Clear();
        if (snapshot.Players.Count > 0)
        {
            foreach (var pDto in snapshot.Players)
            {
                var p = new PlayerState(pDto.Index, pDto.Name);
                p.Hand.AddRange(pDto.Hand.Select(FromDto));
                Players.Add(p);
            }
        } else
        {
            // Migração automática de save antigo (Solo)
            PlayerCount = 1;
            CurrentPlayerIndex = 0;
            var solo = new PlayerState(0, "Você");
            solo.Hand.AddRange(snapshot.Hand.Select(FromDto));
            Players.Add(solo);
        }

        CastleDeck = snapshot.CastleDeck.Select(FromDto).ToList();
        TavernDeck = snapshot.TavernDeck.Select(FromDto).ToList();
        DiscardPile = snapshot.DiscardPile.Select(FromDto).ToList();
        PlayedOnTable = snapshot.PlayedOnTable.Select(FromDto).ToList();
        ActionHistory = [.. snapshot.ActionHistory];
        Phase = snapshot.Phase;
        JestersRemaining = snapshot.JestersRemaining;
        LastLog = snapshot.LastLog;

        var e = snapshot.CurrentEnemy;
        CurrentEnemy = new Enemy(FromDto(e.Card))
        {
            DamageTaken = e.DamageTaken,
            Shield = e.Shield,
            IsImmunityCancelled = e.IsImmunityCancelled
        };

        return true;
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

        // Bobo da Corte (multiplayer) só pode ser jogado sozinho
        if (selected.Any(c => c.IsJester))
        {
            if (selected.Count == 1)
            {
                reason = "";
                return true;
            }
            reason = "O Bobo da Corte deve ser jogado sozinho.";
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

        reason = "Jogada inválida! Use 1 carta, Ás + 1 carta, ou combo de cartas iguais somando até 10.";
        return false;
    }

    public ActionResult PlayCards(IReadOnlyList<Card> selected)
    {
        if (!CanPlayCards(selected, out var reason) || CurrentEnemy is null || CurrentPlayer is null)
        {
            LastLog = reason;
            return new ActionResult(false, new GameAnimationEvent(AnimationKind.InvalidMove, "", "#E76F51"));
        }

        string actor = CurrentPlayer.Name;

        // Regra especial: Bobo da Corte no Multiplayer
        if (selected.Count == 1 && selected[0].IsJester)
        {
            var jester = selected[0];
            CurrentPlayer.Hand.Remove(jester);
            PlayedOnTable.Add(jester);
            CurrentEnemy.IsImmunityCancelled = true;
            ConsecutiveYields = 0;
            Phase = GamePhase.ChoosingJesterTarget;

            RecordLog($"{actor} jogou 🃏Bobo! Imunidade de {CurrentEnemy.Card.DisplayName} cancelada e ataque pulado. Escolha quem joga!");
            return new ActionResult(
                true,
                new GameAnimationEvent(AnimationKind.JesterPlayed, "🃏 IMUNIDADE QUEBRADA!", "#C77DFF"));
        }

        ConsecutiveYields = 0;
        string playedNames = string.Join(" + ", selected.Select(c => c.DisplayName));

        foreach (var card in selected)
        {
            CurrentPlayer.Hand.Remove(card);
            PlayedOnTable.Add(card);
        }

        int attackValue = selected.Sum(c => c.Value);
        var activeSuits = selected
            .Select(c => c.Suit)
            .Distinct()
            .Where(s => s != Suit.None && !CurrentEnemy.IsImmuneTo(s))
            .ToHashSet();

        var effectsLog = new List<string>();

        if (activeSuits.Contains(Suit.Hearts))
        {
            int healed = HealTavern(attackValue);
            effectsLog.Add($"♥ curou {healed}");
        }

        if (activeSuits.Contains(Suit.Diamonds))
        {
            int drawn = DrawCardsClockwise(attackValue);
            effectsLog.Add($"♦ comprou {drawn}");
        }

        if (activeSuits.Contains(Suit.Spades))
        {
            CurrentEnemy.Shield += attackValue;
            effectsLog.Add($"♠ escudo +{attackValue}");
        }

        int finalDamage = attackValue;
        bool doubled = activeSuits.Contains(Suit.Clubs);
        if (doubled)
        {
            finalDamage *= 2;
            effectsLog.Add("♣ dano x2");
        }

        CurrentEnemy.DamageTaken += finalDamage;
        string effectSummary = effectsLog.Count > 0 ? $" ({string.Join(", ", effectsLog)})" : "";

        // Inimigo derrotado!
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
                string victoryTitle = IsSolo ? $"Vitória {GetMedalLabel(CurrentVictoryMedal)}!" : "Vitória da Equipe!";
                RecordLog($"{actor} derrotou {defeatedCard.DisplayName} com {playedNames}! {victoryTitle}");
                return new ActionResult(
                    true,
                    new GameAnimationEvent(
                        exactKill ? AnimationKind.EnemyExactKill : AnimationKind.EnemyDefeated,
                        "👑 VITÓRIA!",
                        "#FFD166"),
                    EnemyDefeated: true,
                    ExactKill: exactKill,
                    MatchEnded: true);
            }

            RevealNextEnemy();
            Phase = GamePhase.PlayerAttack;
            RecordLog(exactKill
                ? $"{actor} jogou {playedNames} — DANO EXATO! {defeatedCard.DisplayName} foi para o topo da Taverna! Próximo: {CurrentEnemy!.Card.DisplayName}."
                : $"{actor} jogou {playedNames} — {defeatedCard.DisplayName} derrotado{effectSummary}! Próximo: {CurrentEnemy!.Card.DisplayName}.");

            bool ended = CheckCurrentPlayerCannotAct();
            var killAnim = exactKill
                ? new GameAnimationEvent(AnimationKind.EnemyExactKill, "★ DANO EXATO! ★", "#FFD166")
                : new GameAnimationEvent(AnimationKind.EnemyDefeated, $"-{finalDamage} • ABATIDO!", "#2EC4B6");

            return new ActionResult(true, killAnim, TurnChanged: false, EnemyDefeated: true, ExactKill: exactKill, MatchEnded: ended);
        }

        // Inimigo sobreviveu, mas ataque foi zerado por Espadas
        if (CurrentEnemy.CurrentAttack == 0)
        {
            bool turnChanged = false;
            if (IsMultiplayer)
            {
                AdvanceTurn();
                turnChanged = true;
            }

            Phase = GamePhase.PlayerAttack;
            RecordLog($"{actor} causou {finalDamage} de dano{effectSummary}. Ataque inimigo bloqueado!");
            bool ended = CheckCurrentPlayerCannotAct();

            return new ActionResult(
                true,
                new GameAnimationEvent(AnimationKind.EnemyHit, $"-{finalDamage} 🛡", "#2EC4B6"),
                TurnChanged: turnChanged,
                MatchEnded: ended);
        }

        // Inimigo vai contra-atacar!
        Phase = GamePhase.EnemyCounterAttack;
        RecordLog($"{actor} jogou {playedNames} ({finalDamage} dano{effectSummary}). Descarte {CurrentEnemy.CurrentAttack} de dano.");
        bool defeat = CheckCounterAttackDefeat();

        string dmgText = doubled ? $"♣ -{finalDamage}!" : $"-{finalDamage}";
        return new ActionResult(
            true,
            new GameAnimationEvent(AnimationKind.EnemyHit, dmgText, "#FF6B6B", FollowUpCounterAttack: !defeat),
            MatchEnded: defeat);
    }

    public ActionResult ChooseJesterTarget(int targetPlayerIndex)
    {
        if (Phase != GamePhase.ChoosingJesterTarget || targetPlayerIndex < 0 || targetPlayerIndex >= Players.Count)
            return new ActionResult(false);

        bool turnChanged = targetPlayerIndex != CurrentPlayerIndex;
        CurrentPlayerIndex = targetPlayerIndex;
        Phase = GamePhase.PlayerAttack;

        RecordLog($"Próximo turno escolhido: {CurrentPlayer!.Name}.");
        bool ended = CheckCurrentPlayerCannotAct();

        return new ActionResult(true, TurnChanged: turnChanged, MatchEnded: ended);
    }

    public ActionResult YieldTurn()
    {
        if (!CanYield || CurrentEnemy is null || CurrentPlayer is null)
        {
            LastLog = "Você não pode passar o turno agora (todos os outros jogadores já passaram).";
            return new ActionResult(false, new GameAnimationEvent(AnimationKind.InvalidMove, "", "#E76F51"));
        }

        string actor = CurrentPlayer.Name;
        ConsecutiveYields++;

        if (CurrentEnemy.CurrentAttack == 0)
        {
            AdvanceTurn();
            Phase = GamePhase.PlayerAttack;
            RecordLog($"{actor} passou o turno (sem dano sofrido). Vez de {CurrentPlayer!.Name}.");
            bool ended = CheckCurrentPlayerCannotAct();
            return new ActionResult(true, TurnChanged: true, MatchEnded: ended);
        }

        Phase = GamePhase.EnemyCounterAttack;
        RecordLog($"{actor} passou o turno! Descarte {CurrentEnemy.CurrentAttack} de dano.");
        bool defeat = CheckCounterAttackDefeat();

        return new ActionResult(
            true,
            new GameAnimationEvent(AnimationKind.EnemyCounterAttack, $"⚔ -{CurrentEnemy.CurrentAttack}", "#E76F51"),
            MatchEnded: defeat);
    }

    public ActionResult DiscardForDamage(IReadOnlyList<Card> selected)
    {
        if (Phase != GamePhase.EnemyCounterAttack || CurrentEnemy is null || CurrentPlayer is null)
            return new ActionResult(false);

        int discardedValue = selected.Sum(c => c.Value);
        if (discardedValue < CurrentEnemy.CurrentAttack)
        {
            LastLog = $"Valor insuficiente ({discardedValue}/{CurrentEnemy.CurrentAttack}). Selecione mais cartas.";
            return new ActionResult(false, new GameAnimationEvent(AnimationKind.InvalidMove, "", "#E76F51"));
        }

        string actor = CurrentPlayer.Name;
        string discardedNames = string.Join(", ", selected.Select(c => c.DisplayName));

        foreach (var card in selected)
        {
            CurrentPlayer.Hand.Remove(card);
            DiscardPile.Add(card);
        }

        bool turnChanged = false;
        if (IsMultiplayer)
        {
            AdvanceTurn();
            turnChanged = true;
        }

        Phase = GamePhase.PlayerAttack;
        string nextMsg = IsMultiplayer ? $" Vez de {CurrentPlayer!.Name}." : " Sua vez!";
        RecordLog($"{actor} descartou {discardedNames} ({discardedValue}) para absorver {CurrentEnemy.CurrentAttack}.{nextMsg}");
        bool ended = CheckCurrentPlayerCannotAct();

        return new ActionResult(
            true,
            new GameAnimationEvent(AnimationKind.PlayerDefended, "🛡 ABSORVIDO", "#2A9D8F"),
            TurnChanged: turnChanged,
            MatchEnded: ended);
    }

    public ActionResult UseSoloJester()
    {
        if (!IsSolo || JestersRemaining <= 0 || Phase is GamePhase.Victory or GamePhase.Defeat || CurrentPlayer is null)
            return new ActionResult(false);

        JestersRemaining--;
        DiscardPile.AddRange(CurrentPlayer.Hand);
        CurrentPlayer.Hand.Clear();
        int drawn = DrawForPlayer(CurrentPlayer, MaxHandSize);

        RecordLog($"🃏 Bobo da Corte usado! Mão renovada com {drawn} cartas ({JestersRemaining} restantes).");

        bool ended = Phase == GamePhase.EnemyCounterAttack
            ? CheckCounterAttackDefeat()
            : CheckCurrentPlayerCannotAct();

        return new ActionResult(
            true,
            new GameAnimationEvent(AnimationKind.JesterPlayed, "🃏 MÃO RENOVADA!", "#F4A261"),
            MatchEnded: ended);
    }

    private void AdvanceTurn()
    {
        CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;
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

    private int DrawCardsClockwise(int count)
    {
        int drawn = 0;
        int idx = CurrentPlayerIndex;
        int fullStreak = 0;

        while (drawn < count && TavernDeck.Count > 0 && fullStreak < Players.Count)
        {
            var player = Players[idx];
            if (player.Hand.Count < MaxHandSize)
            {
                var top = TavernDeck[0];
                TavernDeck.RemoveAt(0);
                player.Hand.Add(top);
                drawn++;
                fullStreak = 0;
            } else
            {
                fullStreak++;
            }

            idx = (idx + 1) % Players.Count;
        }
        return drawn;
    }

    private int DrawForPlayer(PlayerState player, int count)
    {
        int drawn = 0;
        while (drawn < count && player.Hand.Count < MaxHandSize && TavernDeck.Count > 0)
        {
            var top = TavernDeck[0];
            TavernDeck.RemoveAt(0);
            player.Hand.Add(top);
            drawn++;
        }
        return drawn;
    }

    private bool CheckCurrentPlayerCannotAct()
    {
        if (CurrentPlayer is null || Phase is GamePhase.Victory or GamePhase.Defeat)
            return false;

        if (CurrentPlayer.Hand.Count > 0)
            return false;

        if (IsSolo && JestersRemaining > 0)
            return false;

        if (IsMultiplayer && CanYield)
            return false;

        Phase = GamePhase.Defeat;
        RecordLog($"Derrota! {CurrentPlayer.Name} ficou sem cartas e sem jogadas possíveis.");
        return true;
    }

    private bool CheckCounterAttackDefeat()
    {
        if (CurrentEnemy is null || CurrentPlayer is null)
            return false;

        int maxDefense = CurrentPlayer.Hand.Sum(c => c.Value);
        if (maxDefense < CurrentEnemy.CurrentAttack)
        {
            if (IsSolo && JestersRemaining > 0)
            {
                LastLog = $"Mão insuficiente ({maxDefense}/{CurrentEnemy.CurrentAttack}). Use um Bobo da Corte para sobreviver!";
                return false;
            }

            Phase = GamePhase.Defeat;
            RecordLog($"Derrota! {CurrentPlayer.Name} só tem {maxDefense} na mão para {CurrentEnemy.CurrentAttack} de dano.");
            return true;
        }
        return false;
    }

    public static string GetMedalLabel(VictoryMedal medal) => medal switch
    {
        VictoryMedal.Gold => "🥇 OURO",
        VictoryMedal.Silver => "🥈 PRATA",
        VictoryMedal.Bronze => "🥉 BRONZE",
        _ => ""
    };

    private static CardDto ToDto(Card c) => new(c.Suit, c.Rank);

    private static Card FromDto(CardDto dto) => new(dto.Suit, dto.Rank);

    private static List<Card> CreateCardsByRank(Rank rank) =>
        SuitHelper.StandardSuits.Select(s => new Card(s, rank)).ToList();

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}