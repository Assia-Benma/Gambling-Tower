using System.Linq;
using UnityEngine;
using static GameLocale;

public sealed partial class TowerScreen
{
    bool demo;
    float demoStart;

    void ShowExample()
    {
        if(run.Speed)return;
        demo=Page!=TowerPage.Brief;
        demoStart=lineStart=T;
        completeLine=quiet;
        choosingFace=false;
    }

    void Example()
    {
        float t=quiet?4.7f:(T-demoStart)%5.2f;
        float Slide(float time)=>Mathf.SmoothStep(0,1,(t-time)/.65f);
        void CardAt(float x,int card,float time,bool mark=false,float y=530)
        {
            float turn=Slide(time);
            float w=80*Mathf.Abs(2*turn-1);
            if(w>1)DrawCard(new Rect(x-w/2,y,w,115),turn<.5f?-1:card,mark && turn>.5f);
        }
        Txt(520,434,451,63,run.Title,31,Berry,true,true);
        string tip;
        switch(run.level)
        {
            case 0:
                CardAt(631,12,.2f,t>2);CardAt(747,7,9);CardAt(863,12,1.6f,true);
                tip=t<2?L("Choisis deux cartes."):L("Deux cartes identiques • une paire !"); break;
            case 1:
                CardAt(609+92*Slide(1),5,0,true);CardAt(802,18,0,true);CardAt(933,10,0);
                if(t>2)Txt(581,551,338,62,"✓",44,Teal,true);
                tip=L("Écarte les paires. Évite la dame !");break;
            case 2:
                Chip(1,582+52*Slide(.5f),579,55);
                float angle=-Mathf.Pow(1-Slide(1.7f),2)*18;
                Box(685,506,124,124,Wine,62);
                for(int j=0;j<12;j++)
                {
                    float a=angle+j*Mathf.PI/6;
                    Box(741+49*Mathf.Sin(a),562-49*Mathf.Cos(a),12,12,j%2==0?Gold:Rose,6);
                }
                Txt(681,535,132,64,t<2.35f?"?":"1",32,Paper,true);
                tip=L("Impair")+"   →   1   "+(t>2.35f?"✓":"");break;
            case 3:
                bool swap=t>=1.9f;
                for(int i=0;i<5;i++)
                {
                    int card=new[]{12,25,4,19,35}[i];
                    if(i==2 && swap)card=38;
                    CardAt(575+86*i,card,i==2 && swap?1.9f:0,i<2 || i==2 && swap,530-(i==2 && !swap?Slide(.6f)*25:0));
                }
                tip=run.taunt>=0?run.Twist:t<2.25f?L("Garde la paire. Change le 6."):L("Brelan")+"   •   "+L("Deux manches pour gagner");break;
            case 4:
                CardAt(630+40*Slide(2),11,.2f,true);
                CardAt(865-45*Slide(2),21,.9f);
                Txt(706,552,80,62,t>1.3f?">":"?",35,Teal,true);
                tip=L("La plus forte ramasse le pli.");break;
            case 5:
                CardAt(677,12,0);CardAt(877-78*Slide(1.6f),13,1,true,556-26*Slide(1.6f));
                tip=L("Le 2 bat même l’as. Vide ta main !");break;
            case 6:
                int total=run.ceiling;
                int roll=t<2?1+(int)(t*10)%6:4;
                Die(roll,693,526,108);
                tip=(total-4)+" + "+roll+"   "+(t<2?"?":"= "+total+"  ✓");break;
            default:
                for(int j=0;j<3;j++)
                {
                    float x=564+(j==1?308:216-j*23)*Mathf.SmoothStep(0,1,t/3);
                    float y=501+j*45;
                    Box(551,y,397,41,Wine,6);
                    Horse(x,y,42,j==(run.taunt>=0?0:1)?Gold:Paper);
                    Box(891,y,4,41,Gold);
                }
                tip=run.taunt>=0?run.Twist:L("Parie sur le premier à franchir la ligne.");break;
        }
        Txt(512,645,467,52,tip,20,Teal,true);
        if(demo)
        {
            Button("demoBack",555,731,397,65,L("Reprendre"),()=>demo=false,Ink,23);
            return;
        }
        Txt(517,695,459,44,run.Mystery?HiddenMoney:L("Gain net")+"   +"+Money(run.stake),20,Ink,true);
        ContinueInk(run.Mystery?L("Accepter"):L("Miser")+" "+Money(run.stake));
    }

    string MatchScore=>L("Toi")+"   "+run.score+"   :   "+run.house+"   "+L("Maison");

    void PokerPlay()
    {
        var r=run.round;
        int rank=CasinoRound.PokerCategory(r.player,r.pairsAreHigh);
        Txt(520,424,454,44,MatchScore,22,Ink,true);
        for(int i=0;i<2;i++)
        {
            float left=539+33*i,right=955-33*i;
            Box(left-13,433,26,26,Dust,13);
            Box(right-13,433,26,26,Dust,13);
            if(i<run.score)Chip(1,left,446,30);
            if(i<run.house)Chip(0,right,446,30);
        }
        Txt(520,470,454,42,run.HandName(r.player),25,Berry,true,true);
        Hand(r.player,541,false,i=>r.pokerSelection[i]?Rose:rank>=4 || rank>0 && r.player.Count(c=>c%13==r.player[i]%13)>1?Mint:Paper,i=>true);
        Txt(531,634,431,46,r.pairsAreHigh?run.Twist:L("Trait vert • à garder"),18,Teal,true);
        Txt(531,682,431,46,L("Deux manches pour gagner")+"   •   "+(run.Mystery?HiddenMoney:"+"+Money(run.stake)),18,Ink,true);
        Link(-1,L("Échanger et comparer")+" ("+r.pokerSelection.Count(x=>x)+")");
    }

    void PokerSummary()
    {
        var r=run.round;
        bool final=Page==TowerPage.Result;
        var title=final?(run.result==CasinoResult.Win?L("Gagné !"):L("Perdu")):r.result==CasinoResult.Draw?L("Égalité"):L("Manche")+" "+(run.score+run.house);
        Txt(517,418,460,43,title+"   •   "+MatchScore,21,Berry,true);
        void Row(System.Collections.Generic.List<int> cards,int y,bool win,string who)
        {
            Txt(520,y,450,35,who+"   •   "+run.HandName(cards)+(win?"  ✓":""),18,win?Teal:Ink,true);
            for(int i=0;i<5;i++)DrawCard(new Rect(567+i*75,y+36,62,81),cards[i],win);
        }
        Row(r.player,460,r.result==CasinoResult.Win,L("Toi"));
        Row(r.opponent,585,r.result==CasinoResult.Loss,L("Maison"));
        Txt(509,707,474,48,run.detail,19,Ink,true);
        if(final)
        {
            Txt(527,753,439,38,run.Mystery?HiddenMoney:(run.change>0?"+":"")+Money(run.change),22,Teal,true);
            var rect=new Rect(548,795,402,52);
            bool over=Hot("next",rect,run.Advance);
            Label(rect,run.Free?L(config.texts.retry):run.result==CasinoResult.Win?L("Ascenseur"):L("Retenter"),22,over?Teal:Berry,true);
        }
        else Link(-1,L("Manche suivante"),768);
    }
}
