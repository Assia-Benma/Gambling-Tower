using System;
using UnityEngine;

[Serializable]
public class TowerStage
{
    public string title;
    [TextArea] public string welcome, defeat, victory;
    [Range(0,100)] public int chance;
    [Range(0,100)] public int angerFloor;
    [Range(0,100)] public int breakdown;
    [Min(1)] public int stake;
    public Texture2D backdrop;
    public Color tint = Color.white;
    public TowerStage(string name,int cost,int anger,int odds,string line,string loss,string win)
    {
        title=name; stake=cost; angerFloor=anger; chance=odds;
        breakdown=anger switch {33=>45,51=>58,63=>70,>=85=>anger,_=>anger+6};
        welcome=line; defeat=loss; victory=win;
    }
}

[Serializable]
public class TowerSettings
{
    [Min(1)] public int initialCash=500;
    [Min(1)] public int credit=100;
    [Range(0,25)] public int retryBonus=5, perfectAnger=5, lossAnger=4;
    [Range(0,1)] public float shake=0.65f;
    [TextArea] public string headline="Un onzième étage ? La direction dément.";
    [TextArea] public string article="La tour n'a que dix étages. Pourtant, un objet mystère serait à gagner sur le toit. Notre envoyé spécial a reçu 500 $ et une invitation à jouer. Depuis, plus de nouvelles.";
    [TextArea] public string ending="Elle a tout misé. Les murs, la caisse, même le plafond. Dans le silence, quelque chose brille à tes pieds.";
    public Texture2D expressions, portrait, player, scenery, table;
    [Range(1,11)] public int mysteryFloor=8;
    [Min(0)] public int mysteryBalance=360;
    public string[] faces={"Neutre","Sourire","Provocation","Colère","Tristesse"};
    public string[] faceHints={
        "Je garde mon sérieux.",
        "Un petit sourire en coin.",
        "Alors, on perd son calme ?",
        "Moi aussi, je peux m’énerver !",
        "Une petite larme pour la route…"
    };
    public int[] power={2,4,9,7,3};
    public string[] reactions={"J’ai HORREUR de ce genre de truc !","Tu te crois marrant à faire ça ???","C’est pas comme ça que tu vas gagner, moi je te le dis ! Grrr…","Mais arrête à la fin ! Ça en devient ridicule !!!","Si tu refais ça, je vais te TUER !!!"};
    public string[] introduction={
        "Bienvenue à la Gambling Tower ! Dix étages, dix défis. Et tout en haut, la richesse et la gloire !",
        "Je suis ta croupière. Je t’accompagnerai à chaque table. Oui, même si tu prends l’ascenseur avant moi.",
        "Ici, on peut tout miser. En revanche, je tiens à ce qu’on me témoigne un TRÈS grand respect. Ce petit sourire, là…",
        "Première visite ? On commence en douceur. Un petit Memory, ça te dit ?"
    };
    public string[] departures={
        "Bravo ! Je t’invite à rejoindre l’ascenseur. On se retrouve en haut :P",
        "À ce que je vois, nous avons un petit chanceux ! Allez, prochain étage !",
        "Tu connais la chanson ! Monte.",
        "Monte. Je connais un raccourci, on se retrouve là-haut.",
        "Je n’avais jamais vu un joueur pareil. Tu connais la direction…",
        "Prépare-toi à ce que je te réserve en haut.",
        "Je viens de jeter la clé. POURQUOI cette porte s’ouvre encore ?",
        "Qui a donné l’ordre à l’ascenseur de monter tout seul ?",
        "Dernier arrêt. Après ça, il n’y a RIEN.",
        "JE T’AI DIT QU’IL N’Y AVAIT QUE DIX ÉTAGES !"
    };
    [Header("Somme onze / course / défis / machine / toit")]
    [Range(8,18)] public int diceTarget=11;
    [Range(2,20)] public float sprintSeconds=3.5f;
    [Range(1,12)] public int sprintGoal=6;
    [Range(2,6)] public int symbols=4;
    [Header("Parcours • numéros de jeux séparés par des virgules, groupes séparés par |")]
    public string route="1|2,3,4,5,6,7|8,9|10|11";
    public bool shuffle=true, tutorialHint=true;
    public int seed;
    [Range(0,40)] public int stakeVariation=12;
    [Range(0,3)] public int diceVariation=0;
    [Range(0,100)] public int maxBias=35;
    [Range(0,3)] public int freeSpins=1;
    [Range(1,5)] public int strikes=2;
    [Range(0,5)] public int rageBonus=1;
    [Range(410,485)] public int upperHeight=451;
    public string liftLine="Monte. Je connais un raccourci, on se retrouve là-haut.";
    public string paperName="La Gazette de la Tour";
    public string startLabel="Nouvelle partie", resumeLabel="Continuer l’ascension", exitLabel="Quitter";
    public string[] horseNames={"Rubis","Pistache","Nuage"};
    public string[] reelLabels={"7","BAR","$","A","K","11"};
    [Header("Répliques contextuelles • séparer les variantes avec |")]
    [TextArea] public string matched="Une paire. Tu as de la mémoire.|Tu les as reconnues à la tranche ?|J’aurais dû les mélanger davantage.";
    [TextArea] public string missed="Garde leurs places en tête.|Là, je les reprends.|Deux étrangères. On les retourne ?";
    [TextArea] public string ahead="Tu es devant. Pour l’instant.|Encore un pli comme ça et je déménage.|Tu commences à m’inquiéter.";
    [TextArea] public string behind="Je reprends la main.|Tu regardes le score ? Moi, oui.|Il me plaît bien, ce pli.";
    [TextArea] public string reroll="Le frein avance d’un ou deux crans. Choisis un rouleau.|Un seul levier. Il avancera d’un ou deux signes.";
    [TextArea] public string invalidClause="Relis la clause avant de signer !|Non. Je raye ta signature.|Un verrou de plus et je perds le nord.";
    [TextArea] public string draw="Égalité. Reprends ta mise.|Personne ne gagne. On recommence ?";
    public string dealerName="La croupière";
    [Range(15,120)] public int lettersPerSecond=52;
    [Range(3,25)] public float chatterDelay=7;
    public string[] actions={"Passer","Règles","Miser","Menu"};
    public TowerVoice[] voices=TowerVoice.Defaults();
    public TowerStage[] stages={
        new("Mémoire",25,0,18,"Bienvenue. Une paire pour commencer ?","Respire. Tu les as déjà vues.","Bien joué. Prends l’ascenseur."),
        new("Pouilleux",35,8,18,"Nouvel étage, nouvelle croupière. Évidemment.","La dame te va si bien.","Tu me laisses avec elle ?"),
        new("Roulette",50,16,18,"La roue ne ment jamais.","On relance ?","Qui a huilé cette roue ?"),
        new("Poker fermé",65,24,18,"Surtout, garde ton sérieux.","Tu as jeté la bonne carte.","Une manche de plus. Sans les manches."),
        new("Bataille",80,33,18,"Pas de stratégie. Rien que du talent.","Je garde le paquet.","C’est toi qui as mélangé ?"),
        new("Président",95,42,18,"Je préside. Tu obéis.","La séance est levée.","Destituée ? PAR TOI ?"),
        new("Onze sec",110,51,18,"J’ai perdu les cartes. J’ai trouvé un dé.","Le plafond, c’est le plafond.","Un dé à six faces. Six traîtres."),
        new("Course de chevaux",125,63,12,"Les paris sont ouverts !","Mon favori ! Enfin, je crois…","Il a coupé par le bar !"),
        new("Folie minute",140,74,12,"Je n’ai plus le temps pour une seule règle.","Tu as perdu le fil !","Tu suis encore ?!"),
        new("Jackpot en panne",155,85,18,"J’ai débranché le frein. Essaie toujours.","Même cassée elle marche !","Deux pareils… Même le frein me lâche !"),
        new("Boîte mystère",170,100,18,"Il reste un contrat à signer. Lis bien.","Il reste un morceau de toit ?","PRENDS TOUT !")
    };
}
