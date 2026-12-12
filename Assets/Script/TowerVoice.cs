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
        new("Je te donne {essais} essais pour retrouver mes {paires} paires. Retourne deux cartes. Si elles vont ensemble, je te les laisse.",
        "Alors, sa jumelle ?|Tu as déjà vu cette tête, non ?|Je retiens mon souffle.|Encore une et on compare.",
        "Tu peux retourner celle qui te plaît.|Tu vois la tour à gauche ? Chaque victoire nous fait monter.|Tu peux essayer une grimace. Une seule, hein.",
        "Ces cartes me regardent de travers.|Arrête de les apprendre par cœur !|C’était où, déjà ?",
        "Je bats le paquet. On reprend à zéro ?|Je te rends la table. Cette fois, regarde les coins."),
        new("Pioche dans mon jeu, puis je piocherai chez toi. Je retire chaque paire. Si tu vides ta main avant moi, c’est moi qui garde la dame.",
        "À moi de piocher… celle-là.|Tu me laisses choisir ? Très mauvais calcul.|Je referme mon éventail.|Tu as encore combien de cartes ?",
        "Ne regarde pas dans le reflet du verre.|Je ne cligne jamais des yeux.|La dame déteste attendre.",
        "Je n’ai pas souri !|Arrête de viser celle du milieu.|Cette dame et moi, on ne se parle plus.",
        "La dame te suit partout.|Je la remets dans le paquet. Promis."),
        new("Mise sur pair ou impair. Le zéro est à part. Si tu le joues seul et qu’il sort, je te paie trois fois ta mise en bénéfice.",
        "Plus de mises !|Écoute la bille…|La roue décide.",
        "Pair, impair ou le grand frisson ?|Le zéro a sa propre loge.|La bille est déjà dans ma main.",
        "Ne souffle pas sur la roue !|Je l’entends encore dans mon sommeil.|Du calme, c’est MA roue.",
        "Je remonte le ressort.|Même place, même roue ?"),
        new("Choisis ce que tu veux jeter, puis valide. Je change aussi mon jeu. Une paire bat une carte haute, deux paires battent une paire. Meilleure main gagnante.",
        "Tu veux vraiment jeter ça ?|Je garde les miennes près du cœur.|Tu peux encore changer d’avis.|Tu as quelque chose, toi.",
        "Un brelan vaut mieux que deux paires.|Je connais ce regard. Un bluff ?|Rien ne t’oblige à changer de carte.",
        "Cette manche devient interminable.|Cette fois je ne te crois pas.|Je devrais interdire les paires.",
        "Une dernière donne ?|Je coupe, tu me surveilles."),
        new("Je retourne une carte en même temps que toi. La plus haute prend le pli. À égalité on brûle une carte et on recommence. Ramasse plus de points que moi.",
        "Une, deux… retourne !|J’ai failli plier le coin.|On garde le rythme.|Encore un pli.",
        "Les as ont mauvaise réputation ici.|Fais-moi voir la suivante.|Un pli peut tout retourner.",
        "Qui a rangé ces cartes ?|Mes doigts tremblent à peine.|Oublie ce que je viens de dire.",
        "On rejoue la bataille ?|Je compte les points moi-même."),
        new("Pose plus haut que moi ou passe. Le 2 bat même l’as. Quand je passe, tu ouvres le pli. Vide ta main avant moi.",
        "Et par-dessus ça ?|J’ai encore de la réserve.|Je te laisse la parole.|Voyons si tu suis.",
        "Garde ton 2 pour le bon moment.|Si tu ne peux pas monter, passe.|Je préside cette table.",
        "Je refuse de siéger avec un as !|Je demande une suspension.|La séance continue !",
        "Deuxième tour de scrutin.|Je redistribue les sièges."),
        new("Mon score est sur la table. Lance autant de fois que tu veux, puis bloque au-dessus de moi. À {cible} tu gagnes, au-delà tu perds. À égalité, je rembourse.",
        "Encore un tour de poignet ?|Tu t’arrêtes là ?|J’aime ce petit bruit.|Un de plus, peut-être ?",
        "Combien de faces peuvent encore te sauver ?|Bloquer, c’est aussi jouer.|Attention au plafond.",
        "Le dé a roulé sur ma manche !|Je ne veux plus entendre ce bruit.|Pas sur le parquet !",
        "On déplace le plafond ?|Je ramasse le dé."),
        new("Je mets mes meubles aux enchères. J’annonce plus ou moins à chaque vente. Tu ne peux utiliser chaque offre qu’une fois. Remporte {but} lots avant moi.",
        "Le lustre est à vendre !|Et maintenant, le tapis.|Qui veut de mon fauteuil ?|J’ajoute les pieds de la table.",
        "Ne dépense pas ton extrême trop tôt.|Je t’écoute, commissaire.|Il me reste les rideaux.",
        "À égalité, l’acheteur emporte le lot.|Il faut vider la salle !|Qui a vendu mon marteau ?",
        "Je rachète mes affaires.|Une autre vente commence."),
        new("Suis la bille pendant que j’échange deux gobelets. Après le mouvement, je demande la bille ou un gobelet vide. Le premier à {but} points remporte la table.",
        "Je retrousse mes manches.|Ne regarde que mes mains.|On recommence en silence.|La bille est en place.",
        "Regarde bien avant le mélange.|Tu as repéré la bille ?|Il y avait un quatrième verre, autrefois.",
        "Je veux du vide. Du silence !|Celui-là n’a pas bougé… si ?|Je perds le fil.",
        "Tu suivais ma main gauche ?|Je récupère la bille."),
        new("Bloque mes trois rouleaux. Une paire suffit. Sans paire, tu peux relancer un rouleau {relances} fois. Il avance d’un ou deux signes dans l’ordre indiqué.",
        "Le premier cran est pris.|Un bruit de ressort…|Ce levier coince.|Choisis le suivant.",
        "On a installé cette machine autour de la tour.|Le BAR, c’était mon ancien bureau.|Je n’ai plus la clé du frein.",
        "Tu ne touches qu’à un rouleau !|Ce fichu cliquet !|Je vais vendre la machine.",
        "Je réarme les trois freins.|Une autre pièce, vite."),
        new("Pour ouvrir mes {but} verrous, compare les nombres à ma consigne. Quand je dis « sauf », seule la valeur indiquée est permise. Après {fautes} erreurs, je déchire le contrat.",
        "Tu entends le plafond ?|Il en reste un morceau.|Je retire la clause précédente.|Lis les petits caractères.",
        "Cette tour n’a jamais eu de toit.|La signature en bas est la mienne.|Je sens un courant d’air.",
        "Mes murs !|Ne touche pas au dernier verrou !|Je n’ai jamais signé ça !",
        "Il me reste un exemplaire carbone.|Je réécris le contrat.")
    };
}
