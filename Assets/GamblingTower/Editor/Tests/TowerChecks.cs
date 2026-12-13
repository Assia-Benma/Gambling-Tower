using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TowerChecks
{
    static CasinoConfig Data=>AssetDatabase.LoadAssetAtPath<CasinoConfig>("Assets/GamblingTower/Config/CasinoConfig.asset");
    [MenuItem("Gambling Tower/Histoire/Réglages des onze étages")]
    public static void SelectConfig(){ Selection.activeObject=Data; EditorGUIUtility.PingObject(Data); }
    static void Check(bool success,string label){if(!success)throw new Exception("Échec : "+label);}
    [MenuItem("Gambling Tower/Histoire/Tester 200 campagnes")]
    public static void Verify()
    {
        RewardImporter.Sync();
        var config=Data;
        config.Validate();
        Check(500.ToString("C0",GameLocale.ResolveRegion("fr-FR",true)).EndsWith("€"),"euros");
        Check(500.ToString("C0",GameLocale.ResolveRegion("en-GB",false))=="£500","pounds");
        Check(500.ToString("C0",GameLocale.ResolveRegion("en-US",false))=="$500","dollars");
        Check(GameLocale.L("Nouvelle partie")==(GameLocale.French?"Nouvelle partie":"New game"),"menu language");
        Check(config.games.Length==11,"onze jeux liés");
        foreach(var game in config.games)
        {
            var round=new CasinoRound(game,new System.Random(42),config.texts,config);
            CasinoChecks.Complete(round,i=>Check(round.Choose(i),"choix libre"),()=>Check(round.Primary(),"action libre"));
            Check(round.Finished,"fin libre "+game.game);
        }
        Check(config.story.stages.Length==11,"étages");
        foreach(string name in new[]{"Art/MenuSketch","Art/TitleScreen","Art/Table","Art/Tower","Art/Money","Art/Background","Art/CardBack","Art/TenClubs","Art/ChipGreen","Art/ChipRed","Art/ChipBlue"})
            Check(Resources.Load<Texture2D>("Tour/"+name)!=null,"illustration "+name);
        Check(Resources.Load<Font>("Tour/DejaVuSans"),"police web");
        for(int face=1;face<=6;face++)Check(Resources.Load<Texture2D>("Tour/Art/Dice/Die"+face),"dé "+face);
        Check(Resources.LoadAll<AudioClip>("Tour/Audio").Length>=15,"sons du casino");
        Check(Resources.LoadAll<Texture2D>("Tour/Art/Expressions").Length==5,"cinq expressions");
        Check(Resources.Load<Texture2D>("Tour/Art/PlayingCards") && Resources.Load<Texture2D>("Tour/Art/TowerAndCharacter"),"planches");
        Check(config.story.faceHints.Length==5 && config.story.faceHints.All(h=>!string.IsNullOrWhiteSpace(h)),"infobulles des expressions");
        for(int i=1;i<=10;i++)
        {
            var sprite=TowerScreen.DealerSprite(i);
            Check(sprite && sprite.width==sprite.height,"portrait de la croupière "+i);
        }
        var sample=new TowerReward{descriptionFr="FR",descriptionEn="EN"};
        Check(sample.Description==(GameLocale.French?"FR":"EN"),"description localisée");
        sample.descriptionEn="";
        Check(sample.Description=="FR","description de secours");
        var catalog=config.rewards;
        Check(catalog.Length==Resources.LoadAll<Texture2D>("Tour/Art/Rewards").Length,"catalogue des récompenses");
        Check(catalog.All(x=>x.art && !string.IsNullOrEmpty(x.id)) && catalog.Select(x=>x.id).Distinct().Count()==catalog.Length,"identifiants des objets");
        try
        {
            var a=new TowerReward{art=Texture2D.whiteTexture,weight=1};
            var b=new TowerReward{art=Texture2D.whiteTexture,weight=3};
            config.rewards=new[]{a,b};
            Check(config.PickReward(0)==a && config.PickReward(.249)==a && config.PickReward(.25)==b && config.PickReward(.999)==b,"poids 1:3");
            a.weight=0;
            Check(config.PickReward(0)==b,"objet désactivé");
            b.weight=0;
            Check(config.PickReward(0)==null,"aucun gain actif");
        }
        finally{config.rewards=catalog;}
        int[] wins=new int[11],losses=new int[11];
        for(int seed=0;seed<200;seed++)
        {
            var r=new TowerRun(config,seed);
            r.Fresh();Check(r.cash==config.story.initialCash && r.rage==0,"ouverture");
            for(int j=0;j<2000 && r.page!=TowerPage.Prize;j++)
            {
                if(r.page==TowerPage.Play)
                {
                    if(!r.Speed && seed%2==0 && r.taunt==-1)
                    {
                        r.Taunt(seed%5);int before=r.rage;r.Taunt(4);
                        Check(r.rage==before && r.taunt==seed%5,"limite de provocation");
                    }
                    int balance=r.cash;
                    Check(r.Act(TowerPilot.Move(r)),"coup étage "+r.level);
                    if(r.Mystery)Check(r.Balance==GameLocale.HiddenMoney,"caisse mystère");
                    if(r.page==TowerPage.Result && r.result==CasinoResult.Loss)
                    {
                        bool penalty=r.level==7 && r.taunt>=0 && r.horse==r.winner;
                        Check(r.cash==(penalty?Math.Max(0,balance-r.stake):balance),"mise et pénalité");
                    }
                    if(r.level==3 && r.page==TowerPage.Result)Check(Math.Max(r.score,r.house)==2,"deux mains gagnées");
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
        bad.Restore(0,config.story.mysteryBalance,0,0);
        Check(bad.Mystery && bad.stake>0,"seuil de caisse");bad.Advance();
        int other=Array.FindIndex(bad.round.memory,x=>x!=bad.round.memory[0]);
        while(bad.page==TowerPage.Play){bad.Act(0);bad.Act(other);bad.Act(-1);}
        Check(bad.cash==config.story.mysteryBalance-bad.stake && bad.result==CasinoResult.Loss,"échec volontaire");
        bad.Advance(); Check(bad.Mystery && bad.level==0,"seuil après défaite");
        bad.Restore(1,500,0,0);bad.Advance();
        bad.Taunt(2);
        Check(bad.round.player.Concat(bad.round.opponent).Count(c=>CasinoRound.Rank(c)==12)==2,"deux dames");
        bad.Restore(2,500,0,0);bad.Advance();bad.Taunt(4);
        Check(bad.banned.Distinct().Count()==Math.Min(5,bad.round.definition.settings.rouletteNumbers-1),"interdits");
        bad.Restore(6,500,0,0);bad.Advance();
        for(int i=0;i<25 && bad.page==TowerPage.Play;i++) bad.Act(0);
        Check(bad.result!=CasinoResult.Playing,"fin dés");
        bad.Restore(10,1,100,0);bad.Advance();
        Check(bad.remaining==bad.TimeLimit && bad.goal==config.story.sprintGoal,"sprint immédiat");
        for(int i=1;i<config.story.strikes;i++)
            Check(bad.Tick(bad.remaining) && bad.errors==i && bad.page==TowerPage.Play && bad.remaining==bad.TimeLimit,"temps écoulé");
        Check(bad.Tick(bad.remaining) && bad.Broke && bad.cash==0,"limite de fautes");
        bad.Advance();
        Check(bad.floor==10 && bad.page==TowerPage.Brief && bad.cash==config.story.initialCash,"reprise sur place");
        var pair=new[]{0,13,6,9,10};
        var ace=new[]{12,15,6,9,10};
        Check(CasinoRound.PokerScore(pair)>CasinoRound.PokerScore(ace) && CasinoRound.PokerScore(pair,true)<CasinoRound.PokerScore(ace,true),"paire déclassée");
        Check(CasinoRound.PokerCategory(new[]{0,13,1,14,10},true)==2,"deux paires conservées");
        for(int i=0;i<60;i++)
        {
            int wallet=i%2==0?1:500;
            bad.Restore(7,wallet,0,0);bad.Advance();bad.Taunt(1);bad.Act(i%3);
            Check(bad.winner!=bad.runnerUp && (bad.horse==bad.runnerUp)==(bad.result==CasinoResult.Win),"pari sur le deuxième");
            int net=bad.horse==bad.runnerUp?bad.stake:bad.horse==bad.winner?-2*bad.stake:-bad.stake;
            Check(bad.cash==Math.Max(0,wallet+net),"caisse à l’arrivée");
        }
        var poker=new TowerRun(config,1234);
        poker.Restore(3,500,0,0);poker.Advance();
        poker.Taunt(1);
        int afterBet=poker.cash;
        poker.Act(-1);
        Check(poker.PokerShowdown && poker.page==TowerPage.Play && poker.cash==afterBet && poker.detail.Length>0,"première main");
        poker.Act(-1);
        Check(!poker.PokerShowdown && poker.round.pairsAreHigh && poker.cash==afterBet,"nouvelle donne sans deuxième mise");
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
        resetStep=0;copies=TestCopies();
        Debug.Log("TOUR_COLLECTION_BEFORE "+copies);
        clicks=flags=lastFrame=0;
        prize=collection=pauseChecked=false; pauseStep=0;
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
    static int TestCopies()=>Data.rewards.Sum(item=>PlayerPrefs.GetInt("Tour.test.reward."+item.id));
    static int clicks,flags,lastFrame,copies,resetStep;
    static bool prize,collection,pauseChecked;
    static int pauseStep;
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup>limit)throw new TimeoutException("Tour, clic "+clicks);
            if(!EditorApplication.isPlaying || Time.frameCount==lastFrame)return;
            lastFrame=Time.frameCount;
            var ui=UnityEngine.Object.FindAnyObjectByType<TowerScreen>();
            if(!ui || ui.Controls.Length==0)return;
            var r=ui.run;

            if(r.page==TowerPage.Collection)
            {
                if(!collection){collection=true;return;}
                int expected=copies+(Data.RewardWeight>0?1:0);
                if(expected>0 && resetStep==0 && ui.Controls.Contains("closeItem"))
                {
                    Check(ui.TestClick("closeItem"),"retour objet");resetStep++;return;
                }
                if(expected>0 && resetStep==0)
                {
                    var item=ui.Controls.FirstOrDefault(id=>id.StartsWith("item"));
                    if(item!=null){Check(ui.TestClick(item),"fiche objet");return;}
                    if(ui.Controls.Contains("more")){ui.TestClick("more");return;}
                    Check(false,"récompense introuvable");
                }
                if(expected>0 && resetStep<3)
                {
                    Check(SessionState.GetBool(Pending,false) && TestCopies()==expected,"tirage sauvegardé avant confirmation");
                    Check(ui.TestClick("reset"),"effacer la collection de test");resetStep++;return;
                }
                Check(TestCopies()==0,"collection de test vide");
                Check(ui.TestClick("back"),"retour collection");return;
            }
            if(prize && r.page==TowerPage.Menu && !collection)
            {
                Check(ui.TestClick("collection"),"ouvrir collection");return;
            }
            if(prize && r.page==TowerPage.Menu)
            {
                Check(flags==2047,"tous les plateaux");
                Debug.Log("TOUR_UI_OK 11/11 | clics "+clicks);
                EditorApplication.ExitPlaymode();EditorApplication.update-=Tick;return;
            }
            if(r.page==TowerPage.Play)flags|=1<<r.level;
            if(r.page==TowerPage.Prize && !prize){prize=true;return;}
            string key=TowerPilot.Control(r);
            if(key.StartsWith("face") && !ui.Controls.Contains(key)) key="cam";
            if(r.page==TowerPage.Brief && r.floor==0 && !pauseChecked)
            {
                key=new[]{"pause","modalRules","pause","modalBack"}[pauseStep++];
                pauseChecked=pauseStep==4;
            }
            if((r.page==TowerPage.Result || r.page==TowerPage.Lift) && !ui.Controls.Contains("next"))return;

            if(r.Broke || r.Speed && r.page==TowerPage.Play && !ui.Controls.Contains(key))return;
            Check(ui.TestClick(key),"bouton "+key+" page "+r.page+" étage "+r.level+" disponibles "+string.Join(",",ui.Controls));
            clicks++;
        }
        catch(Exception ex){Debug.LogException(ex); EditorApplication.update-=Tick; EditorApplication.ExitPlaymode();}
    }
}
