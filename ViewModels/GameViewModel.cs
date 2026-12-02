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

    public ObservableCollection<CardViewModel> Hand { get; } = [];
    public ObservableCollection<CardViewModel> PlayedCards { get; } = [];
    public ObservableCollection<string> History { get; } = [];

    // Overlays
    [ObservableProperty] private bool _isMenuVisible = true;

    [ObservableProperty] private bool _isHistoryVisible = false;
    [ObservableProperty] private bool _canContinue = false;

    // Opacidade da legenda de naipes
    [ObservableProperty] private double _heartsOpacity = 1.0;

    [ObservableProperty] private double _diamondsOpacity = 1.0;
    [ObservableProperty] private double _spadesOpacity = 1.0;
    [ObservableProperty] private double _clubsOpacity = 1.0;

    // Estado do Tabuleiro
    [ObservableProperty] private string _enemyTitle = "";

    [ObservableProperty] private Color _enemyColor = Colors.White;
    [ObservableProperty] private string _enemyStats = "";
    [ObservableProperty] private string _enemyImmunity = "";
    [ObservableProperty] private string _deckCounters = "";
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private string _actionButtonText = "Atacar";
    [ObservableProperty] private bool _canAct = true;
    [ObservableProperty] private bool _canUseJester = true;
    [ObservableProperty] private int _jestersRemaining;
    [ObservableProperty] private bool _hasPlayedCards = false;

    public GameViewModel(RegicideEngine engine, GameSaveService saveService)
    {
        _engine = engine;
        _saveService = saveService;

        // Carrega partida salva, se existir e estiver em andamento
        var saved = _saveService.Load();
        if (saved is not null && saved.Phase is GamePhase.PlayerAttack or GamePhase.EnemyCounterAttack)
        {
            _engine.RestoreSnapshot(saved);
            CanContinue = true;
            SyncState();
        }
    }

    [RelayCommand]
    private void OpenMenu()
    {
        IsHistoryVisible = false;
        IsMenuVisible = true;
    }

    [RelayCommand]
    private void ContinueGame()
    {
        if (CanContinue)
            IsMenuVisible = false;
    }

    [RelayCommand]
    private void ToggleHistory()
    {
        IsHistoryVisible = !IsHistoryVisible;
    }

    [RelayCommand]
    private void StartNewGame()
    {
        _engine.StartNewSoloGame();
        CanContinue = true;
        IsMenuVisible = false;
        IsHistoryVisible = false;
        PersistProgress();
        SyncState();
    }

    [RelayCommand]
    private void ExitGame()
    {
        PersistProgress();
        Application.Current?.Quit();
    }

    private void ToggleCard(CardViewModel cardVm)
    {
        if (_engine.Phase is GamePhase.Victory or GamePhase.Defeat)
            return;

        cardVm.IsSelected = !cardVm.IsSelected;
        UpdateActionLabel();
    }

    [RelayCommand]
    private void ConfirmAction()
    {
        var selected = Hand.Where(c => c.IsSelected).Select(c => c.Card).ToList();
        bool changed = false;

        if (_engine.Phase == GamePhase.PlayerAttack)
            changed = _engine.PlayCards(selected);
        else if (_engine.Phase == GamePhase.EnemyCounterAttack)
            changed = _engine.DiscardForDamage(selected);

        if (changed)
            PersistProgress();

        SyncState();
    }

    [RelayCommand]
    private void UseJester()
    {
        if (_engine.UseSoloJester())
        {
            PersistProgress();
            SyncState();
        }
    }

    private void PersistProgress()
    {
        if (_engine.Phase is GamePhase.Victory or GamePhase.Defeat)
        {
            _saveService.DeleteSave();
            CanContinue = false;
        } else if (_engine.CurrentEnemy is not null)
        {
            _saveService.Save(_engine.ExportSnapshot());
            CanContinue = true;
        }
    }

    private void SyncState()
    {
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

        if (_engine.CurrentEnemy is { } enemy)
        {
            EnemyTitle = enemy.Card.DisplayName;
            EnemyColor = enemy.Card.IsRed ? Colors.Crimson : Colors.White;
            EnemyStats = $"Vida: {enemy.RemainingHealth}/{enemy.MaxHealth}  |  Ataque: {enemy.CurrentAttack} (Escudo: {enemy.Shield})";
            EnemyImmunity = $"Imune a {enemy.Card.SuitSymbol}";

            HeartsOpacity = enemy.IsImmuneTo(Suit.Hearts) ? 0.35 : 1.0;
            DiamondsOpacity = enemy.IsImmuneTo(Suit.Diamonds) ? 0.35 : 1.0;
            SpadesOpacity = enemy.IsImmuneTo(Suit.Spades) ? 0.35 : 1.0;
            ClubsOpacity = enemy.IsImmuneTo(Suit.Clubs) ? 0.35 : 1.0;
        }

        DeckCounters = $"Castelo: {_engine.CastleDeck.Count}  •  Taverna: {_engine.TavernDeck.Count}  •  Descarte: {_engine.DiscardPile.Count}";
        StatusMessage = _engine.LastLog;
        JestersRemaining = _engine.JestersRemaining;
        CanAct = _engine.Phase is GamePhase.PlayerAttack or GamePhase.EnemyCounterAttack;
        CanUseJester = CanAct && _engine.JestersRemaining > 0;

        UpdateActionLabel();
    }

    private void UpdateActionLabel()
    {
        int sum = Hand.Where(c => c.IsSelected).Sum(c => c.Value);
        ActionButtonText = _engine.Phase switch
        {
            GamePhase.PlayerAttack => sum > 0 ? $"Atacar ({sum})" : "Atacar",
            GamePhase.EnemyCounterAttack => $"Descartar ({sum}/{_engine.CurrentEnemy?.CurrentAttack})",
            _ => "Partida Encerrada"
        };
    }
}