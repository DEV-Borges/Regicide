using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Regicide.Models;
using Regicide.Services;

namespace Regicide.ViewModels;

public partial class GameViewModel : ObservableObject
{
    private readonly RegicideEngine _engine;
    private readonly GameSaveService _saveService;
    private readonly StatsService _statsService;
    private readonly SoundService _soundService;
    private GameStats _stats;

    public event Func<GameAnimationEvent, Task>? AnimationRequested;

    public ObservableCollection<CardViewModel> Hand { get; } = [];
    public ObservableCollection<CardViewModel> PlayedCards { get; } = [];
    public ObservableCollection<string> History { get; } = [];
    public ObservableCollection<PlayerChoiceViewModel> JesterTargets { get; } = [];

    // Overlays
    [ObservableProperty] private bool _isMenuVisible = true;

    [ObservableProperty] private bool _isHistoryVisible = false;
    [ObservableProperty] private bool _isStatsVisible = false;
    [ObservableProperty] private bool _isRulesVisible = false;
    [ObservableProperty] private bool _isTurnTransitionVisible = false;
    [ObservableProperty] private bool _isJesterTargetVisible = false;

    // Áudio
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SoundIcon))]
    [NotifyPropertyChangedFor(nameof(SoundMenuText))]
    private bool _isSoundEnabled;

    public string SoundIcon => IsSoundEnabled ? "🔊" : "🔇";
    public string SoundMenuText => IsSoundEnabled ? "🔊 Som: Ligado" : "🔇 Som: Mudo";

    // Menu e Modo
    [ObservableProperty] private bool _canContinue = false;

    [ObservableProperty] private string _continueButtonText = "Continuar";
    [ObservableProperty] private int _selectedPlayerCount = 1;
    [ObservableProperty] private string _modeDescription = "";
    [ObservableProperty] private Color _players1Bg = Color.FromArgb("#2A9D8F");
    [ObservableProperty] private Color _players2Bg = Color.FromArgb("#2A3D37");
    [ObservableProperty] private Color _players3Bg = Color.FromArgb("#2A3D37");
    [ObservableProperty] private Color _players4Bg = Color.FromArgb("#2A3D37");

    // Multiplayer e Transição
    [ObservableProperty] private bool _isSolo = true;

    [ObservableProperty] private bool _isMultiplayer = false;
    [ObservableProperty] private string _activePlayerBanner = "";
    [ObservableProperty] private string _otherPlayersSummary = "";
    [ObservableProperty] private string _turnTransitionTitle = "";
    [ObservableProperty] private string _turnTransitionSubtitle = "";
    [ObservableProperty] private bool _canYield = false;

    // Opacidade da legenda de naipes
    [ObservableProperty] private double _heartsOpacity = 1.0;

    [ObservableProperty] private double _diamondsOpacity = 1.0;
    [ObservableProperty] private double _spadesOpacity = 1.0;
    [ObservableProperty] private double _clubsOpacity = 1.0;

    // Estado e Arte do Inimigo
    [ObservableProperty] private string _enemyRankName = "";

    [ObservableProperty] private string _enemyRankBadge = "";
    [ObservableProperty] private string _enemySuitSymbol = "";
    [ObservableProperty] private Color _enemyColor = Colors.White;
    [ObservableProperty] private Color _enemyFrameColor = Color.FromArgb("#D4AF37");
    [ObservableProperty] private Color _enemyCrownColor = Color.FromArgb("#FFD166");
    [ObservableProperty] private double _enemyHpProgress = 1.0;
    [ObservableProperty] private string _enemyHpText = "";
    [ObservableProperty] private string _enemyAttackText = "";
    [ObservableProperty] private string _enemyShieldText = "";
    [ObservableProperty] private string _enemyImmunity = "";

    // Tabuleiro
    [ObservableProperty] private string _deckCounters = "";

    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private string _actionButtonText = "Atacar";
    [ObservableProperty] private bool _canAct = true;
    [ObservableProperty] private bool _canUseJester = true;
    [ObservableProperty] private int _jestersRemaining;
    [ObservableProperty] private bool _hasPlayedCards = false;

    // Estatísticas
    [ObservableProperty] private int _statGold;

    [ObservableProperty] private int _statSilver;
    [ObservableProperty] private int _statBronze;
    [ObservableProperty] private int _statSoloLosses;
    [ObservableProperty] private int _statMultiWins;
    [ObservableProperty] private int _statMultiLosses;
    [ObservableProperty] private int _statEnemiesDefeated;
    [ObservableProperty] private int _statExactKills;
    [ObservableProperty] private string _statWinRate = "0%";

    public GameViewModel(
        RegicideEngine engine,
        GameSaveService saveService,
        StatsService statsService,
        SoundService soundService)
    {
        _engine = engine;
        _saveService = saveService;
        _statsService = statsService;
        _soundService = soundService;

        IsSoundEnabled = _soundService.IsEnabled;
        _stats = _statsService.Load();
        SyncStatsUI();
        SelectPlayerCount("1");

        var saved = _saveService.Load();
        if (saved is not null
            && saved.Phase is GamePhase.PlayerAttack or GamePhase.EnemyCounterAttack or GamePhase.ChoosingJesterTarget
            && _engine.RestoreSnapshot(saved))
        {
            CanContinue = true;
            ContinueButtonText = _engine.IsSolo ? "Continuar (Solo)" : $"Continuar ({_engine.PlayerCount}J)";
            SyncState();
        }
    }

    [RelayCommand]
    private void ToggleSound()
    {
        IsSoundEnabled = !IsSoundEnabled;
        _soundService.IsEnabled = IsSoundEnabled;
        if (IsSoundEnabled)
            _soundService.Play(SoundEffect.CardSelect);
    }

    [RelayCommand]
    private void SelectPlayerCount(string countStr)
    {
        if (!int.TryParse(countStr, out int count))
            return;
        SelectedPlayerCount = Math.Clamp(count, 1, 4);
        _soundService.Play(SoundEffect.CardSelect);

        var active = Color.FromArgb("#2A9D8F");
        var inactive = Color.FromArgb("#2A3D37");
        Players1Bg = SelectedPlayerCount == 1 ? active : inactive;
        Players2Bg = SelectedPlayerCount == 2 ? active : inactive;
        Players3Bg = SelectedPlayerCount == 3 ? active : inactive;
        Players4Bg = SelectedPlayerCount == 4 ? active : inactive;

        ModeDescription = SelectedPlayerCount switch
        {
            1 => "Solo • 8 cartas • 2 Bobos (Ouro / Prata / Bronze)",
            2 => "2 Jogadores • 7 cartas cada • 0 Bobos",
            3 => "3 Jogadores • 6 cartas cada • 1 Bobo no baralho",
            _ => "4 Jogadores • 5 cartas cada • 2 Bobos no baralho"
        };
    }

    [RelayCommand]
    private void OpenMenu()
    {
        IsHistoryVisible = false;
        IsStatsVisible = false;
        IsRulesVisible = false;
        IsMenuVisible = true;
    }

    [RelayCommand]
    private void ContinueGame()
    {
        if (!CanContinue)
            return;
        IsMenuVisible = false;
        if (_engine.IsMultiplayer && _engine.Phase != GamePhase.ChoosingJesterTarget)
            ShowTurnPrivacyScreen();
    }

    [RelayCommand]
    private void ToggleHistory() => IsHistoryVisible = !IsHistoryVisible;

    [RelayCommand]
    private void OpenRules() => IsRulesVisible = true;

    [RelayCommand]
    private void CloseRules() => IsRulesVisible = false;

    [RelayCommand]
    private void OpenStats()
    {
        SyncStatsUI();
        IsStatsVisible = true;
    }

    [RelayCommand]
    private void CloseStats() => IsStatsVisible = false;

    [RelayCommand]
    private void ResetStats()
    {
        _stats = _statsService.Reset();
        SyncStatsUI();
    }

    [RelayCommand]
    private void StartNewGame()
    {
        _engine.StartNewGame(SelectedPlayerCount);
        CanContinue = true;
        ContinueButtonText = _engine.IsSolo ? "Continuar (Solo)" : $"Continuar ({_engine.PlayerCount}J)";
        IsMenuVisible = false;
        IsHistoryVisible = false;
        IsStatsVisible = false;
        IsRulesVisible = false;

        _soundService.Play(SoundEffect.CardSelect);
        PersistProgress();
        SyncState();

        if (_engine.IsMultiplayer)
            ShowTurnPrivacyScreen();
    }

    [RelayCommand]
    private void RevealCurrentPlayerHand()
    {
        IsTurnTransitionVisible = false;
        _soundService.Play(SoundEffect.CardSelect);
    }

    [RelayCommand]
    private void ExitGame()
    {
        PersistProgress();
        Application.Current?.Quit();
    }

    private void ToggleCard(CardViewModel cardVm)
    {
        if (_engine.Phase is GamePhase.Victory or GamePhase.Defeat or GamePhase.ChoosingJesterTarget)
            return;

        cardVm.IsSelected = !cardVm.IsSelected;
        _soundService.Play(SoundEffect.CardSelect);
        UpdateActionLabel();
    }

    [RelayCommand]
    private async Task ConfirmAction()
    {
        var selected = Hand.Where(c => c.IsSelected).Select(c => c.Card).ToList();

        ActionResult result = _engine.Phase switch
        {
            GamePhase.PlayerAttack => _engine.PlayCards(selected),
            GamePhase.EnemyCounterAttack => _engine.DiscardForDamage(selected),
            _ => new ActionResult(false)
        };

        await ProcessActionResultAsync(result);
    }

    [RelayCommand]
    private async Task YieldTurn()
    {
        var result = _engine.YieldTurn();
        await ProcessActionResultAsync(result);
    }

    [RelayCommand]
    private async Task UseJester()
    {
        var result = _engine.UseSoloJester();
        await ProcessActionResultAsync(result);
    }

    private async void SelectJesterTarget(int playerIndex)
    {
        var result = _engine.ChooseJesterTarget(playerIndex);
        await ProcessActionResultAsync(result);
    }

    public void PlayCounterAttackSound() => _soundService.Play(SoundEffect.EnemyCounterAttack);

    private async Task ProcessActionResultAsync(ActionResult result)
    {
        if (result.Success)
        {
            RecordStatsIfNeeded(result);
            PersistProgress();
        }

        SyncState();
        PlaySoundForResult(result);

        if (result.Animation is { } anim && AnimationRequested is not null)
            await AnimationRequested.Invoke(anim);

        if (result.Success && result.TurnChanged && _engine.IsMultiplayer && !result.MatchEnded)
            ShowTurnPrivacyScreen();
    }

    private void PlaySoundForResult(ActionResult result)
    {
        if (result.MatchEnded)
        {
            _soundService.Play(_engine.Phase == GamePhase.Victory ? SoundEffect.Victory : SoundEffect.Defeat);
            return;
        }

        if (result.Animation is not { } anim)
            return;

        switch (anim.Kind)
        {
            case AnimationKind.EnemyExactKill:
                _soundService.Play(SoundEffect.ExactKill);
                break;

            case AnimationKind.EnemyDefeated:
                _soundService.Play(SoundEffect.EnemyDefeated);
                break;

            case AnimationKind.EnemyHit:
                if (anim.FloatingText.Contains("♣"))
                    _soundService.Play(SoundEffect.ClubsCritical);
                else if (anim.FloatingText.Contains("🛡"))
                    _soundService.Play(SoundEffect.Shield);
                else
                    _soundService.Play(SoundEffect.Attack);
                break;

            case AnimationKind.EnemyCounterAttack:
                _soundService.Play(SoundEffect.EnemyCounterAttack);
                break;

            case AnimationKind.PlayerDefended:
                _soundService.Play(SoundEffect.Shield);
                break;

            case AnimationKind.JesterPlayed:
                _soundService.Play(SoundEffect.Jester);
                break;

            case AnimationKind.InvalidMove:
                _soundService.Play(SoundEffect.InvalidMove);
                break;
        }
    }

    private void RecordStatsIfNeeded(ActionResult result)
    {
        bool statsChanged = false;

        if (result.EnemyDefeated)
        {
            _stats.TotalEnemiesDefeated++;
            if (result.ExactKill)
                _stats.TotalExactKills++;
            statsChanged = true;
        }

        if (result.MatchEnded)
        {
            if (_engine.Phase == GamePhase.Victory)
            {
                if (_engine.IsSolo)
                {
                    switch (_engine.CurrentVictoryMedal)
                    {
                        case VictoryMedal.Gold:
                            _stats.SoloGoldWins++;
                            break;

                        case VictoryMedal.Silver:
                            _stats.SoloSilverWins++;
                            break;

                        case VictoryMedal.Bronze:
                            _stats.SoloBronzeWins++;
                            break;
                    }
                } else
                {
                    _stats.MultiWins++;
                }
            } else if (_engine.Phase == GamePhase.Defeat)
            {
                if (_engine.IsSolo)
                    _stats.SoloLosses++;
                else
                    _stats.MultiLosses++;
            }
            statsChanged = true;
        }

        if (statsChanged)
        {
            _statsService.Save(_stats);
            SyncStatsUI();
        }
    }

    private void ShowTurnPrivacyScreen()
    {
        if (_engine.CurrentPlayer is null)
            return;
        TurnTransitionTitle = $"Vez de {_engine.CurrentPlayer.Name}";
        TurnTransitionSubtitle = "Passe o dispositivo para este jogador antes de revelar as cartas.";
        IsTurnTransitionVisible = true;
    }

    private void PersistProgress()
    {
        if (_engine.Phase is GamePhase.Victory or GamePhase.Defeat)
        {
            _saveService.DeleteSave();
            CanContinue = false;
            ContinueButtonText = "Continuar";
        } else if (_engine.CurrentEnemy is not null)
        {
            _saveService.Save(_engine.ExportSnapshot());
            CanContinue = true;
            ContinueButtonText = _engine.IsSolo ? "Continuar (Solo)" : $"Continuar ({_engine.PlayerCount}J)";
        }
    }

    private void SyncState()
    {
        IsSolo = _engine.IsSolo;
        IsMultiplayer = _engine.IsMultiplayer;

        Hand.Clear();
        foreach (var card in _engine.Hand.OrderBy(c => c.Value).ThenBy(c => c.Suit))
            Hand.Add(new CardViewModel(card, ToggleCard));

        PlayedCards.Clear();
        foreach (var card in _engine.PlayedOnTable)
            PlayedCards.Add(new CardViewModel(card));
        HasPlayedCards = PlayedCards.Count > 0;

        History.Clear();
        foreach (var entry in _engine.ActionHistory)
            History.Add(entry);

        IsJesterTargetVisible = _engine.Phase == GamePhase.ChoosingJesterTarget;
        if (IsJesterTargetVisible)
        {
            JesterTargets.Clear();
            foreach (var p in _engine.Players)
                JesterTargets.Add(new PlayerChoiceViewModel(p.Index, $"{p.Name} ({p.Hand.Count}/{_engine.MaxHandSize} cartas)", SelectJesterTarget));
        }

        if (_engine.CurrentPlayer is { } current)
        {
            ActivePlayerBanner = $"{current.Name} ({current.Hand.Count}/{_engine.MaxHandSize})";
            OtherPlayersSummary = string.Join("  •  ",
                _engine.Players
                    .Where(p => p.Index != current.Index)
                    .Select(p => $"{p.Name}: {p.Hand.Count}"));
        }

        if (_engine.CurrentEnemy is { } enemy)
        {
            string rankPt = enemy.Card.Rank switch
            {
                Rank.Jack => "VALETE",
                Rank.Queen => "RAINHA",
                Rank.King => "REI",
                _ => ""
            };
            string suitPt = enemy.Card.Suit switch
            {
                Suit.Hearts => "COPAS",
                Suit.Diamonds => "OUROS",
                Suit.Spades => "ESPADAS",
                Suit.Clubs => "PAUS",
                _ => ""
            };

            EnemyRankName = $"{rankPt} DE {suitPt}";
            EnemyRankBadge = enemy.Card.RankLabel;
            EnemySuitSymbol = enemy.Card.SuitSymbol;
            EnemyColor = enemy.Card.IsRed ? Color.FromArgb("#FF6B6B") : Color.FromArgb("#F8F9FA");

            (EnemyFrameColor, EnemyCrownColor) = enemy.Card.Rank switch
            {
                Rank.King => (Color.FromArgb("#D4AF37"), Color.FromArgb("#FFD166")),
                Rank.Queen => (Color.FromArgb("#B8C5D0"), Color.FromArgb("#E2ECF5")),
                _ => (Color.FromArgb("#C88A55"), Color.FromArgb("#E5A973"))
            };

            EnemyHpProgress = enemy.MaxHealth > 0 ? (double)enemy.RemainingHealth / enemy.MaxHealth : 0;
            EnemyHpText = $"{enemy.RemainingHealth} / {enemy.MaxHealth}";
            EnemyAttackText = enemy.CurrentAttack.ToString();
            EnemyShieldText = enemy.Shield.ToString();
            EnemyImmunity = enemy.IsImmunityCancelled
                ? "Imunidade cancelada (🃏)"
                : $"Imune a {enemy.Card.SuitSymbol}";

            HeartsOpacity = enemy.IsImmuneTo(Suit.Hearts) ? 0.35 : 1.0;
            DiamondsOpacity = enemy.IsImmuneTo(Suit.Diamonds) ? 0.35 : 1.0;
            SpadesOpacity = enemy.IsImmuneTo(Suit.Spades) ? 0.35 : 1.0;
            ClubsOpacity = enemy.IsImmuneTo(Suit.Clubs) ? 0.35 : 1.0;
        }

        DeckCounters = $"Castelo: {_engine.CastleDeck.Count}  •  Taverna: {_engine.TavernDeck.Count}  •  Descarte: {_engine.DiscardPile.Count}";
        StatusMessage = _engine.LastLog;
        JestersRemaining = _engine.JestersRemaining;
        CanAct = _engine.Phase is GamePhase.PlayerAttack or GamePhase.EnemyCounterAttack;
        CanUseJester = IsSolo && CanAct && _engine.JestersRemaining > 0;
        CanYield = _engine.CanYield;

        UpdateActionLabel();
    }

    private void SyncStatsUI()
    {
        StatGold = _stats.SoloGoldWins;
        StatSilver = _stats.SoloSilverWins;
        StatBronze = _stats.SoloBronzeWins;
        StatSoloLosses = _stats.SoloLosses;
        StatMultiWins = _stats.MultiWins;
        StatMultiLosses = _stats.MultiLosses;
        StatEnemiesDefeated = _stats.TotalEnemiesDefeated;
        StatExactKills = _stats.TotalExactKills;
        StatWinRate = _stats.WinRateText;
    }

    private void UpdateActionLabel()
    {
        int sum = Hand.Where(c => c.IsSelected).Sum(c => c.Value);
        ActionButtonText = _engine.Phase switch
        {
            GamePhase.PlayerAttack => sum > 0 ? $"Atacar ({sum})" : "Atacar",
            GamePhase.EnemyCounterAttack => $"Descartar ({sum}/{_engine.CurrentEnemy?.CurrentAttack})",
            GamePhase.ChoosingJesterTarget => "Escolha o próximo jogador",
            _ => "Partida Encerrada"
        };
    }
}