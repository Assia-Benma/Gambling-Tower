using static GameLocale;
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TowerScreen
{
    Texture2D frame,deck,back,tenClubs;
    readonly Texture2D[] chips=new Texture2D[3];
    void Chip(int color,float x,float y,float size)
    {
        GUI.DrawTexture(new Rect(x-size/2,y-size/2,size,size),chips[color],ScaleMode.ScaleToFit);
    }

    readonly Texture2D[] dice=new Texture2D[6];
    int hoveredCard=-1;
    static readonly string[] Suits={"clubs","diamonds","hearts","spades"};
    static readonly string[] Couleurs={"trèfle","carreau","cœur","pique"};
    static string CardName(int card)
    {
        int rank=CasinoRound.Rank(card);
        string name=rank switch{
            11=>French?"Valet":"Jack",12=>French?"Dame":"Queen",
            13=>French?"Roi":"King",14=>French?"As":"Ace",_=>rank.ToString()};
        return name+(French?" de "+Couleurs[card/13]:" of "+Suits[card/13]);
    }

    void Die(int roll,float x,float y,float size)
    {
        GUI.DrawTexture(new Rect(x,y,size,size),dice[roll-1],ScaleMode.ScaleToFit);
    }

    readonly Texture2D[] dealer=new Texture2D[11];
    readonly Texture2D[] expressions=new Texture2D[5];
    readonly Dictionary<string,AudioClip> sounds=new();
    AudioSource speaker;
    float nextLetter,faceOpened;
    bool choosingFace,muted;
    static readonly string[] FaceNames={"Neutral","Smile","Tease","Angry","Sad"};
    static readonly int[] Rows={2,121,252,385,504,622};
    static readonly int[] Columns={22,139,257,374,492,609,727,844,961,1079,1196};
    static readonly int[] CardCells={
        34,38,42,46,50,54,58,62,-1,10,18,26,3,
        35,39,43,47,51,55,59,63,0,12,20,28,4,
        36,40,44,48,52,56,60,64,1,14,22,30,5,
        37,41,45,49,53,57,61,65,2,16,24,32,6
    };
    public static Texture2D DealerSprite(int number) =>
        Resources.Load<Texture2D>("Tour/Art/Dealer/croupiere_sprite_def_"+number)
        ?? Resources.Load<Texture2D>("Tour/Art/Dealer/Anger"+number);

    void LoadPresentation()
    {
        back=Resources.Load<Texture2D>("Tour/Art/CardBack");
        tenClubs=Resources.Load<Texture2D>("Tour/Art/TenClubs");
        chips[0]=Resources.Load<Texture2D>("Tour/Art/ChipRed");
        chips[1]=Resources.Load<Texture2D>("Tour/Art/ChipBlue");
        chips[2]=Resources.Load<Texture2D>("Tour/Art/ChipGreen");
        for(int i=0;i<dice.Length;i++)dice[i]=Resources.Load<Texture2D>("Tour/Art/Dice/Die"+(i+1));
        frame=C.player?C.player:Resources.Load<Texture2D>("Tour/Art/TowerAndCharacter");
        for(int i=0;i<dealer.Length;i++)
            dealer[i]=DealerSprite(i+1) ?? (i>0?dealer[i-1]:null);
        deck=Resources.Load<Texture2D>("Tour/Art/PlayingCards");
        for(int i=0;i<expressions.Length;i++)
            expressions[i]=Resources.Load<Texture2D>("Tour/Art/Expressions/"+FaceNames[i]);
        if(!TryGetComponent(out speaker)) speaker=gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        muted=PlayerPrefs.GetInt("Tour.mute")==1;
        foreach(var clip in Resources.LoadAll<AudioClip>("Tour/Audio"))sounds[clip.name]=clip;
    }
    void Sound(string name,float volume=.38f)
    {
        if(!muted && sounds.TryGetValue(name,out var clip))speaker.PlayOneShot(clip,volume);
    }
    void Feedback(string id,TowerPage before)
    {
        if(id!="cam")choosingFace=false;
        if(run.Broke && before!=Page){Sound("glitch_002");return;}
        if(run.Speed && Page==TowerPage.Play && before==TowerPage.Brief){Sound("maximize_006");return;}
        if(Page==TowerPage.Lift){Sound("maximize_006");return;}
        if(before==TowerPage.Lift){Sound(run.Mystery?"glitch_002":"glass_003");return;}
        if(Page==TowerPage.Result && before!=Page)
        {
            Sound(run.result==CasinoResult.Win?"confirmation_002":"error_004",.32f);
            if(!run.Mystery)Sound("chips-collide-2",.22f);
        }
        if(id.StartsWith("face"))Sound("pluck_001");
        else if(id.StartsWith("play"))Sound(run.level switch {
            2=>"chip-lay-2",6=>"die-throw-2",7=>"scroll_002",9=>"switch_002",10=>"glass_003",_=>"card-slide-2"});
        else if(Page==TowerPage.Play && before==TowerPage.Brief)Sound(run.level<6?"card-shuffle":"chip-lay-2");
        else Sound("click_002",.24f);
    }
    void DrawCard(Rect slot,int card,bool highlight)
    {
        float h=Math.Min(slot.height,slot.width*1.43f),w=h*.7f;
        var r=new Rect(slot.center.x-w/2,slot.center.y-h/2,w,h);
        Box(r.x-2,r.y+4,w+4,h,new Color(0,0,0,.24f),6);
        if(highlight)Box(r.x-4,r.y-4,w+8,h+8,Gold,7);
        if(card<0)
        {
            GUI.DrawTexture(r,back);
            return;
        }
        if(r.Contains(mouse))hoveredCard=card;
        int cell=CardCells[card];
        if(cell<0)
        {
            GUI.DrawTexture(r,tenClubs);
            return;
        }
        Art(deck,r.x,r.y,w,h,Columns[cell%11]/1280f,Rows[cell/11]/743f,69/1280f,98/743f,Color.white);
    }
    void Horse(float x,float y,float size,Color color)
    {
        var matrix=GUI.matrix;
        GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(2*x+size,0,0),Quaternion.identity,new Vector3(-1,1,1));
        Txt(x,y,size,size,"♞",Mathf.RoundToInt(size*.74f),color,true);
        GUI.matrix=matrix;
    }
    void Race(bool running)
    {
        if(run.taunt>=0)Txt(530,770,435,71,run.Twist,18,Berry,true);
        for(int i=0;i<3;i++)
        {
            int lane=i;
            var r=new Rect(545,466+102*i,418,89);
            bool hover=Hot("play"+i,r,running?null:()=>run.Act(lane));
            Box(r.x,r.y,r.width,r.height,hover?Gold:Wine,12);
            float progress=running?Mathf.Clamp01(Age/1.5f)*(i==run.winner?1:i==run.runnerUp?.82f:.64f):0;
            float y=r.y+(quiet?0:Mathf.Sin(T*(running?21:4)+i)*4);
            float x=551+progress*305;
            if(running)Txt(546,y,114,85,(i+1).ToString("00")+(i==run.horse?" ✓":""),22,Gold,true);
            Horse(x,y,76,new[]{Rose,Mint,Paper}[i]);
            if(!running)Txt(625,y,290,85,(i+1).ToString("00")+"   "+L(C.horseNames[i]),24,hover?Ink:Paper,true,true);
            if(!running)Txt(846,y,66,85,"→",26,hover?Ink:Gold,true);
            for(int j=0;j<7;j++)Box(926+j%2*8,r.y+9+j*10,8,9,Paper);
        }
    }
    void FallingCards()
    {
        float motion=quiet?0:T;
        for(int i=0;i<12;i++)
        {
            float x=298+(i*157)%795,y=quiet?24+i*11:(motion*66+i*59)%216-40;
            if(x<576 || x>811)DrawCard(new Rect(x,y,34,48),(i*7)%52,false);
        }
    }

    void Elevator()
    {
        if(quiet || Page!=TowerPage.Lift || Age>=1.1f)return;
        float p=Age/1.1f;
        for(int i=0;i<16;i++)
        {
            float y=(i*137+1400*p)%1100-180;
            Box(287+(i*113)%862,y,3,95,new Color(1,.84f,.52f,.55f*Mathf.Sin(p*Mathf.PI)),2);
        }
        float curtain=Mathf.Sin(p*Mathf.PI)*.94f;
        Box(284,0,872,900,new Color(.12f,.045f,.11f,curtain));
        Txt(284,700-p*640,872,160,"↑   "+(run.floor+2).ToString("00"),92,new Color(1,.87f,.62f,curtain),true,true);
    }
}
