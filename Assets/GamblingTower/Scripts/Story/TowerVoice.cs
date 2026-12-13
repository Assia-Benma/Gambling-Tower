using System;
using UnityEngine;

[Serializable]
public class TowerVoice
{
    [TextArea(2,5)] public string rule, turn, idle, angry, retry;
    public TowerVoice(string rule,string turn,string idle,string angry,string retry)
    {
        this.rule=rule;this.turn=turn;this.idle=idle;this.angry=angry;this.retry=retry;
    }
    public static TowerVoice[] Defaults()=>new TowerVoice[]{
        new("Un jeu tout simple, hihi… Tu as {essais} essais pour retrouver {paires} paires. Retourne deux cartes. Si elles sont identiques, c’est bingo !",
            "Bah alors, on a la mémoire courte ???|Euuuuh… elle était où, déjà, celle-là ?|T’as une vision à rayons X ou quoi ?",
            "Yaaaaawn…|T’en as encore pour longtemps ? Ça commence à durer, là…",
            "Grrr, tu les changes de place ou quoi ???|J’aurais dû mieux les mélanger, c’est pas juste !",
            "Je bats le paquet. On reprend à zéro ?|Je te rends la table. Cette fois, regarde les coins."),
        new("Un vrai tour de passe-passe ! Tu pioches chez moi, je pioche chez toi. On dégage les paires et on évite la dame. Vide ta main avant moi et je perds !",
            "Alooooors, quelle carte tu vas choisir ?|Hmmmm… laquelle vais-je prendre ?",
            "Mode poker face activé.|Je ne cligne jamais des yeux. J’observe tous tes faits et gestes.",
            "Hé, pas de triche ! N’essaie pas de regarder mes cartes !",
            "La dame te suit partout.|Je la remets dans le paquet. Promis."),
        new("Mise sur pair ou impair. Le zéro est à part. Joue-le seul et s’il sort, tu gagnes trois fois ta mise. La chance de malade qu’il faut pour l’avoir !",
            "Et si on misait sur l’impossible ?|Allez, petite bille, sois à ma merci…",
            "Pair ou impair, en vrai, quelle importance ?|Je me sens chanceuse aujourd’hui !",
            "Qui a construit cette roue ? Elle est vraiment mal fichue…",
            "Je remonte le ressort.|Même place, même roue ?"),
        new("La loi du plus fort ! Cinq cartes chacun. Choisis celles à changer, puis valide. Une paire bat une carte haute, deux paires battent une paire… BON, ON JOUE OU PAS ?",
            "Tu bluffes ou pas…|À ton avis, je bluffe ? Hihi.",
            "Mon expression est impénétrable !|Rien ne t’oblige à changer de carte.",
            "Tu changes encore d’avis ?!",
            "Une dernière donne ?|Je coupe, tu me surveilles."),
        new("C’est la guerre ! On retourne une carte chacun. La plus forte l’emporte. À égalité, c’est bataille ! Une carte cachée puis on recommence. Ramasse plus de cartes que moi.",
            "Qui va gagner ?|Un pli peut tout bouleverser.",
            "Les as n’ont pas la meilleure réputation ici…",
            "J’espère que tu ne perdras pas de précieux soldats !",
            "On rejoue la bataille ?|Je compte les points moi-même."),
        new("Pose plus haut que moi ou passe. Attention, le 2 bat l’as ! Quand je passe, tu ouvres le pli. Vide ta main avant moi.",
            "Le 2 fait la loi ici !|Fais attention au moment où tu joues ton 2…",
            "Si tu n’as pas plus fort, passe ton tour, hihi.",
            "C’est moi qui préside cette table !",
            "Deuxième tour de scrutin.|Je redistribue les sièges."),
        new("Ici, c’est le dé qui décide ! Lance autant de fois que tu veux. À {cible}, tu gagnes. Au-delà, c’est mort ! Bloque au-dessus de mon score pour gagner. À égalité, je rembourse.",
            "Bloquer ou pas bloquer, telle est la question…|On se rapproche du plafond…",
            "Alors, on a peur de dépasser le plafond ?|Que les dés soient de mon côté !",
            "Bon, c’est quand que tu vas bloquer à la fin ?",
            "On déplace le plafond ?|Je ramasse le dé."),
        new("Un classique ! Parie sur le cheval qui franchira la ligne en premier. C’est simple, mais ils sont un peu fous, les chevaux de cet étage !",
            "Ils sont partis !",
            "Lequel a mangé mon chapeau ?|Le rouge, c’est mon préféré.",
            "Au galop, bande de feignants !",
            "Nouvelle course. Je change les dossards."),
        new("On enchaîne ! Suis la bille, puis trouve le bon nombre, puis le bon symbole. Lis la consigne à chaque fois. Le premier à {but} points remporte la table.",
            "Plus vite !|On change de jeu !",
            "Prends ton temps. Enfin, pas trop.",
            "Qui a mélangé mes consignes ?",
            "Je remélange tout. Prêt ?"),
        new("Bloque mes trois rouleaux. Une paire suffit. Sans paire, tu peux relancer un rouleau {relances} fois. Il avance d’un ou deux signes dans l’ordre indiqué.",
            "Le premier cran est pris.|Un bruit de ressort…|Ce levier coince.|Choisis le suivant.",
            "On a installé cette machine autour de la tour.|Le BAR, c’était mon ancien bureau.|Je n’ai plus la clé du frein.",
            "Tu ne touches qu’à un rouleau !|Ce fichu cliquet !|Je vais vendre la machine.",
            "Je réarme les trois freins.|Une autre pièce, vite."),
        new("Une boîte mystère, {but} verrous. Choisis le nombre qui respecte ma consigne. Après {fautes} erreurs, la boîte se referme !",
            "Tu entends le plafond ?|Il en reste un morceau.|Je retire la clause précédente.|Lis les petits caractères.",
            "Cette tour n’a jamais eu de toit.|La signature en bas est la mienne.|Je sens un courant d’air.",
            "Mes murs !|Ne touche pas au dernier verrou !|Je n’ai jamais signé ça !",
            "Il me reste un exemplaire carbone.|Je réécris le contrat.")
    };
}
