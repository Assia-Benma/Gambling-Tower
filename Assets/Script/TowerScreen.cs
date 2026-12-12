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
    Texture2D faces,player,table,portrait,room;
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
        run=new TowerRun(data,Environment.TickCount);
        faces=C.expressions?C.expressions:Resources.Load<Texture2D>("Tour/Visages");
        portrait=C.portrait?C.portrait:Resources.Load<Texture2D>("Tour/Portrait");
        player=C.player?C.player:Resources.Load<Texture2D>("Tour/SillyCam");
        table=C.table?C.table:Resources.Load<Texture2D>("Tour/Table");
        room=C.scenery?C.scenery:Resources.Load<Texture2D>("Tour/Croquis");
        serif=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","DejaVu Serif"},64);
        sans=Font.CreateDynamicFontFromOSFont(new[]{"Arial","Segoe UI Symbol","Liberation Sans","DejaVu Sans"},32);
        quiet=PlayerPrefs.GetInt("Tour.still")==1;
        opened=T;
        var layout=GetComponent<ClassicScreenLayout>();
        if(layout){layout.enabled=false;if(layout.contentCamera)layout.contentCamera.rect=new Rect(0,0,1,1);}
    }
    void OnDestroy(){if(serif) Destroy(serif); if(sans) Destroy(sans);}
    void Checkpoint()
    {
        if(Page==TowerPage.Paper){PlayerPrefs.DeleteKey(SaveKey);}
        else if(Page==TowerPage.Prize){PlayerPrefs.DeleteKey(SaveKey);PlayerPrefs.SetInt(Prefix+"prize",1);}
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
        if(!paused&&!journal&&Page==TowerPage.Play && seenLine==run.DialogueId && T-lastWord>C.chatterDelay)
        { run.Chatter(true); lastWord=T; }
        var kb=Keyboard.current;
        if(kb!=null && kb.f3Key.wasPressedThisFrame){journal=!journal;offset=0;hits.Clear();return;}
        if(kb!=null && kb.escapeKey.wasPressedThisFrame)
        {
            if(journal) journal=false; else if(Page!=TowerPage.Menu) paused=!paused;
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
            if(Page!=before){opened=T;Checkpoint();}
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
        zoom=Mathf.Min(Screen.width/1440f,Screen.height/900f);
        origin=(new Vector2(Screen.width,Screen.height)-new Vector2(1440,900)*zoom)*.5f;
        var old=GUI.matrix;
        Box(0,0,Screen.width,Screen.height,Night);
        GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(zoom,zoom,1));
        style??=new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=true,richText=false};
        if(Page==TowerPage.Menu) Title();
        else if(Page==TowerPage.Paper) FrontPage();
        else if(Page==TowerPage.Prize) Prize();
        else Board();
        if(paused || journal){hits.Clear();Box(0,0,1440,900,new Color(0,0,0,.81f));if(journal) Log();else Pause();}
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
        float rise=hover?4:0;
        Slice(new Rect(814,517,21,46),new Rect(x+10,y+6-rise,33,h-12),hover?Gold:Paper);
        if(hover)Txt(x+6,y-rise,42,h,"×",31,Berry,true);
        Txt(x+46,y-rise,w-52,h,label,size,color==Ink?Berry:hover?Gold:color==Plum?Paper:color,true,true);
        hits.Add((rect,id,action));
    }
    void Next(float x,float y,float w,string label)=>Button("next",x,y,w,56,label,run.Advance,Gold,22);
    void Title()
    {
        Box(0,0,1440,900,Color.black);
        Art(table,0,0,1440,900,0,0,1,1,Color.white);
        Box(779,52,265,50,Color.white);
        Box(756,85,24,21,Color.white);
        Art(table,681,161,54,23,.473f,.209f,.033f,.012f,Color.white);
        Art(table,432,707,383,88,.43f,.662f,.02f,.021f,Color.white);
        float lift=quiet?0:Mathf.Sin(T*1.7f)*4;
        bool saved=PlayerPrefs.HasKey(SaveKey);
        bool tableHover=Hot(saved?"resume":"new",new Rect(183,459,1084,saved?198:290),
            saved?"Continuer":"Nouvelle partie",saved?Resume:run.Fresh);
        Txt(207,467+lift,1022,108,C.title,82,Paper,true,true);
        Txt(309,581,822,69,"›  "+(saved?C.resumeLabel:C.startLabel)+"  ‹",tableHover?36:33,tableHover?Gold:Paper,true,true);
        if(saved)
        {
            bool over=Hot("new",new Rect(378,668,682,69),"Nouvelle partie",run.Fresh);
            Txt(378,668,682,69,C.startLabel,28,over?Gold:Paper,true,true);
        }
        var exit=new Rect(1093,757,149,101);
        bool quit=Hot("quit",exit,"Quitter",GetComponent<Main_menu>().QuitGame);
        Label(exit,C.exitLabel,24,quit?Gold:Paper,true);
        Txt(230,790,766,53,PlayerPrefs.HasKey(Prefix+"prize")?"Collection   /   "+C.prize:"Onze étages   •   Une seule sortie",21,Paper,true);
    }
    void FrontPage()
    {
        Box(176,39,1088,820,Paper,4);
        Txt(208,68,1024,95,C.paperName,75,Ink,true,true);
        Box(222,181,996,6,Ink);
        Txt(222,192,996,41,"ÉDITION DU SOIR      •      FAITS DIVERS      •      NUMÉRO  011",18,Ink,true);
        Box(222,236,996,2,Ink);
        Txt(230,245,980,127,C.headline,48,Ink,true,true);
        Art(table,224,398,448,247,.112f,.013f,.776f,.452f,Paper);
        Box(473,419,104,34,Paper);
        Art(table,432,441,30,18,.473f,.209f,.033f,.012f,Paper);
        Box(535,507,143,158,Ink);
        Art(portrait,540,512,133,148,.393f,.045f,.299f,.23f,Paper);
        Txt(703,368,503,302,C.article.Replace("500 $",C.initialCash+" $"),28,Ink,false,true,TextAnchor.MiddleLeft);
        Box(222,696,996,2,Ink);
        Hot("paper",new Rect(224,398,448,247),"Entrer",run.Advance);
        Txt(225,724,467,62,"Dans l’enveloppe : "+C.initialCash+" $",25,Wine,true,true);
        Button("next",747,722,446,69,"Pousser la porte",run.Advance,Ink,23);
    }
    void Prize()
    {
        float rise=quiet?0:Mathf.Pow(Mathf.Max(0,1-(T-opened)/1.3f),2)*320;
        Box(198,53,1044,794,Wine,22);
        Txt(236,97,968,43,"É T A G E    1 1     /     À   C I E L   O U V E R T",23,Mint,true);
        Box(610,181+rise,220,220,Gold,110);Box(624,195+rise,192,192,Ink,96);
        Txt(624,195+rise,192,192,"11",101,Gold,true,true);
        Txt(240,419,960,90,C.prize,55,Paper,true,true);
        Txt(318,524,804,139,C.ending,25,Paper,false,true);
        Txt(288,667,864,44,"CAISSE   0 $      /      OBJET AJOUTÉ À LA COLLECTION",19,Rose,true);
        Hot("button11",new Rect(610,181+rise,220,220),"Retour",run.Advance);
        Next(506,749,428,"Retour au menu");
    }
    void Log()
    {
        Box(189,52,1062,800,Ink,18);
        Txt(226,76,988,52,"F3    /    JOURNAL DES TIRAGES    •    aide actuelle "+run.Odds+" %",23,Mint,true);
        int start=Math.Max(0,run.log.Count-offset-16);
        for(int i=start;i<Math.Min(start+16,run.log.Count);i++)
            Txt(239,145+36*(i-start),962,35,run.log[i],19,Paper,false,false,TextAnchor.MiddleLeft);
        Button("modalLog",842,752,327,55,"Fermer",()=>journal=false,Gold);
    }
    void Pause()
    {
        Art(player,176,120,315,660,.536f,.11f,.346f,.87f,Paper);
        Box(462,120,579,660,Ink,19);
        Txt(450,164,540,80,"Entracte",48,Paper,true,true);
        Button("modalBack",472,270,496,60,"Reprendre",()=>paused=false,Mint);
        Button("modalMotion",472,350,496,60,quiet?"Animations : réduites":"Animations : normales",()=>{
            quiet=!quiet; PlayerPrefs.SetInt("Tour.still",quiet?1:0); PlayerPrefs.Save();},Plum);
        Button("modalRules",472,430,496,60,"Réécouter la croupière",()=>{paused=false;run.Say(run.Rules);},Plum);
        Button("modalMenu",472,510,496,60,"Retour au menu",()=>{paused=false;run.Menu();},Gold);
    }
}
