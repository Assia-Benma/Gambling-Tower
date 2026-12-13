using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class TowerReward
{
    [HideInInspector] public string id;
    public Texture2D art;
    public string french,english;
    [TextArea(2,5)] public string descriptionFr,descriptionEn;
    public string Description
    {
        get
        {
            string local=GameLocale.French?descriptionFr:descriptionEn;
            return string.IsNullOrWhiteSpace(local)?(GameLocale.French?descriptionEn:descriptionFr):local;
        }
    }
    [Min(0)] public int weight=1;
    public string Title=>GameLocale.French?french:english;
}

[CreateAssetMenu(menuName = "Gambling Tower/Configuration")]
public class CasinoConfig : ScriptableObject
{
    public CasinoFloor[] games = new CasinoFloor[0];
    public TowerSettings story = new TowerSettings();
    public TowerReward[] rewards=Array.Empty<TowerReward>();
    public double RewardWeight=>rewards.Sum(item=>item.art?Math.Max(0d,item.weight):0d);

    public TowerReward PickReward(double roll)
    {
        double ticket=roll*RewardWeight;
        foreach(var item in rewards)
            if(item.art && item.weight>0 && (ticket-=item.weight)<0)return item;
        return null;
    }

    public CasinoTexts texts = new CasinoTexts();

    public string NameOf(CasinoFloor floor) => string.IsNullOrWhiteSpace(floor.displayName)
        ? story.stages[(int)floor.game].title : floor.displayName;

    public void Validate()
    {
        if (games == null || games.Length == 0) throw new InvalidOperationException("Ajoute au moins un jeu à la configuration.");
        var seen = new HashSet<CasinoGame>();
        foreach (var game in games)
        {
            if (game == null || !seen.Add(game.game)) throw new InvalidOperationException("La liste contient un jeu vide ou en double.");
            if (float.IsNaN(game.drawWeight) || float.IsInfinity(game.drawWeight) || game.drawWeight < 0)
                throw new InvalidOperationException("Les poids de tirage doivent être des nombres positifs ou nuls.");
            if (!Enum.IsDefined(typeof(CasinoGame), game.game)) throw new InvalidOperationException("Type de jeu inconnu.");
            if (game.settings == null) throw new InvalidOperationException("Les règles du jeu sont manquantes.");
            game.settings.Validate(game.game);
        }
        if (story == null || story.stages?.Length != 11 || story.voices?.Length != 11 ||
            story.horseNames?.Length != 3 || story.reelLabels == null || story.reelLabels.Length < Math.Max(3,story.symbols))
            throw new InvalidOperationException("Vérifie les onze jeux, leurs voix et les symboles de la machine.");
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
