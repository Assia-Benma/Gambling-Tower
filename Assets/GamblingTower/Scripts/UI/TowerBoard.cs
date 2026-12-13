using static GameLocale;
using System;
using System.Linq;
using UnityEngine;

public sealed partial class TowerScreen
{
    static readonly int[] crops={10,122,239,372,491,628,7,119,237,369,492};
    static readonly int[] widths={89,101,117,99,114,117,86,103,114,96,112};
    static readonly string[] marks={"AA","D","0","K","VS","AS","D6","$","3","777","11"};
    float touched=-10;
    string lastHit="";
    float Age=>quiet?5:T-opened;
    float Since=>quiet?5:T-touched;
    static readonly Color Berry=Hex("852750"), Teal=Hex("16634F");
    void Label(Rect rect,string text,int size,Color color,bool book=false)
        =>Txt(rect.x,rect.y,rect.width,rect.height,text,size,color,true,book);
    bool Hot(string id,Rect rect,Action action)
    {
        if(action==null) return false;
        hits.Add((rect,id,action));
        return rect.Contains(mouse)&&!journal&&!paused;
    }
    float lineStart,lastWord;
    int seenLine=-1;
    bool completeLine,wasRevealing;
    int hoveredFace=-1;
    void DrawTable()
    {
        float scale=(900-C.upperHeight)/490f;
        Vector2 offset=new(720*(1-scale),C.upperHeight-394*scale);
        var old=GUI.matrix;
        var pos=mouse;
        int first=hits.Count;
        GUI.matrix=old*Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
        mouse=(pos-offset)/scale;
        LowerPanel();
        GUI.matrix=old;
        mouse=pos;
        for(int i=first;i<hits.Count;i++)
        {
            var h=hits[i];
            h.box.position=h.box.position*scale+offset;
            h.box.size*=scale;
            hits[i]=h;
        }
    }
    void Board()
    {
        Box(-80,0,1600,900,Color.black);
        Art(tower,-64,5,334,800,0,0,1,1,Color.white);
        SideArt();
        Dealer();
        float h=897-C.upperHeight;
        float crop=h*1.6f/872;
        Art(felt,284,C.upperHeight+3,872,h,0,(1-crop)/2,1,crop,Color.white);
        hoveredFace=hoveredCard=-1;
        DrawTable();
        Elevator();
        if(hoveredCard>=0 && !paused && !journal)
        {
            float x=Mathf.Clamp(mouse.x+17,-75,1300);
            float y=mouse.y>835?mouse.y-55:mouse.y+20;
            Box(x,y,210,43,Ink,8);
            Txt(x+4,y,202,43,CardName(hoveredCard),19,Paper,true);
        }
        if(hoveredFace>=0)
        {
            int i=hoveredFace;
            float y=Mathf.Clamp(mouse.y-46,C.upperHeight,789);
            Box(-46,y,314,102,Ink,12);
            Txt(-38,y+7,298,36,L(C.faces[i])+"  •  +"+C.power[i]+" "+L("de colère"),18,Gold,true);
            Txt(-35,y+42,292,52,L(C.faceHints[i]),19,Paper,false,true);
        }
    }
    void LowerPanel()
    {
        Box(495,412,500,452,Paper);
        Box(495,412,3,452,Ink);
        Box(992,412,3,452,Ink);
        Box(495,412,500,3,Ink);
        Box(495,861,500,3,Ink);
        Reactions();
        if(demo || Page==TowerPage.Brief && !run.Speed) Example();
        else if(Page==TowerPage.Play) Game();
        else if(Page==TowerPage.Intro)
        {
            Txt(531,483,431,94,L("Bienvenue"),40,Berry,true,true);
            Txt(532,584,428,91,"GAMBLING  TOWER",24,Ink,true,true);
            ContinueInk(run.introIndex+1<C.introduction.Length?L("Suite"):L("À la table"));
        }
        else if(Page==TowerPage.Brief)
        {
            Txt(544,462,421,79,run.Title,32,Berry,true,true);
            Txt(535,550,424,65,L("Prêt ? Place au sprint !"),29,Ink,true,true);
            Txt(535,620,424,43,L("Objectif")+" "+C.sprintGoal+"   •   "+L("Erreurs")+" "+C.strikes,21,Berry,true);
            Txt(547,699,412,40,run.Mystery?L("Mise")+"   "+HiddenMoney:L("Mise")+"   "+Money(run.stake)+"     "+L("/     Gain net   +")+Money(run.stake),19,Teal,true);
            ContinueInk(run.Mystery?L("Accepter"):L("Miser")+" "+Money(run.stake));
        }
        else if(Page==TowerPage.Result) Verdict();
        else Lift();
        Actions();

    }
    static readonly Vector2[] floorCenters={new(110,721),new(58,619),new(104,527),new(66,443),new(103,383),
        new(127,313),new(84,258),new(124,209),new(83,151),new(143,138),new(107,70)};
    void SideArt()
    {
        float rise=Page==TowerPage.Lift?Mathf.SmoothStep(0,1,Age/.95f):0;
        var pos=Vector2.Lerp(floorCenters[run.floor],floorCenters[Math.Min(10,run.floor+1)],rise);
        float radius=run.floor<5?18:14;
        Box(pos.x-radius,pos.y-radius,2*radius,2*radius,Ink,radius);
        radius-=4;
        Box(pos.x-radius,pos.y-radius,2*radius,2*radius,Gold,radius);
        Txt(-40,820,324,62,run.Free?L("MODE LIBRE"):L("ÉTAGE")+"   "+(run.floor+1)+"   /   11",22,Paper,true);
        Txt(1170,6,332,110,"7",83,Accent,true,true);
        Txt(1170,114,332,56,run.rage<30?L("Sereine"):run.rage<65?L("Crispée"):run.rage<90?L("Furieuse"):L("À bout"),26,Accent,true);
        for(int j=0;j<10;j++)
        {
            float x=1190+j*30;
            Box(x,193,25,26,Plum,3);
            Box(x,193,25*Mathf.Clamp01(run.rage/10f-j),26,Accent,3);
        }
        Txt(1170,233,332,44,L("Colère")+"   "+run.rage+" / 100",21,Accent,true);
        Art(banknote,1184,285,307,154,.14f,.29f,.73f,.366f,Color.white);
        float glitch=run.Mystery&&!quiet?Mathf.Sin(T*43)*Mathf.Max(0,1-Age)*9:0;
        Txt(1190+glitch,320,295,84,run.Balance,37,Ink,true,true);
        Txt(1170,439,332,50,run.Mystery?L("Mise")+"   "+HiddenMoney:L("Mise")+"   "+Money(run.stake),21,Gold,true);
        Txt(1170,523,332,84,run.Title,29,Paper,true,true);
        string info=run.taunt<0?"":L(C.faces[run.taunt]);
        if(Page==TowerPage.Play)
        {
            if(run.level==0)info=L("Paires")+"   "+run.round.pairs+" / "+run.round.memory.Length/2+"     "+L("Essais")+"   "+run.round.attempts;
            if(run.Speed)info=L("Objectif")+"   "+run.score+" / "+run.goal+"     "+L("Erreurs")+"   "+run.errors+" / "+run.MistakesAllowed;
            if(run.level==3)
            {
                Txt(1173,601,326,33,L("Combinaisons"),20,Gold,true);
                for(int i=0;i<9;i++)
                {
                    if(run.round.pairsAreHigh && i==7)continue;
                    int row=run.round.pairsAreHigh && i==8?7:i;
                    Txt(1173,635+row*23,326,23,(row+1)+"   "+L(config.texts.pokerHands[8-i]),17,Paper,true);
                }
                return;
            }
            if(run.level==4)info=L("Toi")+" "+run.round.playerScore+"   /   "+L("Maison")+" "+run.round.opponentScore;
        }
        Txt(1173,630,326,95,info,18,Accent,true);
    }
    void Dealer()
    {
        int n=run.expression;
        float strength=quiet?0:C.shake*run.rage/100f;
        float shock=Mathf.Max(0,1-(T-reacted)*1.7f);
        float dx=strength*(3+15*shock)*Mathf.Sin(T*43);
        float dy=strength*(2+10*shock)*Mathf.Cos(T*37);
        Color tint=Color.Lerp(Color.white,run.level==10?Color.Lerp(Rose,Mint,.5f+.5f*Mathf.Sin(quiet?0:T*3)):Rose,run.rage*.0048f)*run.stage.tint;
        float height=C.upperHeight;
        Box(284,0,872,height,Night);
        var background=run.stage.backdrop?run.stage.backdrop:room;
        float ratio=872f*background.height/(height*background.width);
        float u=Mathf.Min(1,ratio),v=Mathf.Min(1,1/ratio);
        Art(background,284,0,872,height,(1-u)/2,(1-v)/2,u,v,Color.Lerp(Color.white,Hex("B94D68"),run.floor/10f));
        if(run.Mystery) FallingCards();
        float bob=quiet?0:Mathf.Sin(T*2.7f)*3;
        float pop=quiet?0:shock*12+Mathf.Sin(Mathf.Min(1,Age*2.6f)*Mathf.PI)*8;
        float size=height-127+pop;
        if(faces)
            Art(faces,635+dx-pop,11+dy+bob-pop,170+2*pop,179+2*pop,(crops[n]+5)/760f,(n<6?36:227)/392f,(widths[n]-12)/760f,111/392f,tint);
        else
            Art(dealer[n],720+dx-size/2,dy+bob+3-pop*.5f,size,size,0,0,1,1,tint);
        if(Hot("talk",new Rect(620,0,210,height-144),()=>paused=true))
            Txt(534,43,116,52,"?",38,Berry,true,true);
        if(seenLine!=run.DialogueId || wasRevealing!=Revealing)
        {
            wasRevealing=Revealing; seenLine=run.DialogueId; lineStart=lastWord=T; completeLine=quiet;
        }
        float elapsed=T-lineStart;
        float panelY=height-137+(quiet?0:5*Mathf.Exp(-elapsed*9));
        var dialogue=new Rect(367,panelY,706,127);
        Box(dialogue.x,panelY,dialogue.width,dialogue.height,Ink,10);
        Box(371,panelY+4,698,119,Paper,7);
        Box(388,panelY-14,176,29,Berry,6);
        Txt(393,panelY-14,166,29,L(C.dealerName),17,Paper,true,true);
        string line=Revealing?(run.level==7?L("Et ils sont partis !"):L("Les jeux sont faits…")):Page==TowerPage.Brief || demo?run.Rules:run.speech;

        line??="";
        int length=quiet||completeLine?line.Length:Math.Min(line.Length,1+(int)(elapsed*C.lettersPerSecond));
        if(length>0 && length<line.Length && char.IsHighSurrogate(line[length-1]))length--;
        string visible=line.Substring(0,length);
        if(length<line.Length)
        {
            lastWord=T;
            if(T>nextLetter && !paused && !journal){Sound("tick_002",.095f);nextLetter=T+.068f;}
        }
        string prompt=demo?"":Page==TowerPage.Play?run.prompt:Page==TowerPage.Result?(Revealing?"":run.detail):
            Page==TowerPage.Lift?L("Étage")+" "+(run.floor+2):"";
        bool hasPrompt=!string.IsNullOrEmpty(prompt);
        Txt(390,panelY+16,660,hasPrompt?61:97,visible,21,Ink,false,true,TextAnchor.MiddleLeft);
        if(hasPrompt)Txt(390,panelY+77,660,40,prompt,18,Berry,true,false,TextAnchor.MiddleLeft);
        if(length<line.Length) Hot("dialogue",dialogue,()=>completeLine=true);
    }
    void Reactions()
    {
        var cam=new Rect(316,644,154,154);
        bool enabled=Page==TowerPage.Play && !demo && !run.Speed && !run.PokerShowdown && run.taunt<0;
        bool hover=Hot("cam",cam,enabled?()=>{choosingFace=!choosingFace;faceOpened=T;}:null);
        float jump=quiet?0:Mathf.Max(0,1-(T-reacted)*3)*16;
        Box(312,640-jump,162,162,hover?Gold:Wine,81);
        GUI.DrawTexture(new Rect(316,644-jump,154,154),expressions[Math.Max(0,run.taunt)],ScaleMode.StretchToFill,true,0,Color.white,0,77);
        Txt(295,806,196,47,run.taunt>=0?L(C.faces[run.taunt]):enabled?"Expressions":"",19,Paper,true);
        if(!enabled || !choosingFace)return;
        for(int i=0;i<5;i++)
        {
            int k=i;
            float drift=quiet?0:18*Mathf.Clamp01(1-(T-faceOpened-i*.024f)*7);
            var r=new Rect(i==4?356:316+81*(i%2),416+75*(i/2)+drift,69,69);
            bool over=Hot("face"+i,r,()=>run.Taunt(k));
            if(over){hoveredFace=i;Box(r.x-4,r.y-4,77,77,Gold,39);}
            GUI.DrawTexture(r,expressions[i],ScaleMode.StretchToFill,true,0,Color.white,0,35);
        }
    }
    bool Revealing=>Page==TowerPage.Result && (run.level==2 && Age<1.35f || run.level==7 && Age<1.65f);
    void Actions()
    {
        if(Page==TowerPage.Intro || Page==TowerPage.Lift && Age<1.1f || run.Broke && !Revealing)return;
        for(int i=0;i<4;i++)
        {
            string label=L(C.actions[i]);
            Action action=null;
            if(i==0 && Page==TowerPage.Play && run.level==5 && run.round.tableCard>=0)action=()=>run.Act(-1);
            if(i==0 && Page==TowerPage.Play && run.level==6 && run.score>0)action=()=>run.Act(1);
            if(i==1 && !run.Speed)
            {
                if(demo)label=L("Fermer");
                action=()=>{if(demo)demo=false;else ShowExample();};
            }
            if(i==2 && !Revealing && !(run.Speed && Page==TowerPage.Play))
            {
                if(Page!=TowerPage.Play){label=Page==TowerPage.Brief&&!run.Mystery?label:L("Suite");action=run.Advance;}
                else {label=L("Parler");action=()=>run.Chatter(true);}
            }
            if(run.Free && i==0 && action==null){label=L("Jeux");action=run.SelectGame;}
            if(run.Free && i==2 && Page==TowerPage.Result && !Revealing)
            {
                label=L("Au hasard");
                action=config.games.Any(g=>g && g.available && g.drawWeight>0)?run.RandomGame:null;
            }
            if(demo && i!=1 && i!=3)continue;
            if(i==3)action=()=>paused=true;
            if(action==null)continue;
            var area=new Rect(1007,464+i*92,131,66);
            bool over=Hot(i==3?"pause":"side"+i,area,action);
            Label(area,label,21,over?Gold:Paper);
            if(over)Box(area.x+16,area.yMax-12,area.width-32,2,Gold);
        }
    }
    void ContinueInk(string caption)
    {
        var box=new Rect(555,743,397,62);
        bool over=Hot("next",box,run.Advance);
        Label(box,caption,25,over?Teal:Berry,true);
    }
    void Lift()
    {
        int next=run.floor+1;
        float spin=Mathf.Max(0,1-Age);
        for(int j=0;j<3;j++)
        {
            var box=new Rect(563+132*j,495,111,150);
            Box(box.x,box.y,box.width,box.height,Gold,14);
            Label(box,L(spin>0?marks[((int)(T*16)+j)%11]:j==1?(next+1).ToString("00"):marks[run.order[next]]),31,Berry,true);
        }
        Txt(550,652,406,78,next==10?L("Plus de plafond !"):L(C.stages[run.order[next]].title),28,Ink,true,true);
        if(Age>=1.1f)ContinueInk(next==10?L("Traverser le plafond"):L("Monter"));
    }
    void Wheel(float x,float y,float radius,int number)
    {
        int count=run.round.definition.settings.rouletteNumbers;
        float age=T-opened;
        float spin=number<0?(quiet?0:T*.65f):(quiet?0:Mathf.Pow(Mathf.Max(0,1-age/1.35f),3)*13)-number*Mathf.PI*2/count;
        Box(x-radius,y-radius,radius*2,radius*2,Gold,radius);
        Box(x-radius+5,y-radius+5,radius*2-10,radius*2-10,Ink,radius-5);
        for(int i=0;i<count;i++)
        {
            float angle=spin+i*Mathf.PI*2/count;
            float dx=Mathf.Sin(angle)*(radius-18),dy=-Mathf.Cos(angle)*(radius-18);
            float dot=Mathf.Min(17,(radius-18)*5.5f/count);
            Box(x+dx-dot/2,y+dy-dot/2,dot,dot,i==0?Mint:i%2==0?Rose:Paper,dot/2);
        }
        Box(x-8,y-radius-6,16,19,Gold,3);
        Txt(x-radius,y-38,radius*2,76,number<0?"0 • "+(count-1):age<1.35f&&!quiet?"…":number.ToString(),number<0?23:38,Paper,true,true);
    }
    void Verdict()
    {
        if(run.level==7 && Revealing){Race(true);return;}
        if(run.level==2 && Age<1.35f){Wheel(750,607,129,run.round.rouletteNumber);return;}
        if(run.level==3){PokerSummary();return;}
        if(run.level==6 && run.step>0)Die(run.step,715,424,70);
        bool win=run.result==CasinoResult.Win;
        float slide=60*Mathf.Pow(Mathf.Max(0,1-Age*3),2);
        Txt(546,481+slide,419,100,win?L("Gagné !"):run.result==CasinoResult.Draw?L("Égalité"):L("Perdu"),46,win?Teal:Berry,true,true);
        Txt(547,575,418,63,run.Mystery?HiddenMoney:(win?"+":"")+Money(run.change),33,Ink,true,true);
        string sub=run.level switch{
            7 or 8 or 9=>run.detail,
            10=>win?L("La tour s'effondre."):run.detail,_=>run.Mystery?L("Solde inconnu"):run.cash==0?L("Caisse vide !"):L("Solde")+"   "+Money(run.cash)};
        Txt(544,648,419,81,sub,22,Ink,true);
        ContinueInk(run.Free?L(config.texts.retry):win?run.level==10?L("Ramasser l'objet"):L("Ascenseur"):L("Retenter"));
    }
    static string Card(int c)=>new[]{"2","3","4","5","6","7","8","9","10",French?"V":"J",French?"D":"Q",French?"R":"K","A"}[c%13]+"♣♦♥♠"[c/13];
    string Symbol(int i)=>L(C.reelLabels[i]);
    void Play(int i,Rect rect,string value,Color tint,bool live=true,int size=23,int card=-2)
    {
        string id="play"+i;
        bool over=Hot(id,rect,live?()=>run.Act(i):null);
        float progress=Mathf.Clamp01((Age-.032f*Math.Abs(i))*3.5f);
        float bounce=quiet?0:Mathf.Sin(progress*Mathf.PI)*13;
        float flip=!run.Speed && lastHit==id && Since<.32f?Mathf.Sin(Since/.32f*Mathf.PI):0;
        var dest=rect;
        dest.y-=bounce+(over?7:0);
        dest.x+=rect.width*.36f*flip;dest.width*=1-.72f*flip;
        if(card!=-2)
        {
            if(tint==Rose)dest.y-=14;
            DrawCard(dest,card,over || tint==Rose || tint==Gold);
            if(run.level==5 && live || run.level==3 && tint==Mint)
                Box(dest.center.x-13,dest.yMax,26,6,Teal,3);
            if(tint==Mint && run.level==0)Box(dest.center.x-13,dest.yMax-4,26,6,Teal,3);
            return;
        }
        Box(dest.x,dest.y,dest.width,dest.height,over?Gold:tint==Paper?Hex("EDD4B0"):tint,4);
        if(run.level==2)
        {
            Chip(i,dest.center.x,dest.y+33,50);
            dest.y+=57;
            dest.height-=57;
        }
        if(flip<.8f) Label(dest,value,size,live?Ink:Berry,true);
    }
    void Link(int i,string title,float y=739)
    {
        var rect=new Rect(551,y,405,63);
        bool over=Hot("play"+i,rect,()=>run.Act(i));
        Label(rect,title,23,over?Teal:Berry,true);
    }
    void Hand(System.Collections.Generic.List<int> hand,float y,bool hidden,Func<int,Color> color,Func<int,bool> live)
    {
        int count=hand.Count;
        int n=Math.Min(count,7);
        if(n==0)return;
        float w=Mathf.Min(83,429f/n);
        for(int i=0;i<count;i++)
            Play(i,new Rect(755-w*n/2+(i%n)*w,y+90*(i/n),w-3,85),hidden?"?":Card(hand[i]),color(i),live(i),21,hidden?-1:hand[i]);
    }
    void Game()
    {
        if(run.Speed){SprintBoard();return;}
        var r=run.round;
        switch(run.level)
        {
            case 0:
                int count=r.memory.Length,cols=count/2;
                for(int j=0;j<count;j++)
                {
                    bool show=r.revealed[j];
                    var rect=new Rect(540+j%cols*(430f/cols),465+j/cols*126,420f/cols-2,115);
                    Play(j,rect,show?"ARDV9876"[r.memory[j]].ToString():"",r.matched[j]?Mint:show?Paper:run.hint==j?Gold:Color.white,
                        !r.WaitingForMemoryReset&&!show,28,show?new[]{12,24,36,48,8,20,32,44}[r.memory[j]]:-1);
                }
                if(r.WaitingForMemoryReset)Link(-1,L("Retourner"),752);
                break;
            case 1:
                Txt(546,419,409,34,L("Pioche ici")+"  ↓",17,Berry,true);
                Hand(r.opponent,454,true,i=>Paper,i=>true);
                Hand(r.player,635,false,i=>Color.white,i=>false);break;
            case 2:
                Wheel(751,558,105,-1);
                Txt(540,791,421,48,"× 1                    × 1                    × 3",17,Teal,true);
                for(int j=0;j<3;j++) Play(j,new Rect(551+j*139,675,126,108),new[]{L("Pair"),L("Impair"),L("Zéro ×3")}[j],new[]{Rose,Gold,Mint}[j],true,20);
                break;
            case 3:
                if(run.PokerShowdown)PokerSummary();else PokerPlay();
                break;
            case 4:
                Play(0,new Rect(582,486,131,164),r.lastPlayer<0?"?":Card(r.lastPlayer),Mint,false,35,r.lastPlayer);
                Play(1,new Rect(796,486,131,164),r.lastOpponent<0?"?":Card(r.lastOpponent),Paper,false,35,r.lastOpponent);
                Txt(548,651,414,79,L("Toi      /      Maison")+"\n"+r.player.Count+" "+L("cartes restantes"),19,Ink,true);
                Link(-1,L("Retourner"));break;
            case 5:
                int n=Math.Min(7,r.player.Count);
                for(int j=0;j<r.player.Count;j++)
                {
                    float w=Math.Min(77,427f/n);
                    bool can=r.CanPlayPresident(r.player[j]);
                    Play(j,new Rect(753-w*n/2+j%n*w,509+j/n*60,w-3,57),Card(r.player[j]),can?Mint:Color.white,can,16,r.player[j]);
                }
                Txt(546,453,413,49,L("À battre :")+" "+(r.tableCard<0?L("Libre"):Card(r.tableCard))+"    "+L("•    Maison :")+" "+r.opponent.Count,19,Ink,true);
                if(r.tableCard>=0) Link(-1,L("Passer"));break;
            case 6:
                float angle=lastHit=="play0" && Since<.5f?Mathf.Pow(1-Since*2,2)*360:0;
                var matrix=GUI.matrix;
                var pivot=new Vector3(753,543,0);
                GUI.matrix=matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Translate(-pivot);
                Die(angle>0?1+(int)(Since*24)%6:Math.Max(1,run.step),691,481,124);
                GUI.matrix=matrix;
                Txt(548,618,410,62,L("Toi")+" "+run.score+" / "+run.target+"     "+L("Maison")+" "+run.house,24,Ink,true);
                Txt(535,678,427,30,run.score>run.house?L("Tu es devant !"):L("Marge")+" +"+(run.target-run.score),17,Teal,true);
                Link(0,L("Lancer"),710);
                if(run.score>0)Link(1,L("Bloquer"),773);break;
            case 7:
                Race(false);break;
        }
    }
}
