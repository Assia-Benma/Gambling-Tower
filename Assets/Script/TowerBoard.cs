using System;
using System.Linq;
using UnityEngine;

public sealed partial class TowerScreen
{
    static readonly int[] crops={10,122,239,372,491,628,7,119,237,369,492};
    static readonly int[] widths={89,101,117,99,114,117,86,103,114,96,112};
    static readonly Rect[] cards={
        new(532,394,56,86),new(616,396,47,83),new(694,395,46,75),
        new(531,497,62,70),new(626,490,48,77),new(704,485,53,70)};
    static readonly string[] marks={"AA","D","0","K","VS","AS","D6","$","3","777","11"};
    float touched=-10;
    string lastHit="",tooltip;
    float Age=>quiet?5:T-opened;
    float Since=>quiet?5:T-touched;
    static readonly Color Berry=Hex("852750"), Teal=Hex("16634F");
    static readonly Rect Lower=new(284,378,872,522);
    static Rect OnSheet(Rect src)=>new(Lower.x+(src.x-390)*Lower.width/500,
        Lower.y+(src.y-345)*Lower.height/299,src.width*Lower.width/500,src.height*Lower.height/299);
    void Slice(Rect src,Rect dest,Color tint)
        =>Art(room,dest.x,dest.y,dest.width,dest.height,src.x/1250f,src.y/644f,src.width/1250f,src.height/644f,tint);
    void Label(Rect rect,string text,int size,Color color,bool book=false)
        =>Txt(rect.x,rect.y,rect.width,rect.height,text,size,color,true,book);
    bool Hot(string id,Rect rect,string description,Action action)
    {
        if(action==null) return false;
        hits.Add((rect,id,action));
        bool over=rect.Contains(mouse)&&!journal&&!paused;
        if(over) tooltip=description;
        return over;
    }
    float lineStart,lastWord;
    int seenLine=-1;
    bool completeLine;
    void Panel(float scale,float shift,Action paint)
    {
        var old=GUI.matrix; var pos=mouse; int first=hits.Count;
        GUI.matrix=old*Matrix4x4.TRS(new Vector3(0,shift,0),Quaternion.identity,new Vector3(1,scale,1));
        mouse.y=(pos.y-shift)/scale;
        paint();
        GUI.matrix=old;mouse=pos;
        for(int i=first;i<hits.Count;i++)
        {
            var h=hits[i];h.box.y=h.box.y*scale+shift;h.box.height*=scale;hits[i]=h;
        }
    }
    void Board()
    {
        tooltip="";
        Box(0,0,1440,900,Color.black);
        // todo: changer les images quand on les aura mdrrrrrrrrrrrrrrrr
        Slice(new Rect(0,0,248,644),new Rect(0,0,283,900),Color.white);
        Slice(new Rect(1035,0,215,644),new Rect(1156,0,284,900),Color.white);
        SideArt();
        Panel(C.upperHeight/378f,0,Dealer);
        float scale=(900-C.upperHeight)/522f;
        Panel(scale,900*(1-scale),LowerPanel);
        Txt(1166,769,264,111,tooltip.Length>0?tooltip:"",19,Paper,true,true);
    }
    void LowerPanel()
    {
        Slice(new Rect(390,345,500,299),Lower,Color.white);
        Reactions();
        bool memory=Page==TowerPage.Play && run.level==0 && run.round.memory.Length==6;
        if(!memory) Slice(new Rect(600,415,12,25),OnSheet(new Rect(528,386,253,189)),Color.white);
        if(Page==TowerPage.Play) Game();
        else if(Page==TowerPage.Brief)
        {
            Txt(544,462,421,79,run.stage.title,32,Berry,true,true);
            Txt(544,551,421,120,run.speech,23,Ink,false,true);
            Txt(547,699,412,40,"Mise   "+run.stake+" $     /     Gain net   +"+run.stake+" $",19,Teal,true);
            ContinueInk("Miser "+run.stake+" $");
        }
        else if(Page==TowerPage.Result) Verdict();
        else Lift();
        Actions();

    }
    void SideArt()
    {
        float lift=Page==TowerPage.Lift?Mathf.SmoothStep(0,1,Age/.95f):0;
        Box(1156,0,284,316,Color.black);
        Box(0,809,284,91,Color.black);
        Box(224,733,60,90,Color.black);
        Txt(1169,42,258,58,C.dealerName,28,Paper,true,true);
        Txt(1170,115,256,61,run.rage<30?"Sereine":run.rage<65?"Crispée":run.rage<90?"Furieuse":"À bout",26,Accent,true);
        for(int j=0;j<11;j++) Box(1179+j*22,203,17,28,j<=run.expression?Accent:Plum,4);
        float y=764-(run.floor+lift)*68;
        for(int i=0;i<11;i++)
        {
            float line=764-i*68;
            var spot=new Rect(56,line-24,164,50);
            if(spot.Contains(mouse))tooltip=i<=run.floor?C.stages[run.order[i]].title:"Étage inconnu";
            if(Mathf.Abs(line-y)>36)Label(spot,i<=run.floor?marks[run.order[i]]:"?",20,i<=run.floor?Mint:Dust);
        }
        Txt(20,y-29,237,58,"›   "+(run.floor+1+Mathf.RoundToInt(lift)).ToString("00")+"   ‹",40,Gold,true,true);
        Txt(6,820,274,62,"ÉTAGE   "+(run.floor+1)+"   /   11",22,Paper,true);
        Slice(new Rect(1190,253,12,28),new Rect(1193,344,203,75),new Color(.65f,.7f,.65f));
        Label(new Rect(1194,340,201,77),run.cash+" $",32,Gold,true);
        Txt(1166,446,264,50,"Mise   "+run.stake+" $",21,Gold,true);
        Txt(1167,278,262,44,"Colère   "+run.rage+" / 100",21,Accent,true);
        Txt(1169,506,258,84,run.stage.title,29,Paper,true,true);
        string info=run.taunt<0?"":C.faces[run.taunt];
        if(Page==TowerPage.Play)
        {
            if(run.level==0)info="Paires   "+run.round.pairs+" / "+run.round.memory.Length/2+"\nEssais   "+run.round.attempts+"\n"+info;
            if(run.level==7||run.level==8)info="Toi "+run.score+" • Maison "+run.errors+"\nBut : "+run.goal+" points\n"+info;
            if(run.level==10)info="Verrous   "+run.score+" / "+run.goal+"\n"+info;
        }
        Txt(1170,591,256,166,info,20,Accent,true);
    }
    void Dealer()
    {
        int n=run.expression;
        float strength=quiet?0:C.shake*run.rage/100f;
        float shock=Mathf.Max(0,1-(T-reacted)*1.7f);
        float dx=strength*(3+15*shock)*Mathf.Sin(T*43);
        float dy=strength*(2+10*shock)*Mathf.Cos(T*37);
        Color tint=Color.Lerp(Color.white,run.level==10?Color.Lerp(Rose,Mint,.5f+.5f*Mathf.Sin(quiet?0:T*3)):Rose,run.rage*.0048f)*run.stage.tint;
        if(run.level!=10 || Page==TowerPage.Brief || run.score==0)
        {
            if(run.stage.backdrop) Art(run.stage.backdrop,284+dx,dy,872,375,0,0,1,1,tint);
            else Slice(new Rect(249,0,785,339),new Rect(284+dx,dy,872,375),tint);
        }
        else for(int i=0;i<12;i++)
        {
            float gone=run.level==10&&Page!=TowerPage.Brief?Mathf.Clamp01(12f*run.score/C.roofLocks-i):0;
            float drift=gone*380*Mathf.SmoothStep(0,1,Since/.6f);
            if(gone>0 && run.score>1 && i<12f*(run.score-1)/C.roofLocks)drift=380;
            if(run.stage.backdrop) Art(run.stage.backdrop,284+dx+i*72.67f,dy-drift,74,375,i/12f,0,1/12f,1,tint);
            else Slice(new Rect(249+i*65.4f,0,65.6f,339),new Rect(284+dx+i*72.67f,dy-drift,74,375),tint);
        }
        float bob=quiet?0:Mathf.Sin(T*2.7f)*3;
        float pop=quiet?0:shock*12+Mathf.Sin(Mathf.Min(1,Age*2.6f)*Mathf.PI)*8;
        var head=new Rect(656+dx-pop,9+dy+bob-pop,168+2*pop,179+2*pop);
        if(n>0 || run.taunt>=0 || run.stage.backdrop)
            Art(faces,head.x,head.y,head.width,head.height,crops[n]/760f,(n<6?33:222)/392f,widths[n]/760f,119/392f,tint);
        if(Hot("talk",new Rect(625,0,237,209),"La croupière • Relire la règle",()=>paused=true))
            Txt(534,43,116,52,"?",38,Berry,true,true);
        Slice(new Rect(923,5,96,129),new Rect(1033,6,104,144),Color.white);
        Txt(995,116-run.rage*1.12f,40,40,"›",36,Berry,true);
        if(seenLine!=run.DialogueId)
        {
            seenLine=run.DialogueId; lineStart=lastWord=T; completeLine=quiet;
        }
        float elapsed=T-lineStart;
        float panelY=191+dy+(quiet?0:10*Mathf.Exp(-elapsed*9));
        Box(328+dx,panelY,784,179,Ink,10);
        Box(333+dx,panelY+5,774,169,Paper,8);
        Box(351+dx,panelY-15,260,36,Berry,7);
        Txt(356+dx,panelY-15,250,36,C.dealerName,19,Paper,true,true);
        string line=Page==TowerPage.Brief?run.Rules:run.speech;
        if(Page==TowerPage.Lift)line=run.Expand(C.liftLine);
        line??="";
        int length=quiet||completeLine?line.Length:Math.Min(line.Length,1+(int)(elapsed*C.lettersPerSecond));
        if(length>0 && length<line.Length && char.IsHighSurrogate(line[length-1]))length--;
        string visible=line.Substring(0,length);
        if(length<line.Length)lastWord=T;
        Txt(356+dx,panelY+25,729,Page==TowerPage.Brief?132:84,visible,23,Ink,false,true,TextAnchor.MiddleLeft);
        if(Page!=TowerPage.Brief)
            Txt(356+dx,panelY+111,716,52,Page==TowerPage.Play?run.prompt:Page==TowerPage.Result?run.detail:"Étage "+(run.floor+2),19,Berry,true,false,TextAnchor.MiddleLeft);
        Txt(1066+dx,panelY+126,32,31,length<line.Length?"…":"›",23,Berry,true);
        Hot("dialogue",new Rect(328,panelY,784,179),"Lire la suite",()=>{
            if(length<line.Length)completeLine=true;
            else if(Page==TowerPage.Play)run.Chatter(true);
            else {lineStart=T;completeLine=false;}
        });
    }
    void Reactions()
    {
        for(int i=0;i<6;i++)
        {
            int k=i;
            var src=new Rect(401+56*(k%2),361+44*(k/2),52,42);
            Rect place=OnSheet(src);
            bool enabled=Page==TowerPage.Play && run.taunt<0;
            bool hover=Hot("face"+i,place,C.faces[i]+"   +"+C.power[i]+" de colère",enabled?()=>run.Taunt(k):null);
            if(hover || run.taunt==i)
            {
                place.x-=3;place.width+=6;place.y-=3;place.height+=6;
                Slice(src,place,hover?Gold:Rose);
            }
        }
        var cam=OnSheet(new Rect(401,535,99,92));
        if(run.taunt>=0)
        {
            float jump=quiet?0:Mathf.Sin(Mathf.Min(1,(T-reacted)*2)*Mathf.PI)*22;
            Slice(new Rect(404+56*(run.taunt%2),362+44*(run.taunt/2),46,40),
                new Rect(cam.x+23,cam.y+16-jump,cam.width-46,cam.height-33),Paper);
        }
        Hot("cam",cam,"Silly Cam",()=>{if(Page==TowerPage.Play&&run.taunt<0)run.Taunt(4);});
    }
    void Actions()
    {
        for(int i=0;i<5;i++)
        {
            var area=OnSheet(new Rect(809,348+i*31.5f,79,31));
            area.y=Lower.y+new[]{12,100,193,295,394}[i];area.height=80;
            string label=C.actions[i];
            Action action=null;
            if(i==0 && Page==TowerPage.Play && run.taunt<0)action=()=>run.Taunt(4);
            if(i==1 && Page==TowerPage.Play && run.level==5 && run.round.tableCard>=0)action=()=>run.Act(-1);
            if(i==1 && Page==TowerPage.Play && run.level==6 && run.score>0)action=()=>run.Act(1);
            if(action==null && i<=1 && area.Contains(mouse))tooltip=i==0?"Grimace indisponible":"Pas de passe sur ce coup.";
            if(i==2){action=()=>paused=true;}
            if(i==3)
            {
                if(Page!=TowerPage.Play && !(run.level==2 && Page==TowerPage.Result && Age<1.35f))
                {label=Page==TowerPage.Brief?C.actions[3]:"Suite";action=run.Advance;}
                else if(Page==TowerPage.Play && (run.level==3||run.level==4||run.level==0&&run.round.WaitingForMemoryReset))
                {label=run.level==3?"Changer":"Tirer";action=()=>run.Act(-1);}
                else {label="Parler";action=()=>run.Chatter(true); }
            }
            if(i==4){action=()=>paused=true;}
            bool over=Hot(i==4?"pause":"side"+i,area,label,action);
            {
                var field=new Rect(area.x+34,area.y-10,area.width-28,area.height+24);
                Slice(new Rect(600,415,12,25),field,Color.white);
                Label(field,label,19,action==null?Color.gray:over?Berry:Ink,true);
            }
            if(over)Txt(area.x-9,area.y,42,area.height,"×",39,Berry,true);
        }
    }
    void ContinueInk(string caption)
    {
        var box=new Rect(555,743,397,62);
        bool over=Hot("next",box,caption,run.Advance);
        Label(box,"›  "+caption+"  ‹",over?29:25,over?Teal:Berry,true);
    }
    void Lift()
    {
        int next=run.floor+1;
        float spin=Mathf.Max(0,1-Age);
        for(int j=0;j<3;j++)
        {
            var box=new Rect(563+132*j,495,111,150);
            Slice(cards[j],box,Paper);
            Label(box,spin>0?marks[((int)(T*16)+j)%11]:j==1?(next+1).ToString("00"):marks[run.order[next]],31,Berry,true);
        }
        Txt(550,652,406,78,next==10?"Plus de plafond !":C.stages[run.order[next]].title,28,Ink,true,true);
        ContinueInk(next==10?"Traverser le plafond":"Monter");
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
        Txt(x-radius,y-38,radius*2,76,number<0?"0 – "+(count-1):age<1.35f&&!quiet?"…":number.ToString(),number<0?23:38,Paper,true,true);
    }
    void Verdict()
    {
        if(run.level==2 && Age<1.35f){Wheel(750,607,129,run.round.rouletteNumber);return;}
        bool win=run.result==CasinoResult.Win;
        float slide=60*Mathf.Pow(Mathf.Max(0,1-Age*3),2);
        Txt(546,481+slide,419,100,win?"Gagné !":run.change==0?"Égalité":"Perdu",46,win?Teal:Berry,true,true);
        Txt(547,575,418,63,(win?"+":"")+run.change+" $",33,Ink,true,true);
        string sub=run.level switch{
            3=>"Toi   "+string.Join("  ",run.round.player.Select(Card))+"\nMaison   "+string.Join("  ",run.round.opponent.Select(Card)),
            9=>string.Join("    /    ",run.reels.Select(Symbol)),
            10=>"La tour s'effondre.",_=>run.cash==0?"Avance de la maison : "+C.credit+" $":"Solde   "+run.cash+" $"};
        Txt(544,648,419,81,sub,22,Ink,true);
        ContinueInk(win?run.level==10?"Ramasser l'objet":"Ascenseur":"Retenter");
    }
    static string Card(int c)=>new[]{"2","3","4","5","6","7","8","9","10","V","D","R","A"}[c%13]+"♣♦♥♠"[c/13];
    string Symbol(int i)=>C.reelLabels[i];
    void Play(int i,Rect rect,string value,Color tint,bool live=true,int size=23,bool original=false)
    {
        string id="play"+i;
        bool over=Hot(id,rect,value=="?"||value==""?"Choisir cette carte":value,live?()=>run.Act(i):null);
        float progress=Mathf.Clamp01((Age-.032f*Math.Abs(i))*3.5f);
        float bounce=quiet?0:Mathf.Sin(progress*Mathf.PI)*13;
        float flip=lastHit==id && Since<.32f?Mathf.Sin(Since/.32f*Mathf.PI):0;
        var dest=rect;
        dest.y-=bounce+(over?7:0);
        dest.x+=rect.width*.36f*flip;dest.width*=1-.72f*flip;
        if(!original || tint!=Color.white || over || bounce>0 || flip>0)
        {
            if(original)Slice(new Rect(600,415,12,25),rect,Color.white);
            Slice(cards[Math.Abs(i)%6],dest,over?Gold:tint);
        }
        if(flip<.8f) Label(dest,value,size,live?Ink:Berry,true);
    }
    void Link(int i,string title,float y=739)
    {
        var rect=new Rect(551,y,405,63);
        bool over=Hot("play"+i,rect,title,()=>run.Act(i));
        Label(rect,"›  "+title+"  ‹",over?26:23,over?Teal:Berry,true);
    }
    void Hand(int count,float y,Func<int,string> label,Func<int,Color> color,Func<int,bool> live)
    {
        int n=Math.Min(count,7);
        if(n==0)return;
        float w=Mathf.Min(83,429f/n);
        for(int i=0;i<count;i++)
            Play(i,new Rect(755-w*n/2+(i%n)*w,y+90*(i/n),w-3,85),label(i),color(i),live(i),n>5?16:21);
    }
    void Game()
    {
        var r=run.round;
        switch(run.level)
        {
            case 0:
                int count=r.memory.Length,cols=count/2;
                for(int j=0;j<count;j++)
                {
                    bool show=r.revealed[j];
                    var rect=count==6?OnSheet(cards[j]):new Rect(540+j%cols*(430f/cols),465+j/cols*126,420f/cols-2,115);
                    Play(j,rect,show?"ARDV9876"[r.memory[j]].ToString():"",r.matched[j]?Mint:show?Paper:run.hint==j?Gold:Color.white,
                        !r.WaitingForMemoryReset&&!show,28,count==6);
                }
                if(r.WaitingForMemoryReset)Link(-1,"Retourner",752);
                break;
            case 1:
                Hand(r.opponent.Count,454,i=>"?",i=>Paper,i=>true);
                Hand(r.player.Count,635,i=>Card(r.player[i]),i=>Color.white,i=>false);break;
            case 2:
                Wheel(751,558,105,-1);
                for(int j=0;j<3;j++) Play(j,new Rect(551+j*139,675,126,108),new[]{"Pair","Impair","Zéro ×3"}[j],new[]{Rose,Gold,Mint}[j],true,20);
                break;
            case 3:
                Hand(5,508,i=>Card(r.player[i]),i=>r.pokerSelection[i]?Rose:Paper,i=>true);
                Txt(548,603,412,112,"En rouge : "+r.pokerSelection.Count(x=>x)+" à remplacer",21,Berry,true);
                Link(-1,"Échanger et comparer");break;
            case 4:
                Play(0,new Rect(582,486,131,164),r.lastPlayer<0?"?":Card(r.lastPlayer),Mint,false,35);
                Play(1,new Rect(796,486,131,164),r.lastOpponent<0?"?":Card(r.lastOpponent),Paper,false,35);
                Txt(548,651,414,79,"Toi      /      Maison\n"+r.player.Count+" cartes restantes",19,Ink,true);
                Link(-1,"Retourner");break;
            case 5:
                int n=Math.Min(7,r.player.Count);
                for(int j=0;j<r.player.Count;j++)
                {
                    float w=Math.Min(77,427f/n);
                    bool can=r.CanPlayPresident(r.player[j]);
                    Play(j,new Rect(753-w*n/2+j%n*w,509+j/n*60,w-3,57),Card(r.player[j]),can?Mint:Color.white,can,16);
                }
                Txt(546,453,413,49,"À battre : "+(r.tableCard<0?"Libre":Card(r.tableCard))+"    •    Maison : "+r.opponent.Count,19,Ink,true);
                if(r.tableCard>=0) Link(-1,"Passer");break;
            case 6:
                float angle=Since<.5f?Mathf.Pow(1-Since*2,2)*360:0;
                var matrix=GUI.matrix;
                var pivot=new Vector3(753,543,0);
                GUI.matrix=matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Translate(-pivot);
                Play(2,new Rect(691,477,124,132),run.step==0?"?":run.step.ToString(),Gold,false,47);
                GUI.matrix=matrix;
                Txt(548,618,410,62,"Toi "+run.score+" / "+run.target+"     Maison "+run.house,24,Ink,true);
                Link(0,"Lancer",677);
                if(run.score>0)Link(1,"Bloquer",743);break;
            case 7:
                Hand(run.bids.Count,492,i=>run.bids[i].ToString(),i=>Paper,i=>true);
                Txt(547,691,409,99,run.detail,22,Berry,true);break;
            case 8:
                for(int j=0;j<3;j++)
                {
                    float progress=run.preview?1:Mathf.SmoothStep(0,1,Since/.68f);
                    int start=j==run.from?run.to:j==run.to?run.from:j;
                    float arc=Mathf.Sin(progress*Mathf.PI)*55*Math.Sign(start-j);
                    var box=new Rect(557+Mathf.Lerp(start,j,progress)*136,510+arc,119,145);
                    Play(j,box,run.preview&&j==run.ball?"●":(j+1).ToString(),Paper,!run.preview&&progress>=1,33);
                }
                if(run.preview)Link(3,"Mélanger",661);
                Txt(545,727,413,65,run.detail,21,Berry,true);break;
            case 9:
                for(int j=0;j<3;j++)
                {
                    bool spin=run.reels[j]<0;
                    float jump=spin&&!quiet?Mathf.Sin(22*T+j)*8:0;
                    Play(j,new Rect(551+j*139,499+jump,127,162),Symbol(spin?((quiet?0:(int)(T*8))+j)%C.symbols:run.reels[j]),spin?Gold:Paper,spin||run.step==3,27);
                }
                Txt(550,692,399,85,run.step==3?"Ordre circulaire   "+string.Join(" › ",C.reelLabels.Take(C.symbols))+"\nRelances : "+run.spins:"Bloque les trois rouleaux.",22,Ink,true);break;
            case 10:
                for(int j=0;j<3;j++)Play(j,new Rect(549+j*138,508,125,155),run.choices[j].ToString(),Paper,true,33);
                Txt(545,690,413,90,run.detail,21,Berry,true);break;
        }
    }
}
