using static GameLocale;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class TowerScreen : MonoBehaviour
{
    static string SaveKey=>Prefix+"checkpoint";
    static string Prefix {
        get {
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("Tour.Play.Pending",false))return "Tour.test.";
#endif
            return "Tour.11.";
        }
    }
    static Color Hex(string code){ ColorUtility.TryParseHtmlString("#"+code,out var c); return c; }
    static readonly Color Ink=Hex("191321"), Night=Hex("100F18"), Wine=Hex("342134"), Plum=Hex("493049"),
        Gold=Hex("FFCF69"), Paper=Hex("FFF0D5"), Rose=Hex("FF706D"), Mint=Hex("80E4C2"), Dust=Hex("C9AFC2");
    readonly List<(Rect box,string id,Action click)> hits=new();
    CasinoConfig config;
    public TowerRun run { get; private set; }
    TowerSettings C=>run.cfg;
    TowerPage Page=>run.page;
    float T=>Time.unscaledTime;
    float opened,reacted,zoom;
    Vector2 origin,mouse;
    bool paused,journal,quiet;
    int offset;
    Font serif,sans;
    GUIStyle style;
    Texture2D faces,titleScreen,sketch,portrait,room,felt,tower,banknote;
    Color Accent=>Color.Lerp(Mint,Rose,run.rage/100f);
#if UNITY_EDITOR
    void OnEnable()
    {
        if(!Application.isPlaying || run!=null || !GetComponent<Main_menu>()) return;
        UnityEditor.EditorApplication.delayCall+=RecoverAfterReload;
    }
    void RecoverAfterReload()
    {
        if(!this || !Application.isPlaying || run!=null)return;
        var settings=GetComponent<Main_menu>().configuration;
        if(!settings)return;
        if(serif) Destroy(serif);
        if(sans) Destroy(sans);
        paused=journal=false;
        Open(settings);
        Debug.Log("TOUR_RELOAD_OK");
    }
#endif
    public void Open(CasinoConfig data)
    {
        config=data;
        run=new TowerRun(data,Environment.TickCount);
#if UNITY_EDITOR
        int selected=UnityEditor.SessionState.GetInt("Casino.PreviewGame",-1);
        UnityEditor.SessionState.EraseInt("Casino.PreviewGame");
        if(selected==-2) run.SelectGame();
        else if(selected>=0) run.PrepareFree(data.games.First(g=>g && (int)g.game==selected));
#endif
        LoadPresentation();
        faces=C.expressions;
        portrait=C.portrait;
        titleScreen=C.table?C.table:Resources.Load<Texture2D>("Tour/Art/TitleScreen");
        sketch=Resources.Load<Texture2D>("Tour/Art/MenuSketch");
        banknote=Resources.Load<Texture2D>("Tour/Art/Money");
        tower=Resources.Load<Texture2D>("Tour/Art/Tower");
        felt=Resources.Load<Texture2D>("Tour/Art/Table");
        room=C.scenery?C.scenery:Resources.Load<Texture2D>("Tour/Art/Background");
#if UNITY_WEBGL && !UNITY_EDITOR
        serif=sans=Resources.Load<Font>("Tour/DejaVuSans");
#else
        serif=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","DejaVu Serif"},64);
        sans=Font.CreateDynamicFontFromOSFont(new[]{"Arial","Segoe UI Symbol","Liberation Sans","DejaVu Sans"},32);
#endif
        quiet=PlayerPrefs.GetInt("Tour.still")==1;
        demoStart=opened=T;
    }
#if !UNITY_WEBGL || UNITY_EDITOR
    void OnDestroy(){if(serif) Destroy(serif); if(sans) Destroy(sans);}
#endif
    void Checkpoint()
    {
        if(run.Free || Page==TowerPage.Selection)return;
        if(Page==TowerPage.Paper){PlayerPrefs.DeleteKey(SaveKey);}
        else if(Page==TowerPage.Prize)
        {
            PlayerPrefs.DeleteKey(SaveKey);
            prize=config.PickReward(new System.Random().NextDouble());
            if(prize!=null)PlayerPrefs.SetInt(Key(prize),Copies(prize)+1);
        }
        else if(Page==TowerPage.Brief || Page==TowerPage.Result)
        {
            PlayerPrefs.SetString(SaveKey,run.Save());
        }
        else return;
        PlayerPrefs.Save();
    }
    void Resume()
    {
        if(!run.Load(PlayerPrefs.GetString(SaveKey)))run.Fresh();
    }
    void Update()
    {
        if(run==null || zoom<=0) return;
        if(!paused && !journal && Page==TowerPage.Play && run.Speed)
        {
            int seconds=Mathf.CeilToInt(run.remaining);
            if(run.Tick(Time.unscaledDeltaTime))
            {
                hits.Clear();
                if(Page==TowerPage.Result){opened=T;Feedback("timeout",TowerPage.Play);Checkpoint();}
                else Sound("error_004");
                return;
            }
            if(seconds<=2 && seconds!=Mathf.CeilToInt(run.remaining))
                Sound("tick_002");
        }
        if(!paused&&!journal && run.Broke && !Revealing && T-opened>=(run.level==7?4.6f:3.1f))
        {
            hits.Clear();run.Advance();demoStart=opened=T;Checkpoint();Sound("card-shuffle");return;
        }
        if(!paused&&!journal&&!demo&&Page==TowerPage.Play && seenLine==run.DialogueId && T-lastWord>C.chatterDelay)
        { run.Chatter(true); lastWord=T; }
        var kb=Keyboard.current;
        if(kb!=null && kb.f3Key.wasPressedThisFrame){journal=!journal;offset=0;hits.Clear();return;}
        if(kb!=null && kb.escapeKey.wasPressedThisFrame)
        {
            if(demo && !paused)demo=false; else if(choosingFace) choosingFace=false; else if(journal) journal=false; else if(Page==TowerPage.Collection && inspected!=null)inspected=null; else if(Page==TowerPage.Selection || Page==TowerPage.Collection) run.Menu(); else if(Page!=TowerPage.Menu) paused=!paused;
            hits.Clear(); return;
        }
        var m=Mouse.current;
        if(m==null) return;
        var p=m.position.ReadValue();
        mouse=(new Vector2(p.x,Screen.height-p.y)-origin)/zoom;
        if(journal) offset=Mathf.Clamp(offset+(int)Mathf.Sign(m.scroll.ReadValue().y)*(m.scroll.ReadValue().y==0?0:2),0,Math.Max(0,run.log.Count-16));
        if(m.leftButton.wasPressedThisFrame) Press(mouse);
    }
    public bool Press(Vector2 point)
    {
        for(int i=hits.Count-1;i>=0;i--)
        {
            if(!hits[i].box.Contains(point)) continue;
            var hit=hits[i]; hits.Clear();
            var before=Page; int rage=run.rage;
            touched=T;lastHit=hit.id;
            hit.click();
            Feedback(hit.id,before);
            if(Page!=before){demo=false;opened=T;demoStart=T;Checkpoint();}
            if(rage!=run.rage || hit.id.StartsWith("face")) reacted=T;
            return true;
        }
        return false;
    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public string[] Controls=>hits.Select(x=>x.id).ToArray();
    public bool TestClick(string id)=>hits.Any(x=>x.id==id) && Press(hits.First(x=>x.id==id).box.center);
#endif
    void OnGUI()
    {
        if(run==null || Event.current.type!=EventType.Repaint) return;
        hits.Clear(); GUI.depth=-100;
        zoom=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        origin=(new Vector2(Screen.width,Screen.height)-new Vector2(1440,900)*zoom)*.5f;
        var old=GUI.matrix;
        Box(0,0,Screen.width,Screen.height,Night);
        GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(zoom,zoom,1));
        style??=new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=true,richText=false};
        if(Page==TowerPage.Menu || Page==TowerPage.Selection) Title();
        else if(Page==TowerPage.Collection) Collection();
        else if(Page==TowerPage.Paper) FrontPage();
        else if(Page==TowerPage.Prize) Prize();
        else Board();
        if(run.Broke){hits.Clear();if(!Revealing)Bankrupt();}
        if(paused || journal){hits.Clear();Box(-80,0,1600,900,new Color(0,0,0,.81f));if(journal) Log();else Pause();}
        GUI.matrix=old;
    }
    void Box(float x,float y,float w,float h,Color c,float radius=0)
    {
        if(w<=0 || h<=0)return;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    }
    void Txt(float x,float y,float w,float h,string s,int size,Color c,bool bold=false,bool book=false,TextAnchor align=TextAnchor.MiddleCenter)
    {
        if(string.IsNullOrEmpty(s))return;
        style.font=book?serif:sans;style.fontSize=size;style.alignment=align;
        style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;style.normal.textColor=c;
        style.hover.textColor=style.active.textColor=style.focused.textColor=c;
        var content=new GUIContent(s);
        while(style.fontSize>13 && style.CalcHeight(content,w)>h+2) style.fontSize--;
        GUI.Label(new Rect(x,y,w,h),content,style);
    }
    void Art(Texture2D tex,float x,float y,float w,float h,float u,float v,float a,float b,Color tint)
    {
        if(!tex) return;
        GUI.color=tint;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),tex,new Rect(u,1-v-b,a,b));
        GUI.color=Color.white;
    }
    void Button(string id,float x,float y,float w,float h,string label,Action action,Color color,int size=20)
    {
        var rect=new Rect(x,y,w,h); bool hover=rect.Contains(mouse)&&(!paused&&!journal||id.StartsWith("modal"));
        Txt(x,y,w,h,label,size,hover?Rose:color==Ink?Berry:Paper,true);
        hits.Add((rect,id,action));
    }
    void Next(float x,float y,float w,string label)=>Button("next",x,y,w,56,label,run.Advance,Gold,22);
    void Title()
    {
        Box(-80,0,1600,900,Color.black);
        GUI.DrawTexture(new Rect(-80,0,1600,900),titleScreen,ScaleMode.ScaleAndCrop);
        if(Page==TowerPage.Selection){GamePicker();return;}
        bool saved=PlayerPrefs.HasKey(SaveKey);
        var play=new Rect(338,saved?497:525,764,85);
        bool over=Hot(saved?"resume":"new",play,saved?Resume:run.Fresh);
        Label(play,saved?L(C.resumeLabel):L(C.startLabel),44,over?Gold:Paper,true);
        if(saved)
        {
            var fresh=new Rect(400,583,640,58);
            Label(fresh,L(C.startLabel),29,Hot("new",fresh,run.Fresh)?Gold:Paper,true);
        }
        var free=new Rect(400,646,640,64);
        Label(free,L("Mode libre · Choisir un jeu"),28,Hot("free",free,run.SelectGame)?Gold:Paper,true);
        float center=720;
#if !UNITY_WEBGL || UNITY_EDITOR
        center=595;
        var exit=new Rect(829,729,236,65);
        Label(exit,L(C.exitLabel),25,Hot("quit",exit,GetComponent<Main_menu>().QuitGame)?Gold:Paper,true);
#endif
        var collection=new Rect(center-194,729,388,65);
        bool browse=Hot("collection",collection,()=>{shelf=0;inspected=null;confirmUntil=0;run.Collection();});
        Label(collection,L("Collection")+"   "+Collected,25,browse?Gold:Paper,true);
    }
    void GamePicker()
    {
        Txt(258,490,924,55,L("Mode libre"),34,Paper,true,true);
        int index=0;
        foreach(var game in config.games)
        {
            if(!game)continue;
            var slot=new Rect(268+304*(index%3),551+52*(index/3),296,49);
            bool hover=Hot("game"+(int)game.game,slot,()=>run.PrepareFree(game));
            Label(slot,L(config.NameOf(game)),25,hover?Gold:Paper,true);
            index++;
        }
        if(config.games.Any(g=>g && g.available && g.drawWeight>0))
        {
            var random=new Rect(876,707,296,49);
            bool hover=Hot("random",random,run.RandomGame);
            Label(random,L("Au hasard"),25,hover?Paper:Gold,true);
        }
        var back=new Rect(532,763,376,53);
        Label(back,L("Retour au menu"),23,Hot("back",back,run.Menu)?Gold:Paper,true);
    }
    void FrontPage()
    {
        Box(176,39,1088,820,Paper,4);
        Txt(208,68,1024,95,L(C.paperName),75,Ink,true,true);
        Box(222,181,996,6,Ink);
        Txt(222,192,996,41,L("ÉDITION DU SOIR      •      FAITS DIVERS      •      NUMÉRO  011"),18,Ink,true);
        Box(222,236,996,2,Ink);
        Txt(230,245,980,127,L(C.headline),48,Ink,true,true);
        Art(sketch,224,398,448,247,.112f,.013f,.776f,.452f,Paper);
        Box(473,419,104,34,Paper);
        Art(sketch,432,441,30,18,.473f,.209f,.033f,.012f,Paper);
        Box(535,507,143,158,Ink);
        if(portrait) Art(portrait,540,512,133,148,0,0,1,1,Color.white);
        else Art(frame,540,512,133,148,.857f,0,.136f,.274f,Color.white);
        Txt(703,368,503,302,L(C.article).Replace("500 $",Money(C.initialCash)),28,Ink,false,true,TextAnchor.MiddleLeft);
        Box(222,696,996,2,Ink);
        Hot("paper",new Rect(224,398,448,247),run.Advance);
        Txt(225,724,467,62,L("Dans l’enveloppe :")+" "+Money(C.initialCash),25,Wine,true,true);
        Button("next",747,722,446,69,L("Pousser la porte"),run.Advance,Ink,23);
    }
    TowerReward prize,inspected;
    int shelf;
    float confirmUntil;
    static string Key(TowerReward item)=>Prefix+"reward."+item.id;
    static int Copies(TowerReward item)=>PlayerPrefs.GetInt(Key(item));
    string Collected=>config.rewards.Count(item=>Copies(item)>0)+" / "+config.rewards.Length;

    void Collection()
    {
        Box(120,50,1200,800,Wine,22);
        Txt(180,75,1080,85,L("Collection")+"    "+Collected,48,Gold,true,true);
        if(inspected!=null)
        {
            Box(590,180,260,260,Paper,130);
            GUI.DrawTexture(new Rect(600,190,240,240),inspected.art,ScaleMode.ScaleToFit);
            Txt(200,443,1040,77,inspected.Title,38,Gold,true,true);
            Txt(240,525,960,180,inspected.Description,24,Paper,false,true);
            Button("closeItem",500,730,440,76,L("Retour"),()=>inspected=null,Gold,24);
            return;
        }
        if(config.rewards.Length==0)Txt(220,380,1000,90,L("Aucun objet"),30,Paper,true);
        const int pageSize=8;
        int visible=Math.Min(pageSize,config.rewards.Length-shelf);
        for(int i=0;i<visible;i++)
        {
            var item=config.rewards[shelf+i];
            int count=Copies(item);
            int columns=Math.Min(4,visible-i/4*4);
            float x=590+(i%4-(columns-1)*.5f)*277, y=visible<=4?318:180+i/4*278;
            Box(x,y,260,259,Ink,17);
            if(count>0 && item.art)
            {
                bool over=Hot("item"+i,new Rect(x,y,260,259),()=>{inspected=item;confirmUntil=0;});
                Box(x+51,y+12,158,158,over?Gold:Paper,79);
                GUI.DrawTexture(new Rect(x+51,y+12,158,158),item.art,ScaleMode.ScaleToFit);
            }
            else Txt(x,y+15,260,150,"?",80,Dust,true,true);
            Txt(x+8,y+173,244,42,count>0?item.Title+"  ×"+count:"???",22,Paper,true,true);
            double odds=config.RewardWeight>0?100d*item.weight/config.RewardWeight:0;
            Txt(x,y+214,260,34,odds.ToString("0.####")+" %",18,Gold,true);
        }
        if(shelf>0)Button("prev",183,747,175,76,"←",()=>shelf-=pageSize,Gold,32);
        if(shelf+pageSize<config.rewards.Length)Button("more",1082,747,175,76,"→",()=>shelf+=pageSize,Gold,32);
        bool owned=config.rewards.Any(item=>Copies(item)>0);
        Button("back",owned?357:540,747,360,76,L("Retour au menu"),run.Menu,Gold,24);
        if(owned)
            Button("reset",724,747,358,76,T<confirmUntil?L("Confirmer la suppression ?"):L("Effacer la collection"),()=>{
                if(T>=confirmUntil){confirmUntil=T+5;return;}
                foreach(var item in config.rewards)PlayerPrefs.DeleteKey(Key(item));
                PlayerPrefs.Save();
                confirmUntil=0;
            },Rose,22);
    }

    void Prize()
    {
        float size=Mathf.SmoothStep(105,248,Age/.42f);
        Box(198,53,1044,794,Wine,22);
        Txt(236,97,968,43,L("É T A G E    1 1     /     À   C I E L   O U V E R T"),23,Mint,true);
        if(prize!=null)
        {
            Box(590,159,260,260,Paper,130);
            GUI.DrawTexture(new Rect(720-size/2,289-size/2,size,size),prize.art,ScaleMode.ScaleToFit);
            Txt(240,419,960,90,prize.Title,55,Paper,true,true);
            int count=Copies(prize);
            Txt(288,667,864,44,count==1?L("Nouvel objet !"):L("Exemplaires")+"   ×"+count,24,Gold,true);
        }
        else Txt(240,300,960,90,L("Aucun objet en jeu"),35,Paper,true);
        bool described=!string.IsNullOrWhiteSpace(prize?.Description);
        if(described)Txt(263,505,914,95,prize.Description,23,Paper,false,true);
        Txt(263,described?602:524,914,described?62:139,L(C.ending),described?18:25,Paper,false,true);
        Next(506,749,428,L("Retour au menu"));
    }
    void Log()
    {
        Box(189,52,1062,800,Ink,18);
        Txt(226,76,988,52,L("F3    /    JOURNAL DES TIRAGES    •    aide actuelle")+" "+run.Odds+" %",23,Mint,true);
        int start=Math.Max(0,run.log.Count-offset-16);
        for(int i=start;i<Math.Min(start+16,run.log.Count);i++)
            Txt(239,145+36*(i-start),962,35,run.log[i],19,Paper,false,false,TextAnchor.MiddleLeft);
        Button("modalLog",842,752,327,55,L("Fermer"),()=>journal=false,Gold);
    }
    void Pause()
    {
        Art(frame,151,120,264,660,.79f,0,.21f,1,Color.white);
        Box(462,120,579,660,Ink,19);
        Txt(450,164,540,80,L("Entracte"),48,Paper,true,true);
        Button("modalBack",472,270,496,60,L("Reprendre"),()=>paused=false,Mint);
        Button("modalMotion",472,350,496,60,quiet?L("Animations : réduites"):L("Animations : normales"),()=>{
            quiet=!quiet; PlayerPrefs.SetInt("Tour.still",quiet?1:0); PlayerPrefs.Save();},Plum);
        if(!run.Speed)Button("modalRules",472,430,496,60,L("Réécouter la croupière"),()=>{paused=false;ShowExample();},Plum);
        Button("modalSound",472,510,496,60,muted?L("Son : coupé"):L("Son : activé"),()=>{muted=!muted;PlayerPrefs.SetInt("Tour.mute",muted?1:0);PlayerPrefs.Save();},Plum);
        if(run.Free)Button("modalChoose",472,670,496,60,L("Choisir un autre jeu"),()=>{paused=false;run.SelectGame();},Gold);
        Button("modalMenu",472,590,496,60,L("Retour au menu"),()=>{paused=false;run.Menu();},Gold);
    }
}
