using UnityEngine;
using static GameLocale;

public sealed partial class TowerScreen
{
    void SprintBoard()
    {
        float fraction=run.remaining/run.TimeLimit;
        float danger=Mathf.Clamp01(1-fraction/.5f);
        float shake=quiet?0:danger*5*Mathf.Sin(T*68);
        Color warning=Color.Lerp(Teal,Hex("DE2039"),danger*1.6f);
        Box(523+shake,432,448,16,Color.Lerp(Ink,Berry,danger),8);
        Box(523+shake,432,448*fraction,16,warning,8);
        if(danger>0)Box(503,459,484,390,new Color(1,0,0,danger*.15f),8);
        Txt(525,455,442,56,run.prompt,22,Ink,true);
        bool cups=run.task==SprintTask.Cups;
        bool slots=run.task==SprintTask.Slots;
        float slide=cups && !run.preview && lastHit=="play3" && !quiet?Mathf.SmoothStep(0,1,Since/.54f):1;
        for(int i=0;i<3;i++)
        {
            int v=run.choices[i];
            bool spin=slots && run.reels[i]<0;
            string label=run.task switch {
                SprintTask.OddOne or SprintTask.Missing=>"♣♥♠"[v].ToString(),
                SprintTask.Backwards=>v==0?"←":"→",
                SprintTask.Symbol=>Symbol(v),
                SprintTask.Slots=>Symbol(spin?((quiet?0:(int)(T*9))+i)%C.symbols:run.reels[i]),
                SprintTask.Cups=>run.preview && i==run.ball?"●":(i+1).ToString(),
                _=>v.ToString()
            };
            int start=i==run.from?run.to:i==run.to?run.from:i;
            float y=538+Mathf.Sin(slide*Mathf.PI)*51*Mathf.Sign(start-i);
            float x=548+Mathf.Lerp(start,i,slide)*137;
            int font=run.task==SprintTask.TinyGiant?75-v*7:slots?27:42;
            Play(i,new Rect(x,y,123,136),label,slots&&!spin?Mint:Gold,!run.preview && slide>=1 && (!slots || spin || run.step==3),font);
        }
        if(run.preview)Link(3,L("Mélanger"),688);
        else Txt(525,694,442,54,run.detail,22,run.detail==L("Bien joué !")?Teal:Berry,true);
        float gap=Mathf.Min(55,410f/run.goal);
        for(int i=0;i<run.goal;i++)
        {
            float x=747+(i-(run.goal-1)*.5f)*gap;
            if(i<run.score)Chip(2,x,796,32);
            else Box(x-13,783,26,26,Hex("D2BFA8"),13);
        }
    }

    void Bankrupt()
    {
        float delay=run.level==7?1.65f:run.level==2?1.35f:.95f;
        if(Age<delay)return;
        float t=Mathf.Clamp01((Age-delay)/1.35f);
        Box(-80,0,1600,900,new Color(.07f,.03f,.08f,.91f));
        if(!quiet)for(int i=0;i<19;i++)
        {
            float y=1050*Mathf.Pow(Mathf.Max(0,t*1.6f-i%5*.1f),2)-135;
            DrawCard(new Rect(-65+85*i,y,75,105),-1,false);
        }
        float rise=quiet?0:90*(1-Mathf.SmoothStep(0,1,t*3));
        Txt(170,305+rise,1100,122,L("Caisse vide !"),75,Rose,true,true);
        Txt(170,434+rise,1100,78,L("Nouvel essai")+"   •   "+run.Title,37,Paper,true);
        Txt(170,516+rise,1100,70,run.Mystery?HiddenMoney:Money(0)+"   →   "+Money(C.initialCash),35,Gold,true);
    }
}
