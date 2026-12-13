using System;
using System.Linq;
using static GameLocale;

public enum SprintTask { Cups, Slots, Lock, OddOne, TinyGiant, Backwards, Biggest, Symbol, Even, Middle, CountDots, Sum, Mirror, Missing }

public sealed partial class TowerRun
{
    public bool Speed=>level>=8;
    public bool Broke=>page==TowerPage.Result && result==CasinoResult.Loss && cash==0;
    public bool PokerShowdown=>level==3 && round!=null && round.Finished;
    public SprintTask task;
    public float remaining;
    int signatureAt;
    public int MistakesAllowed=>cfg.strikes;
    public float TimeLimit=>Math.Max(2f,cfg.sprintSeconds-.5f*(level-8));
    public string HandName(System.Collections.Generic.List<int> hand)=>L(casino.texts.pokerHands[CasinoRound.PokerCategory(hand,round.pairsAreHigh)]);

    string PokerReason()
    {
        long a=CasinoRound.PokerScore(round.player,round.pairsAreHigh),b=CasinoRound.PokerScore(round.opponent,round.pairsAreHigh);
        if(a==b)return L("Égalité • on redistribue.");
        if(a/759375!=b/759375)
            return HandName(a>b?round.player:round.opponent)+" "+L("bat")+" "+HandName(a>b?round.opponent:round.player);
        for(int place=50625;place>0;place/=15)
        {
            int x=(int)(a/place%15),y=(int)(b/place%15);
            if(x!=y)return L("Départage")+"   "+RankName(Math.Max(x,y))+" > "+RankName(Math.Min(x,y));
        }
        throw new InvalidOperationException();
    }

    static string RankName(int rank)=>rank switch{14=>"A",13=>French?"R":"K",12=>French?"D":"Q",11=>French?"V":"J",_=>rank.ToString()};

    void StartSprint()
    {
        goal=cfg.sprintGoal;
        signatureAt=rng.Next(goal);
        NextTask();
    }

    public bool Tick(float seconds)
    {
        if(page!=TowerPage.Play || !Speed || seconds<=0)return false;
        remaining=Math.Max(0,remaining-seconds);
        if(remaining>0)return false;
        ResolveTask(false,L("Temps écoulé !"));
        return true;
    }

    void NextTask()
    {
        remaining=TimeLimit;
        preview=false; step=0;
        var previous=task;
        if(score+errors==signatureAt)task=(SprintTask)(level-8);
        else
        {
            do task=(SprintTask)rng.Next((int)SprintTask.OddOne,(int)SprintTask.Missing+1);
            while(task==previous);
        }
        answer=rng.Next(3);
        int symbol=rng.Next(3);
        for(int i=0;i<3;i++)choices[i]=(i+symbol)%3;
        switch(task)
        {
            case SprintTask.Cups:
                preview=true; empty=rng.Next(2)==0; ball=rng.Next(3);
                from=rng.Next(3);to=(from+rng.Next(1,3))%3;
                prompt=L("Suis la bille !");break;
            case SprintTask.Slots:
                spins=cfg.freeSpins; Array.Fill(reels,-1);
                prompt=L("Deux pareils !");break;
            case SprintTask.Lock: Clause();break;
            case SprintTask.OddOne:
                Array.Fill(choices,symbol);choices[answer]=(symbol+1)%3;
                prompt=L("Chasse l’intrus !");break;
            case SprintTask.TinyGiant:
                prompt=L("Le plus petit chiffre !");break;
            case SprintTask.Biggest:
                prompt=L("Vite, le plus grand nombre !");break;
            case SprintTask.Backwards:
                Array.Fill(choices,symbol%2);choices[answer]=1-symbol%2;
                prompt=L("À contre-courant !");break;
            case SprintTask.Even:
                for(int i=0;i<3;i++)choices[i]=2*choices[i]+(i==answer?2:1);
                prompt=L("Un nombre pair !");break;
            case SprintTask.Middle:
                choices[answer]=rng.Next(4,7);
                int low=(answer+rng.Next(1,3))%3;
                choices[low]=rng.Next(1,4);choices[3-low-answer]=rng.Next(7,10);
                prompt=L("Entre les deux !");break;
            case SprintTask.CountDots:
                int dots=rng.Next(2,6);
                for(int i=0;i<3;i++)choices[i]+=dots-1;
                answer=Array.IndexOf(choices,dots);
                prompt=new string('●',dots);break;
            case SprintTask.Sum:
                int a=rng.Next(1,6),b=rng.Next(1,5);
                for(int i=0;i<3;i++)choices[i]+=a+b-1;
                answer=Array.IndexOf(choices,a+b);
                prompt=a+" + "+b+" = ?";break;
            case SprintTask.Mirror:
                int digit=rng.Next(1,8);
                choices[answer]=digit*10+digit;
                choices[(answer+1)%3]=digit*10+digit+1;
                choices[(answer+2)%3]=digit*10+digit+2;
                prompt=L("Deux chiffres identiques !");break;
            case SprintTask.Missing:
                prompt=L("Qui manque ?")+"   "+"♣♥♠"[choices[(answer+1)%3]]+"   "+"♣♥♠"[choices[(answer+2)%3]];break;
            case SprintTask.Symbol:
                prompt=L("Retrouve le signe")+" "+L(cfg.reelLabels[choices[answer]]);break;
        }
        if(task==SprintTask.Biggest || task==SprintTask.TinyGiant)
        {
            for(int i=0;i<3;i++)choices[i]=rng.Next(3,8);
            choices[answer]=task==SprintTask.Biggest?rng.Next(8,10):rng.Next(1,3);
        }
        Say(rng.Next(2)==0?"…":L("Vite !"));
    }

    bool SprintMove(int i)
    {
        if(preview)
        {
            if(i!=3)return false;
            preview=false;
            ball=ball==from?to:ball==to?from:ball;
            prompt=empty?L("Trouve le vide"):L("Trouve la bille");
            return true;
        }
        if(i<0 || i>=3)return false;
        bool correct=i==answer;
        if(task==SprintTask.Cups)correct=(i==ball)!=empty;
        if(task==SprintTask.Slots)
        {
            bool retry=step==3;
            if(!retry && reels[i]>=0)return false;
            if(retry)spins--;else step++;
            reels[i]=retry?(reels[i]+rng.Next(1,3))%cfg.symbols:rng.Next(cfg.symbols);
            if(step<3)return true;
            correct=reels.Distinct().Count()<3;
            if(!correct && spins>0){prompt=L("Relance !")+" ×"+spins;return true;}
        }
        ResolveTask(correct,correct?L("Bien joué !"):L("Raté !"));
        return true;
    }

    void ResolveTask(bool correct,string message)
    {
        moves++;
        if(correct)score++;else errors++;
        detail=message;
        if(score>=goal || errors>=MistakesAllowed)
            Finish(score>=goal?CasinoResult.Win:CasinoResult.Loss,detail+"   "+score+" / "+goal);
        else NextTask();
    }
}
