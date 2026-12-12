using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(menuName = "Gambling Tower/Configuration")]
public class CasinoConfig : ScriptableObject
{
    public CasinoFloor[] games = new CasinoFloor[0];
    public TowerSettings story = new TowerSettings();
    public CasinoTexts texts = new CasinoTexts();

    public void Validate()
    {
        if (games == null || games.Length == 0) throw new InvalidOperationException("Ajoute au moins un jeu à la configuration.");
        var seen = new HashSet<CasinoFloor>();
        foreach (var game in games)
        {
            if (game == null || !seen.Add(game)) throw new InvalidOperationException("La liste contient un jeu vide ou en double.");
            if (float.IsNaN(game.drawWeight) || float.IsInfinity(game.drawWeight) || game.drawWeight < 0)
                throw new InvalidOperationException("Les poids de tirage doivent être des nombres positifs ou nuls.");
            if (!Enum.IsDefined(typeof(CasinoGame), game.game)) throw new InvalidOperationException("Type de jeu inconnu.");
            if (game.settings == null) throw new InvalidOperationException("Les règles du jeu sont manquantes.");
            game.settings.Validate(game.game);
        }
        if (!games.Any(g => g.available && g.drawWeight > 0))
            throw new InvalidOperationException("Active au moins un jeu avec un poids supérieur à zéro.");
        if (texts == null || texts.pokerHands == null || texts.pokerHands.Length != 9)
            throw new InvalidOperationException("Les neuf noms de combinaisons de poker sont requis.");
    }

    public CasinoFloor PickNext(System.Random random, CasinoFloor previous)
    {
        Validate();
        var choices = games.Where(g => g.available && g.drawWeight > 0 && g != previous).ToArray();
        if (choices.Length == 0) choices = games.Where(g => g.available && g.drawWeight > 0).ToArray();
        var roll = random.NextDouble() * choices.Sum(g => (double)g.drawWeight);
        foreach (var choice in choices)
        {
            if (roll < choice.drawWeight) return choice;
            roll -= choice.drawWeight;
        }
        return choices[choices.Length - 1];
    }
}

[Serializable]
public class CasinoTexts
{
    public string start = "Commencer";
    public string resume = "Reprendre";
    public string retry = "Rejouer";
    public string next = "Jeu suivant";
    public string menu = "Menu";
    public string rules = "Règles";
    public string dialogueAction = "Parler";
    public string continueAction = "Continuer";
    public string drawCards = "Tirer les cartes";
    public string exchange = "Échanger et comparer";
    public string pass = "Passer";
    public string player = "Vous";
    public string opponent = "Croupière";
    public string remainingAttempts = "Essais restants";
    public string pairs = "Paires";
    public string won = "Gagné !";
    public string lost = "Perdu.";
    public string tied = "Égalité.";
    public string chooseCard = "Choisissez une carte.";
    public string choosePair = "Retrouvez les paires.";
    public string match = "Une paire trouvée !";
    public string mismatch = "Cartes différentes. Mémorisez-les, puis continuez.";
    public string pokerInstruction = "Sélectionnez les cartes à échanger, puis comparez les mains.";
    public string drawInstruction = "Tirez une carte chacun. La plus forte remporte le pli.";
    public string presidentInstruction = "Posez une carte plus forte ou passez.";
    public string opponentPassed = "La croupière passe. Vous avez la main.";
    public string invalidMove = "Ce coup n'est pas autorisé.";
    public string rouletteInstruction = "Choisissez votre pari.";
    public string rouletteResult = "Numéro sorti";
    public string even = "Pair";
    public string odd = "Impair";
    public string zero = "Zéro";
    public string hiddenCard = "?";
    public string selected = "Sélectionnée";
    public string configurationError = "Configuration à corriger";
    public string[] pokerHands = { "Carte haute", "Paire", "Deux paires", "Brelan", "Quinte", "Couleur", "Full", "Carré", "Quinte flush" };
}
