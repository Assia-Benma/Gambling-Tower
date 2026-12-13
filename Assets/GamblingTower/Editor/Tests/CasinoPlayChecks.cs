using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Assertions;
using System.Linq;

[InitializeOnLoad]
public static class CasinoPlayChecks
{
    const string Pending = "GamblingTower.Checks.Pending";
    const string Passed = "GamblingTower.Checks.Passed";
    static int phase,game,lastFrame;
    static string checkpoint;
    static double deadline;

    static CasinoPlayChecks() => EditorApplication.playModeStateChanged += OnStateChanged;

    [MenuItem("Gambling Tower/Vérifier boutons et jeux")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Arrête le mode Jeu avant de lancer les vérifications.");
            return;
        }
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SessionState.SetBool(Pending, true);
        SessionState.SetBool(Passed, false);
        EditorSceneManager.OpenScene("Assets/Scenes/Main_menu.unity");
        EditorApplication.EnterPlaymode();
    }

    static void OnStateChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Pending, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            phase=game=0;
            lastFrame=-1;
            checkpoint=PlayerPrefs.GetString("Tour.11.checkpoint");
            deadline = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update -= Tick;
            var passed = SessionState.GetBool(Passed, false);
            SessionState.SetBool(Pending, false);
            if (passed) Debug.Log("CASINO_PLAYMODE_OK • Mode libre, règles, actions des onze jeux, Rejouer, sélection, tirage et menu.");
            else Debug.LogError("CASINO_PLAYMODE_FAILED");
            if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        }
    }

    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Délai dépassé pendant les tests du menu.");
            if(!EditorApplication.isPlaying || lastFrame==Time.frameCount)return;
            lastFrame=Time.frameCount;
            var ui=UnityEngine.Object.FindAnyObjectByType<TowerScreen>();
            if(!ui || ui.Controls.Length==0)return;
            var run=ui.run;
            void Click(string key)=>Assert.IsTrue(ui.TestClick(key),"Contrôle absent "+key+" / "+run.page+" / "+run.level);
            switch(phase)
            {
                case 0: Click("free"); phase++; break;
                case 1: Click("game"+game); phase++; break;
                case 2:
                    Assert.IsTrue(run.Free && run.level==game && run.page==TowerPage.Brief);
                    Click("next"); phase++; break;
                case 3:
                    if(run.Speed){Assert.IsFalse(ui.Controls.Contains("side1"));phase++;break;}
                    Click("side1"); phase=10;break;
                case 10:
                    Assert.IsTrue(ui.Controls.Contains("demoBack"));
                    Click("demoBack");phase=4;break;
                case 4:
                    if(run.page==TowerPage.Result)
                    {
                        if(!ui.Controls.Contains("next"))return;
                        Click("next"); phase++; break;
                    }
                    var move="play"+TowerPilot.Move(run);
                    if(run.Speed && !ui.Controls.Contains(move))return;
                    Click(move); break;
                case 5:
                    Assert.IsTrue(run.page==TowerPage.Brief && run.level==game);
                    Click("side0");
                    phase=++game<11?1:6; break;
                case 6:
                    if(ui.Controls.Contains("random")){Click("random");phase++;}
                    else {Click("back");phase=9;}
                    break;
                case 7: Assert.IsTrue(run.Free); Click("pause");phase++;break;
                case 8: Click("modalMenu");phase++;break;
                case 9:
                    Assert.IsTrue(run.page==TowerPage.Menu && !run.Free);
                    Assert.AreEqual(checkpoint,PlayerPrefs.GetString("Tour.11.checkpoint"));
                    Click("quit");
                    SessionState.SetBool(Passed,true);
                    EditorApplication.update-=Tick;
                    break;
            }
        }
        catch(Exception error)
        {
            Debug.LogException(error);
            EditorApplication.update-=Tick;
            EditorApplication.ExitPlaymode();
        }
    }
}
