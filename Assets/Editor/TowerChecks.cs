using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TowerChecks
{
    static CasinoConfig Data=>AssetDatabase.LoadAssetAtPath<CasinoConfig>("Assets/Casino/CasinoConfig.asset");
    [MenuItem("Gambling Tower/Histoire/Réglages des onze étages")]
    public static void SelectConfig(){ Selection.activeObject=Data; EditorGUIUtility.PingObject(Data); }
    static void Check(bool success,string label){if(!success)throw new Exception("Échec : "+label);}
    [MenuItem("Gambling Tower/Histoire/Tester 200 campagnes")]
    public static void Verify()
    {
        var config=Data;
        config.Validate();
        Check(config.story.stages.Length==11,"étages");
        foreach(string name in new[]{"Table","SillyCam","Visages","Portrait","Croquis"})
            Check(Resources.Load<Texture2D>("Tour/"+name)!=null,"illustration "+name);
        int[] wins=new int[11],losses=new int[11];
        for(int seed=0;seed<200;seed++)
        {
            var r=new TowerRun(config,seed);
            r.Fresh();Check(r.cash==config.story.initialCash && r.rage==0,"ouverture");
            for(int j=0;j<2000 && r.page!=TowerPage.Prize;j++)
            {
                if(r.page==TowerPage.Play)
                {
                    if(seed%2==0 && r.taunt==-1)
                    {
                        r.Taunt(seed%6);int before=r.rage;r.Taunt(4);
                        Check(r.rage==before && r.taunt==seed%6,"limite de provocation");
                    }
                    Check(r.Act(TowerPilot.Move(r)),"coup étage "+r.level);
                }
                else
                {
                    if(r.page==TowerPage.Result)
                    {
                        if(r.result==CasinoResult.Win)wins[r.level]++;
                        else losses[r.level]++;
                        Check(!r.Act(0),"double règlement");
                    }
                    if(r.page==TowerPage.Brief)
                    {
                        var restored=new TowerRun(config,seed);
                        Check(restored.Load(r.Save()) && restored.order.SequenceEqual(r.order) && restored.stakes.SequenceEqual(r.stakes) && restored.ceiling==r.ceiling,"parcours sauvegardé");
                        Check(restored.cash==r.cash && restored.level==r.level && restored.rage==r.rage,"reprise");
                    }
                    r.Advance();
                }
                Check(r.cash>=0 && r.rage>=0 && r.rage<=100,"bornes");
            }
            Check(r.page==TowerPage.Prize && r.cash==0 && r.rage==100,"finale "+seed);
        }
        Check(wins.All(n=>n==200),"11 victoires par campagne");
        var bad=new TowerRun(config,1);
        bad.Restore(0,1,0,0);bad.Advance();
        int other=Array.FindIndex(bad.round.memory,x=>x!=bad.round.memory[0]);
        while(bad.page==TowerPage.Play){bad.Act(0);bad.Act(other);bad.Act(-1);}
        Check(bad.cash==0 && bad.result==CasinoResult.Loss,"échec volontaire");
        bad.Advance(); Check(bad.cash==config.story.credit && bad.level==0,"crédit");
        bad.Restore(6,500,0,0);bad.Advance();
        for(int i=0;i<25 && bad.page==TowerPage.Play;i++) bad.Act(0);
        Check(bad.result!=CasinoResult.Playing,"fin dés");
        bad.Restore(10,500,0,0);bad.Advance();
        for(int i=0;i<config.story.strikes;i++)bad.Act((bad.answer+1)%3);
        Check(bad.result==CasinoResult.Loss,"un contrat mal résolu doit perdre");
        Check(TowerRun.Route(config.story.route,false,new System.Random(1)).Length==11,"parcours valide");
        var paths=new System.Collections.Generic.HashSet<string>();
        for(int seed=0;seed<30;seed++){
            var r=new TowerRun(config,seed);r.Fresh();paths.Add(string.Join(",",r.order));
            Check(r.order.First()==0&&r.order.Last()==10&&r.order.Distinct().Count()==11,"permutation");
        }
        var identity=TowerRun.Route("1|2,3,4,5,6,7|8,9|10|11",false,new System.Random(5));
        Check(identity.SequenceEqual(Enumerable.Range(0,11)),"ordre fixe");
        bool rejected=false;
        try{ TowerRun.Route("1|2,2,4,5,6,7|8,9|10|11",false,new System.Random()); }catch(ArgumentException){rejected=true;}
        Check(rejected,"doublons");
        var first=new TowerRun(config,42);var second=new TowerRun(config,42);
        first.Fresh();second.Fresh();
        Check(first.Save()==second.Save(),"graine stable");
        first.Advance(); second.Advance();
        for(int i=0;i<11;i++){
            var model=new TowerRun(config,17);
            model.Restore(i,500,0,0);
            Check(!model.Rules.Contains("{")&&!string.IsNullOrWhiteSpace(model.Rules),"variables des règles");
            model.Advance();
            if(i==8){model.Act(3);Check(model.hint==-1,"aucun indice de gobelet");}
        }
        Debug.Log("TOUR_PATHS "+paths.Count);
        Debug.Log("TOUR_SIM_OK 200 x 11 | reprises par étage "+string.Join(",",losses));
    }
    const string Pending="Tour.Play.Pending";
    [MenuItem("Gambling Tower/Histoire/Tester les contrôles en mode Jeu")]
    public static void Play()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Scenes/Main_menu.unity");
        clicks=flags=lastFrame=0;
        prize=false;
        SessionState.SetBool(Pending,true);
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void Init()
    {
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Pending,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode)
            {
                limit=EditorApplication.timeSinceStartup+150;
                EditorApplication.update+=Tick;
            }
            if(s==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Pending,false);EditorApplication.update-=Tick;
            }
        };
    }
    static double limit;
    static int clicks,flags,lastFrame;
    static bool prize;
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup>limit)throw new TimeoutException("Tour, clic "+clicks);
            if(!EditorApplication.isPlaying || Time.frameCount==lastFrame)return;
            lastFrame=Time.frameCount;
            var ui=UnityEngine.Object.FindFirstObjectByType<TowerScreen>();
            if(!ui || ui.Controls.Length==0)return;
            var r=ui.run;
            if(clicks==6 && r.page!=TowerPage.Brief)throw new Exception("Retour de pause");
            if(prize && r.page==TowerPage.Menu)
            {
                Check(flags==2047,"tous les plateaux");
                Debug.Log("TOUR_UI_OK 11/11 | clics "+clicks);
                EditorApplication.ExitPlaymode();EditorApplication.update-=Tick;return;
            }
            if(r.page==TowerPage.Play)flags|=1<<r.level;
            if(r.page==TowerPage.Prize)prize=true;
            string key=clicks switch { 2=>"pause",3=>"modalRules",4=>"pause",5=>"modalBack",_=>TowerPilot.Control(r) };
            if(r.level==2 && r.page==TowerPage.Result && !ui.Controls.Contains("next"))return;
            if(r.level==8 && r.page==TowerPage.Play && !r.preview && !ui.Controls.Contains(key))return;
            Check(ui.TestClick(key),"bouton "+key+" page "+r.page+" étage "+r.level+" disponibles "+string.Join(",",ui.Controls));
            clicks++;
        }
        catch(Exception ex){Debug.LogException(ex); EditorApplication.update-=Tick; EditorApplication.ExitPlaymode();}
    }
    [MenuItem("Gambling Tower/Histoire/Construire pour Windows")]
    public static void Build()
    {
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/Main_menu.unity","Assets/Scenes/CasinoTable.unity"},
            locationPathName="Builds/Histoire/GamblingTower.exe",target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.None});
        Check(report.summary.result==BuildResult.Succeeded,"compilation Windows");
        Debug.Log("TOUR_BUILD_OK "+report.summary.totalSize);
    }
}
