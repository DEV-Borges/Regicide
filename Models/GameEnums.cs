using System;
using System.Collections.Generic;
using System.Text;

namespace Regicide.Models;

public enum Suit
{
    Hearts,   // Copas: Cura (devolve do descarte para o fundo da Taverna)
    Diamonds, // Ouros: Compra cartas
    Spades,   // Espadas: Escudo (reduz ataque do inimigo)
    Clubs     // Paus: Dano dobrado
}

public enum Rank
{
    Ace = 1,
    Two = 2, Three = 3, Four = 4, Five = 5,
    Six = 6, Seven = 7, Eight = 8, Nine = 9, Ten = 10,
    Jack = 11, Queen = 12, King = 13
}

public enum GamePhase
{
    PlayerAttack,       // Passo 1: Escolher carta(s) para atacar
    EnemyCounterAttack, // Passo 4: Descartar cartas para absorver dano
    Victory,
    Defeat
}