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
    public string prize="Le bouton du 11e";
    [TextArea] public string headline="Un onzième étage ? La direction dément.";
    [TextArea] public string article="La tour n'a que dix étages. Pourtant, le bouton d'ascenseur disparu hier serait à gagner sur le toit. Notre envoyé spécial a reçu 500 $ et une invitation à jouer. Depuis, plus de nouvelles.";
    [TextArea] public string ending="Elle a tout misé. Les murs, la caisse, même le plafond. Dans le silence, une dernière pièce roule à tes pieds. Le bouton manquant. Au dos, un mot gravé : REZ-DE-CHAUSSÉE.";
    public Texture2D expressions, portrait, player, scenery, table;
    public string[] faces={"Joie","Neutre","Colère","Sourire","Provoc","Triste"};
    public int[] power={4,2,5,7,9,3};
    public string[] reactions={"Ça te fait rire ?","Ce silence est insupportable.","On ne crie pas dans MON casino !","Je connais ce sourire.","Encore une grimace et je change les règles !","Tu veux que je te laisse gagner ?"};
    [Header("Somme onze / enchères / gobelets / machine / toit")]
    [Range(8,18)] public int diceTarget=11;
    [Range(1,5)] public int auctionWins=2, cupWins=2;
    [Range(2,6)] public int symbols=4;
    [Range(2,7)] public int roofLocks=3;
    [Header("Parcours • numéros de jeux séparés par des virgules, groupes séparés par |")]
    public string route="1|2,3,4,5,6,7|8,9|10|11";
    public bool shuffle=true, tutorialHint=true;
    public int seed;
    [Range(0,40)] public int stakeVariation=12;
    [Range(0,3)] public int diceVariation=1;
    [Range(0,100)] public int maxBias=35;
    [Range(0,3)] public int freeSpins=1;
    [Range(1,5)] public int strikes=2;
    [Range(0,5)] public int rageBonus=1;
    [Range(410,485)] public int upperHeight=451;
    public string liftLine="Monte. Je connais un raccourci, on se retrouve là-haut.";
    public string title="GAMBLING  TOWER", paperName="La Gazette de la Tour";
    public string startLabel="Nouvelle partie", resumeLabel="Continuer l’ascension", exitLabel="Quitter";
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
    public string[] actions={"Grimace","Passer","Règles","Miser","Menu"};
    public TowerVoice[] voices=TowerVoice.Defaults();
    public TowerStage[] stages={
        new("Mémoire",25,0,18,"Bienvenue. Une paire pour commencer ?","Respire. Tu les as déjà vues.","Bien joué. Prends l’ascenseur."),
        new("Pouilleux",35,8,18,"Nouvel étage, nouvelle croupière. Évidemment.","La dame te va si bien.","Tu me laisses avec elle ?"),
        new("Roulette",50,16,18,"La roue ne ment jamais.","On relance ?","Qui a huilé cette roue ?"),
        new("Poker fermé",65,24,18,"Surtout, garde ton sérieux.","Tu as jeté la bonne carte.","Une manche de plus. Sans les manches."),
        new("Bataille",80,33,18,"Pas de stratégie. Rien que du talent.","Je garde le paquet.","C’est toi qui as mélangé ?"),
        new("Président",95,42,18,"Je préside. Tu obéis.","La séance est levée.","Destituée ? PAR TOI ?"),
        new("Onze sec",110,51,18,"J’ai perdu les cartes. J’ai trouvé un dé.","Le plafond, c’est le plafond.","Un dé à six faces. Six traîtres."),
        new("Vente à l’envers",125,63,18,"J’achète le droit de gagner. À toi de payer.","Vendu ! À moi !","J’ai acheté ma propre dette ?"),
        new("Bonneteau fantôme",140,74,18,"Regarde bien. Non, ferme les yeux !","Sous ton nez.","Qui a volé les DEUX autres billes ?"),
        new("Jackpot en panne",155,85,18,"J’ai débranché le frein. Essaie toujours.","Même cassée elle marche !","Deux pareils… Même le frein me lâche !"),
        new("Le plafond",170,100,18,"Il reste un contrat à signer. Lis bien.","Il reste un morceau de toit ?","PRENDS TOUT ! MÊME LE BOUTON !")
    };
}
