using static GameLocale;
using System;
using System.Collections.Generic;
using System.Linq;
using Random = System.Random;

public enum TowerPage { Menu, Paper, Intro, Brief, Play, Result, Lift, Prize, Selection, Collection }
public sealed partial class TowerRun
{
    readonly CasinoConfig casino;
    readonly Random rng;
    public readonly TowerSettings cfg;
    public readonly List<string> log=new();
    public TowerPage page {get; private set;}
    public int level=>order[floor];
    public int floor, cash, rage, losses, stake, change, moves, taunt=-1, hint=-1;
    public int score, house, step, errors, goal, ball, from, to, target;
    public bool empty, preview;
    public readonly int[] reels=new int[3];
    public int introIndex, horse, winner, runnerUp;
    public int[] banned=Array.Empty<int>();
    public bool Mystery {get; private set;}
    public string Balance=>Mystery?HiddenMoney:Money(cash);
    public string Twist=>taunt<0?"":level switch {
        1=>L("Deux dames ! Cette fois, elles ne font pas une paire."),
        2=>L("Numéros interdits :")+" "+string.Join(", ",banned)+L(". Là-dessus, tu perds !"),
        3=>L("Une paire vaut seulement une carte haute !"),
        7=>L("Vise la deuxième place ! Premier, tu perds deux fois la mise."),
        4=>L("En cas de bataille, on brûle DEUX cartes !"),
        6=>L("Un 2 ou un 4 ? Je DOUBLE la valeur du dé !"), _=>""
    };
    public string speech, detail, prompt;
    public CasinoRound round;
    public CasinoResult result;
    public TowerStage stage=>cfg.stages[level];
    public int[] order=Enumerable.Range(0,11).ToArray();
    public int[] stakes=new int[11];
    public int ceiling, spins;
    public readonly int[] choices=new int[3];
    public int answer, clause;
    public int expression=>Math.Min(10,rage/10);
    public bool Furious=>rage>=Math.Clamp(cfg.stages[floor].angerFloor+stage.breakdown-stage.angerFloor,0,100);
    public int Odds=>Math.Min(cfg.maxBias,stage.chance+losses*cfg.retryBonus+(Furious?cfg.rageBonus:0));
    readonly Random words;
    public TowerVoice Voice=>cfg.voices[level];
    public int DialogueId {get; private set;}
    public CasinoFloor FreeGame {get; private set;}
    public bool Free=>FreeGame!=null;
    public string Title=>L(Free?casino.NameOf(FreeGame):stage.title);
    public string Rules=>Speed?L("Prêt ? Place au sprint !"):Expand(Free && !string.IsNullOrWhiteSpace(FreeGame.rules)?FreeGame.rules:Voice.rule)+" "+Twist;
    public string Expand(string line)
    {
        var mem=casino.games.FirstOrDefault(x=>x && x.game==CasinoGame.Memory)?.settings ?? new CasinoRules();
        return L(line??"").Replace("{essais}",mem.memoryAttempts.ToString()).Replace("{paires}",mem.memoryPairs.ToString())
            .Replace("{cible}",ceiling.ToString()).Replace("{but}",cfg.sprintGoal.ToString())
            .Replace("{relances}",cfg.freeSpins.ToString()).Replace("{fautes}",cfg.strikes.ToString())
            .Replace("{mise}",Mystery?"???":stake.ToString()).Replace("{solde}",Mystery?"???":cash.ToString()).Replace("{étage}",(floor+1).ToString());
    }
    public void Say(string bank)
    {
        if(string.IsNullOrWhiteSpace(bank))bank=stage.welcome;
        var lines=bank.Split('|');
        int pick=words.Next(lines.Length);
        if(lines.Length>1 && Expand(lines[pick])==speech)pick=(pick+1)%lines.Length;
        speech=Expand(lines[pick].Trim()); DialogueId++;
    }
    public void Chatter(bool idle=false)
    {
        if(page!=TowerPage.Play || Speed || PokerShowdown)return;
        if(Free && FreeGame.dialogue?.Length>0) {Say(FreeGame.dialogue[words.Next(FreeGame.dialogue.Length)]);return;}
        Say(Furious && words.Next(3)==0?Voice.angry:idle?Voice.idle:Voice.turn);
    }
    public static int[] Route(string pattern,bool shuffle,Random random)
    {
        var output=new List<int>();
        foreach(var group in (pattern??"").Split('|'))
        {
            var ids=group.Split(',').Select(s=>int.TryParse(s,out var n)?n-1:-1).ToArray();
            if(shuffle)for(int j=ids.Length-1;j>0;j--)
            {
                int k=random.Next(j+1); (ids[j],ids[k])=(ids[k],ids[j]);
            }
            output.AddRange(ids);
        }
        if(pattern==null || !pattern.Trim().StartsWith("1|") || !pattern.Trim().EndsWith("|11") || !Valid(output))throw new ArgumentException("Indique les 11 numéros une seule fois, avec 1 au début et 11 à la fin.");
        return output.ToArray();
    }
    static bool Valid(IList<int> values)=>values.Count==11 && values[0]==0 && values[10]==10 &&
        values.Distinct().Count()==11 && values.All(v=>v>=0&&v<11);
    void Plan()
    {
        try{order=Route(cfg.route,cfg.shuffle,rng);}
        catch(ArgumentException e){Note(e.Message);order=Enumerable.Range(0,11).ToArray();}
        for(int j=0;j<11;j++)
        {
            int amount=cfg.stages[order[j]].stake;
            int spread=j==0?0:amount*cfg.stakeVariation/100;
            stakes[j]=Math.Max(1,amount+rng.Next(-spread,spread+1));
        }
        ceiling=cfg.diceTarget+rng.Next(-cfg.diceVariation,cfg.diceVariation+1);
        Note(L("Ordre")+" "+string.Join(" ",order.Select(x=>x+1)));
    }
    public string Save()
    {
        bool next=page==TowerPage.Result && result==CasinoResult.Win && floor<10;
        return string.Join(",",new[]{floor+(next?1:0),cash,rage,next?0:losses,ceiling}.Concat(order).Concat(stakes));
    }
    public bool Load(string raw)
    {
        var parts=raw.Split(',');
        if(!parts.All(x=>int.TryParse(x,out _)))return false;
        int[] p=parts.Select(int.Parse).ToArray();
        if(p.Length==27 && Valid(p.Skip(5).Take(11).ToArray()) && p[4]>=5 && p[4]<=21 && p.Skip(16).All(v=>v>0))
        {
            ceiling=p[4];order=p.Skip(5).Take(11).ToArray();stakes=p.Skip(16).ToArray();
        }
        else if(p.Length!=4)return false;
        Restore(p[0],p[1],p[2],p[3]);return true;
    }
    public TowerRun(CasinoConfig data,int seed)
    {
        casino=data; cfg=data.story; if(cfg.seed!=0)seed=cfg.seed; rng=new Random(seed); words=new Random(seed^1591); ceiling=cfg.diceTarget;
        if(cfg.stages.Length!=11 || cfg.faces.Length!=5 || cfg.faceHints.Length!=5 || cfg.power.Length!=5 || cfg.reactions.Length!=5)
            throw new InvalidOperationException();
        Note(L("Graine")+" "+seed);
    }
    void Note(string line)
    {
        log.Add((floor+1).ToString("00")+"    "+line);
        if(log.Count>160) log.RemoveAt(0);
    }
    bool Assist(string why)
    {
        int n=rng.Next(100);
        bool applied=n<Odds;
        Note(why+"  "+L("•  jet")+" "+(n+1)+" / "+Odds+" %   "+(applied?L("aide activée"):L("pas d’aide")));
        return applied;
    }
    void Anger(int amount,string why)
    {
        rage=Math.Clamp(rage+amount,0,100);
        Note(why+"   "+L("rage")+" "+rage);
    }
    public void Fresh()
    {
        Mystery=false; floor=rage=losses=0; Plan(); cash=cfg.initialCash; page=TowerPage.Paper; Note(L("Entrée")+" "+Money(cash));
    }
    public void SelectGame()=>page=TowerPage.Selection;
    public void RandomGame()=>PrepareFree(casino.PickNext(rng,FreeGame));
    public void PrepareFree(CasinoFloor game)
    {
        FreeGame=game;
        order=Enumerable.Range(0,11).ToArray();
        Array.Clear(stakes,0,stakes.Length);
        floor=(int)game.game;
        losses=0;
        cash=cfg.initialCash;
        stake=0;
        Mystery=false;
        rage=stage.angerFloor;
        ceiling=cfg.diceTarget+rng.Next(-cfg.diceVariation,cfg.diceVariation+1);
        Brief();
    }
    public void Restore(int floor,int money,int anger,int failures)
    {
        this.floor=Math.Clamp(floor,0,10); cash=money>0?money:cfg.initialCash; rage=Math.Clamp(anger,0,100);
        losses=Math.Clamp(failures,0,100); Brief();
    }
    public void Collection()=>page=TowerPage.Collection;
    public void Menu()
    {
        FreeGame=null;
        page=TowerPage.Menu;
    }
    public void Advance()
    {
        switch(page)
        {
            case TowerPage.Paper:
                introIndex=0;
                if(cfg.introduction.Length==0) Brief();
                else { page=TowerPage.Intro; Say(cfg.introduction[0]); }
                break;
            case TowerPage.Intro:
                if(++introIndex>=cfg.introduction.Length) Brief();
                else Say(cfg.introduction[introIndex]);
                break;
            case TowerPage.Brief: Deal(); break;
            case TowerPage.Result:
                if(Broke){cash=cfg.initialCash;Brief();}
                else if(Free || result!=CasinoResult.Win) Brief();
                else if(level==10){ page=TowerPage.Prize; cash=0; Note(L("Caisse détruite")); }
                else {
                    page=TowerPage.Lift;
                    Say(floor<cfg.departures.Length?cfg.departures[floor]:cfg.liftLine);
                }
                break;
            case TowerPage.Lift: floor++; losses=0; Brief(); break;
            case TowerPage.Prize: Menu(); break;
        }
    }
    void Brief()
    {
        page=TowerPage.Brief; rage=Math.Max(rage,cfg.stages[floor].angerFloor);
        Mystery=!Free && (floor+1>=cfg.mysteryFloor || cash<=cfg.mysteryBalance);
        stake=Math.Min(cash,stakes[floor]>0?stakes[floor]:stage.stake); Say(Speed?Rules:losses>0?Voice.retry:stage.welcome); taunt=-1;
        round=null; detail=""; prompt=""; result=CasinoResult.Playing;
        Note(L(stage.title)+" "+L("• solde")+" "+Balance+" "+L("• rage")+" "+rage);
    }
    void Deal()
    {
        page=TowerPage.Play; cash-=stake;
        moves=score=house=errors=step=change=0; hint=-1;
        preview=empty=false; goal=0;
        if(!Mystery) Note(L("Mise débitée")+" "+Money(stake));
        if(Speed){StartSprint();return;}
        Say(Voice.idle);
        if(level<6)
        {
            var def=casino.games.First(x=>(int)x.game==level);
            round=new CasinoRound(def,rng,casino.texts);
            if(level==3 && Assist(L("Donne de poker")))
            {
                if(CasinoRound.PokerCategory(round.player)<1)
                    round=new CasinoRound(def,rng,casino.texts);
            }
            if(level==4 && Assist(L("Ordre des plis")))
            {
                for(int i=0;i<round.player.Count;i++)
                    if(CasinoRound.Rank(round.player[i])<CasinoRound.Rank(round.opponent[i]) && rng.Next(100)<35)
                        (round.player[i],round.opponent[i])=(round.opponent[i],round.player[i]);
            }
            prompt=level switch{0=>L("Choisis deux cartes."),1=>L("Pioche dans ma main."),2=>L("Les mises sont ouvertes."),3=>L("Marque les cartes à échanger."),4=>L("On retourne ensemble ?"),_=>L("À toi d'ouvrir.")};
            if(round.Finished) Finish(round.result,round.message);
            return;
        }
        switch(level)
        {
            case 6: target=ceiling; house=rng.Next(Math.Max(1,target-4),target); prompt=L("Lance le dé ou bloque au-dessus de")+" "+house+"."; break;
            case 7:
                prompt=L("Choisis ton cheval."); break;
        }
    }
    public void Taunt(int face)
    {
        if(page!=TowerPage.Play || Speed || PokerShowdown || taunt>=0 || face<0 || face>=cfg.faces.Length) return;
        bool wasFurious=Furious;
        taunt=face; Say(cfg.reactions[face]);
        Anger(cfg.power[face],L("Grimace")+" "+L(cfg.faces[face]));
        if(!wasFurious && Furious) Note(L("Seuil atteint."));
        
        if(level==1) round.AddQueen();
        if(level==3) round.pairsAreHigh=true;
        if(level==4) round.doubleBattle=true;
        if(level==2) banned=Enumerable.Range(0,round.definition.settings.rouletteNumbers)
            .OrderBy(_=>rng.Next()).Take(Math.Min(5,round.definition.settings.rouletteNumbers-1)).ToArray();
        if(Twist.Length>0) prompt=Twist;
        if(rage>=95) Say(L("C’est MOI qui dicte les règles ici. ALORS ARRÊTE DE GRIMACER !"));
    }
    public bool Act(int i)
    {
        if(page!=TowerPage.Play) return false;
        if(Speed)return SprintMove(i);
        if(PokerShowdown)
        {
            if(i!=-1)return false;
            round=new CasinoRound(round.definition,rng,casino.texts){pairsAreHigh=taunt>=0};
            prompt=L("Marque les cartes à échanger.");
            Say(Voice.turn);
            return true;
        }
        int line=DialogueId;
        if(level<6)
        {
            bool accepted=Classic(i);
            if(accepted && page==TowerPage.Play && DialogueId==line)Chatter();
            return accepted;
        }
        switch(level)
        {
            case 6:
                if(i==0)
                {
                    int roll=rng.Next(1,7);
                    if(score+roll>target && score<=house && Assist(L("Dé sur la tranche"))) roll=rng.Next(1,7);
                    step=roll;
                    bool doubled=taunt>=0 && (roll==2 || roll==4);
                    score+=doubled?roll*2:roll;
                    prompt=L("Dé :")+" "+roll+(doubled?" × 2":"")+"   •   total "+score+" / "+target;
                    if(score>target || score==target) Finish(score==target?CasinoResult.Win:CasinoResult.Loss,prompt);
                }
                else if(i==1 && score>0) Finish(score>house?CasinoResult.Win:score==house?CasinoResult.Draw:CasinoResult.Loss,L("Toi")+" "+score+"   "+L("/   Maison")+" "+house);
                else return false;
                break;
            case 7:
                if(i<0 || i>=3)return false;
                horse=i;
                int pick=rng.Next(3);
                if(pick!=horse && Assist(L("Photo-finish")))pick=rng.Next(3);
                int other=(pick+rng.Next(1,3))%3;
                winner=taunt<0?pick:other;
                runnerUp=taunt<0?other:pick;
                bool penalty=taunt>=0 && horse==winner;
                string order=L("Arrivée")+"   1 • "+L(cfg.horseNames[winner])+"   2 • "+L(cfg.horseNames[runnerUp]);
                Finish(horse==pick?CasinoResult.Win:CasinoResult.Loss,order+(penalty?"   ×2":""),penalty?2:1);
                break;
        }
        if(page==TowerPage.Play && line==DialogueId)Chatter();
        moves++; return true;
    }
    void Clause()
    {
        target=rng.Next(4,17);
        clause=rng.Next(3);
        int delta=rng.Next(1,4);
        choices[0]=target-delta;choices[1]=target;choices[2]=target+delta;
        for(int j=2;j>0;j--){int k=rng.Next(j+1);(choices[j],choices[k])=(choices[k],choices[j]);}
        int wanted=clause==0?target-delta:clause==1?target+delta:target;
        answer=Array.IndexOf(choices,wanted);
        int tax=rng.Next(1,4);
        string number=score==0?target.ToString():(target+tax)+" "+L("moins")+" "+tax;
        prompt=clause switch {
            0=>L("Je veux moins de")+" "+number+L(", sans égalité."),
            1=>L("Refuse tout ce qui vaut")+" "+number+" "+L("ou moins."),
            _=>L("Tout est interdit sauf")+" "+number+"."
        };
    }
    bool Classic(int i)
    {
        var r=round;
        if(i>=0 && level==1 && i<r.opponent.Count && Assist(L("Pioche orientée")))
        {
            int other=rng.Next(r.opponent.Count);
            if(r.player.Any(p=>CasinoRound.Rank(p)==CasinoRound.Rank(r.opponent[other])))
                (r.opponent[i],r.opponent[other])=(r.opponent[other],r.opponent[i]);
        }
        if(level==2 && i>=0 && i<2 && Assist(L("Seconde chance à la roue")))
        {
            r.Choose(i);
            Note(L("Roue :")+" "+r.rouletteNumber+(r.result==CasinoResult.Win?" "+L("retenu"):" "+L("écarté")));
            if(r.result!=CasinoResult.Win)r=round=new CasinoRound(r.definition,rng,casino.texts);
        }
        if(!r.Finished && !(i==-1?r.Primary():r.Choose(i))){prompt=r.message; return false;}
        moves++; hint=-1; prompt=r.message;
        if(level==0)
        {
            if(r.WaitingForMemoryReset){Say(cfg.missed);errors++; if(errors%3==0)Anger(2,L("Trois paires ratées"));}
            else if(i>=0 && r.matched[i])Say(cfg.matched);
            else if(i>=0 && !r.matched[i] && cfg.tutorialHint && moves<=2 && losses==0)
                hint=Array.FindIndex(r.memory,v=>v==r.memory[i]);
            if(i>=0 && hint==i) hint=Array.LastIndexOf(r.memory,r.memory[i]);
        }
        if(level==4 && !r.Finished && r.playerScore!=r.opponentScore)Say(r.playerScore>r.opponentScore?cfg.ahead:cfg.behind);
        if(level==4 && !r.Finished && Furious && r.player.Count>0 && CasinoRound.Rank(r.player[0])<CasinoRound.Rank(r.opponent[0]) && Assist(L("Pli mal rangé")))
        {
            (r.player[0],r.opponent[0])=(r.opponent[0],r.player[0]);
            Note(L("Ordre du pli modifié"));
        }
        if(level==5 && !r.Finished && r.tableCard>=0 && Assist(L("Présidence distraite")))
        {
            r.ConcedeTrick(); prompt=r.message;
        }
        if(level==3 && r.Finished)
        {
            if(r.result==CasinoResult.Win)score++;
            if(r.result==CasinoResult.Loss)house++;
            detail=PokerReason();
            if(score==2 || house==2)Finish(r.result,detail);
            else {prompt=detail;Say(r.result==CasinoResult.Draw?cfg.draw:r.result==CasinoResult.Win?stage.victory:stage.defeat);}
            return true;
        }
        if(level==2 && taunt>=0 && banned.Contains(r.rouletteNumber))
            Finish(CasinoResult.Loss,L("Numéro interdit :")+" "+r.rouletteNumber);
        else if(r.Finished) Finish(r.result,r.message,level==2 && i==2 && r.result==CasinoResult.Win?3:1);
        return true;
    }
    void Finish(CasinoResult status,string why,int multiplier=1)
    {
        page=TowerPage.Result; result=status; detail=why;
        bool win=status==CasinoResult.Win;
        change=win?stake*multiplier:status==CasinoResult.Draw?0:-Math.Min(stake*multiplier,cash+stake);
        cash+=stake+change;
        bool perfect=win && errors==0 && losses==0 && (level!=4 || round.opponentScore==0);
        if(win) Anger(perfect?cfg.perfectAnger:2,perfect?L("Sans faute"):L("Victoire"));
        else if(status==CasinoResult.Loss){losses++; Anger(cfg.lossAnger,L("Défaite"));}
        Say(Speed?(win?L("Vite. Monte !"):L("Encore.")):win?stage.victory:status==CasinoResult.Draw?cfg.draw:stage.defeat);
        string outcome=win?L("Victoire"):status==CasinoResult.Draw?L("Égalité"):L("Défaite");
        Note(Mystery?outcome+" • "+HiddenMoney:outcome+"   net "+Money(change)+"   "+L("solde")+" "+Balance);
    }
}
