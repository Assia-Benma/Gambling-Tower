using System;
using System.Collections.Generic;
using System.Linq;
using Random = System.Random;

public enum TowerPage { Menu, Paper, Brief, Play, Result, Lift, Prize }
public sealed class TowerRun
{
    readonly CasinoConfig casino;
    readonly Random rng;
    public readonly TowerSettings cfg;
    public readonly List<string> log=new();
    public TowerPage page {get; private set;}
    public int level=>order[floor];
    public int floor, cash, rage, losses, stake, change, moves, taunt=-1, hint=-1;
    public int score, house, step, errors, goal, ball, from, to, target;
    public bool down, empty, preview;
    public readonly int[] reels=new int[3];
    public readonly List<int> bids=new();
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
    public string Rules=>Expand(Voice.rule)+(level==7&&Furious?" En cas d'égalité, je te cède le lot. :)":"");
    public string Expand(string line)
    {
        var mem=casino.games.First(x=>x.game==CasinoGame.Memory).settings;
        return (line??"").Replace("{essais}",mem.memoryAttempts.ToString()).Replace("{paires}",mem.memoryPairs.ToString())
            .Replace("{cible}",ceiling.ToString()).Replace("{but}",(level==7?cfg.auctionWins:level==8?cfg.cupWins:cfg.roofLocks).ToString())
            .Replace("{relances}",cfg.freeSpins.ToString()).Replace("{fautes}",cfg.strikes.ToString())
            .Replace("{mise}",stake.ToString()).Replace("{solde}",cash.ToString()).Replace("{étage}",(floor+1).ToString());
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
        if(page!=TowerPage.Play)return;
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
        Note("Ordre "+string.Join(" ",order.Select(x=>x+1)));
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
        if(cfg.stages.Length!=11 || cfg.faces.Length!=6 || cfg.power.Length!=6 || cfg.reactions.Length!=6)
            throw new InvalidOperationException();
        Note("Graine "+seed);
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
        Note(why+"  •  jet "+(n+1)+" / "+Odds+" %   "+(applied?"aide activée":"pas d’aide"));
        return applied;
    }
    void Anger(int amount,string why)
    {
        rage=Math.Clamp(rage+amount,0,100);
        Note(why+"   rage "+rage);
    }
    public void Fresh()
    {
        floor=rage=losses=0; Plan(); cash=cfg.initialCash; page=TowerPage.Paper; Note("Entrée "+cash+" $");
    }
    public void Restore(int floor,int money,int anger,int failures)
    {
        this.floor=Math.Clamp(floor,0,10); cash=Math.Max(0,money); rage=Math.Clamp(anger,0,100);
        losses=Math.Clamp(failures,0,100); Brief();
    }
    public void Menu()=>page=TowerPage.Menu;
    public void Advance()
    {
        switch(page)
        {
            case TowerPage.Paper: Brief(); break;
            case TowerPage.Brief: Deal(); break;
            case TowerPage.Result:
                if(result!=CasinoResult.Win) Brief();
                else if(level==10){ page=TowerPage.Prize; cash=0; Note("Caisse détruite"); }
                else page=TowerPage.Lift;
                break;
            case TowerPage.Lift: floor++; losses=0; Brief(); break;
            case TowerPage.Prize: Menu(); break;
        }
    }
    void Brief()
    {
        page=TowerPage.Brief; rage=Math.Max(rage,cfg.stages[floor].angerFloor);
        if(cash<=0){cash=cfg.credit; Note("Crédit de secours +"+cash);}
        stake=Math.Min(cash,stakes[floor]>0?stakes[floor]:stage.stake); Say(losses>0?Voice.retry:stage.welcome); taunt=-1;
        round=null; detail=""; prompt=""; result=CasinoResult.Playing;
        Note(stage.title+" • solde "+cash+" • rage "+rage);
    }
    void Deal()
    {
        page=TowerPage.Play; cash-=stake;
        moves=score=house=errors=step=change=0; hint=-1;
        preview=empty=down=false; goal=0;
        Note("Mise débitée "+stake+" $");
        Say(Voice.idle);
        if(level<6)
        {
            var def=casino.games.First(x=>(int)x.game==level);
            round=new CasinoRound(def,rng,casino.texts);
            if(level==3 && Assist("Donne de poker"))
            {
                if(CasinoRound.PokerCategory(round.player)<1)
                    round=new CasinoRound(def,rng,casino.texts);
            }
            if(level==4 && Assist("Ordre des plis"))
            {
                for(int i=0;i<round.player.Count;i++)
                    if(CasinoRound.Rank(round.player[i])<CasinoRound.Rank(round.opponent[i]) && rng.Next(100)<35)
                        (round.player[i],round.opponent[i])=(round.opponent[i],round.player[i]);
            }
            prompt=level switch{0=>"Choisis deux cartes.",1=>"Pioche dans ma main.",2=>"Les mises sont ouvertes.",3=>"Marque les cartes à échanger.",4=>"On retourne ensemble ?",_=>"À toi d'ouvrir."};
            if(round.Finished) Finish(round.result,round.message);
            return;
        }
        switch(level)
        {
            case 6: target=ceiling; house=rng.Next(Math.Max(1,target-4),target); prompt="Lance le dé ou bloque au-dessus de "+house+"."; break;
            case 7:
                goal=cfg.auctionWins; bids.Clear(); bids.AddRange(Enumerable.Range(1,goal*2+1)); Offer(); break;
            case 8: goal=cfg.cupWins; Cups(); break;
            case 9: spins=cfg.freeSpins; Array.Fill(reels,-1); prompt="Arrête un rouleau."; break;
            case 10: goal=cfg.roofLocks; Clause(); break;
        }
    }
    public void Taunt(int face)
    {
        if(page!=TowerPage.Play || taunt>=0 || face<0 || face>=6) return;
        bool wasFurious=Furious;
        taunt=face; Say(cfg.reactions[face]);
        Anger(cfg.power[face],"Grimace "+cfg.faces[face]);
        if(!wasFurious && Furious) Note("Seuil atteint.");
        
        if(level==7 && Furious && !prompt.EndsWith("ou égal"))prompt+=" ou égal";
    }
    public bool Act(int i)
    {
        if(page!=TowerPage.Play) return false;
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
                    if(score+roll>target && score<=house && Assist("Dé sur la tranche")) roll=rng.Next(1,7);
                    step=roll; score+=roll; prompt="Dé : "+roll+"   •   total "+score+" / "+target;
                    if(score>target || score==target) Finish(score==target?CasinoResult.Win:CasinoResult.Loss,prompt);
                }
                else if(i==1 && score>0) Finish(score>house?CasinoResult.Win:score==house?CasinoResult.Draw:CasinoResult.Loss,"Toi "+score+"   /   Maison "+house);
                else return false;
                break;
            case 7:
                if(i<0 || i>=bids.Count) return false;
                int bid=bids[i]; bids.RemoveAt(i);
                bool ok=bid==house?Furious:down?bid<house:bid>house;
                detail=bid+" contre "+house+(ok?"  •  adjugé !":"  •  refusé");
                if(ok) score++; else errors++;
                if(score==goal || errors==goal) Finish(score==goal?CasinoResult.Win:CasinoResult.Loss,detail);
                else Offer();
                break;
            case 8:
                if(preview)
                {
                    if(i!=3) return false;
                    preview=false; ball=ball==from?to:ball==to?from:ball;
                    prompt="Échange "+(from+1)+" et "+(to+1)+"   /   "+(empty?"Trouve le vide":"Trouve la bille");

                }
                else
                {
                    if(i<0 || i>2) return false;
                    bool found=(i==ball)!=empty;
                    detail="Bille sous le "+(ball+1)+(found?"  •  gagné":"  •  raté");
                    if(found) score++; else errors++;
                    if(score==goal || errors==goal) Finish(score==goal?CasinoResult.Win:CasinoResult.Loss,detail);
                    else Cups();
                }
                break;
            case 9:
                if(i<0 || i>=3 || step<3 && reels[i]!=-1)return false;
                bool retry=step==3;
                if(retry)spins--; else step++;
                int value=retry?(reels[i]+rng.Next(1,3))%cfg.symbols:rng.Next(cfg.symbols);
                if(!retry && step==3 && !reels.Contains(value) && Assist("Inertie du dernier rouleau"))value=rng.Next(cfg.symbols);
                reels[i]=value;
                if(step==3)
                {
                    bool pair=reels.Distinct().Count()<3;
                    if(pair || spins==0)Finish(pair?CasinoResult.Win:CasinoResult.Loss,pair?"Deux symboles identiques.":"Trois signes différents.");
                    else {prompt="Relance un rouleau. Il reste "+spins+" essai(s)."; Say(cfg.reroll);}
                }
                break;
            case 10:
                if(i<0 || i>=3)return false;
                if(i==answer){score++; detail="Verrou ouvert.";}
                else {errors++; detail="Clause refusée. "+errors+" / "+cfg.strikes; Say(cfg.invalidClause);}
                if(score==goal)Finish(CasinoResult.Win,"Le toit cède. La caisse aussi.");
                else if(errors>=cfg.strikes)Finish(CasinoResult.Loss,"Contrat déchiré.");
                else Clause();
                break;
        }
        if(page==TowerPage.Play && line==DialogueId)Chatter();
        moves++; return true;
    }
    void Offer()
    {
        down=rng.Next(2)==0;
        house=rng.Next(1,goal*2+2);
        if(!bids.Any(b=>down?b<house:b>house) && Assist("Nouvelle offre")) house=rng.Next(1,goal*2+2);
        prompt="Mon offre : "+house+"   /   Joue "+(down?"plus petit":"plus grand")+(Furious?" ou égal":"");
    }
    void Cups()
    {
        preview=true; empty=rng.Next(100)<(Furious?55:25); hint=-1;
        ball=rng.Next(3); from=Assist("Mélange court")?(ball+1)%3:rng.Next(3); to=(from+1+rng.Next(2))%3;
        prompt="Mémorise la bille. Je vais échanger deux gobelets.";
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
        string number=score==0?target.ToString():(target+tax)+" moins "+tax;
        prompt=clause switch {
            0=>"Je veux moins de "+number+", sans égalité.",
            1=>"Refuse tout ce qui vaut "+number+" ou moins.",
            _=>"Tout est interdit sauf "+number+"."
        };
    }
    bool Classic(int i)
    {
        var r=round;
        if(i>=0 && level==1 && i<r.opponent.Count && Assist("Pioche orientée"))
        {
            int other=rng.Next(r.opponent.Count);
            if(r.player.Any(p=>CasinoRound.Rank(p)==CasinoRound.Rank(r.opponent[other])))
                (r.opponent[i],r.opponent[other])=(r.opponent[other],r.opponent[i]);
        }
        if(level==2 && i>=0 && i<2 && Assist("Seconde chance à la roue"))
        {
            r.Choose(i);
            Note("Roue : "+r.rouletteNumber+(r.result==CasinoResult.Win?" retenu":" écarté"));
            if(r.result!=CasinoResult.Win)r=round=new CasinoRound(r.definition,rng,casino.texts);
        }
        if(!r.Finished && !(i==-1?r.Primary():r.Choose(i))){prompt=r.message; return false;}
        moves++; hint=-1; prompt=r.message;
        if(level==0)
        {
            if(r.WaitingForMemoryReset){Say(cfg.missed);errors++; if(errors%3==0)Anger(2,"Trois paires ratées");}
            else if(i>=0 && r.matched[i])Say(cfg.matched);
            else if(i>=0 && !r.matched[i] && cfg.tutorialHint && moves<=2 && losses==0)
                hint=Array.FindIndex(r.memory,v=>v==r.memory[i]);
            if(i>=0 && hint==i) hint=Array.LastIndexOf(r.memory,r.memory[i]);
        }
        if(level==4 && !r.Finished && r.playerScore!=r.opponentScore)Say(r.playerScore>r.opponentScore?cfg.ahead:cfg.behind);
        if(level==4 && !r.Finished && Furious && r.player.Count>0 && CasinoRound.Rank(r.player[0])<CasinoRound.Rank(r.opponent[0]) && Assist("Pli mal rangé"))
        {
            (r.player[0],r.opponent[0])=(r.opponent[0],r.player[0]);
            Note("Ordre du pli modifié");
        }
        if(level==5 && !r.Finished && r.tableCard>=0 && Assist("Présidence distraite"))
        {
            // todo: si le joueur a la carte la plus forte, on peut la remplacer par une carte plus faible?
            r.ConcedeTrick(); prompt=r.message;
        }
        if(r.Finished) Finish(r.result,r.message,level==2 && i==2?3:1);
        return true;
    }
    void Finish(CasinoResult status,string why,int multiplier=1)
    {
        page=TowerPage.Result; result=status; detail=why;
        bool win=status==CasinoResult.Win;
        change=win?stake*multiplier:status==CasinoResult.Draw?0:-stake;
        cash+=stake+change;
        bool perfect=win && errors==0 && losses==0 && (level!=4 || round.opponentScore==0);
        if(win) Anger(perfect?cfg.perfectAnger:2,perfect?"Sans faute":"Victoire");
        else if(status==CasinoResult.Loss){losses++; Anger(cfg.lossAnger,"Défaite");}
        Say(win?stage.victory:status==CasinoResult.Draw?cfg.draw:stage.defeat);
        Note(status+"   net "+change+" $   solde "+cash+" $");
    }
}
