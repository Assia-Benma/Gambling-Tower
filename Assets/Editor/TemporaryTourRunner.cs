using UnityEditor;
using UnityEngine;
using System.IO;
[InitializeOnLoad]
static class TemporaryTourRunner
{
    static string last="";
    static TemporaryTourRunner(){ EditorApplication.update+=Poll; }
    static void Poll(){
        if(EditorApplication.isPlaying && SessionState.GetBool("Tour.Play.Pending",false)){
            var ui=Object.FindFirstObjectByType<TowerScreen>();
            if(ui && ui.run!=null && ui.Controls.Length>0){
                string key=ui.run.page.ToString()+ui.run.level;
                if(last!=key){
                    last=key;
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath("Library/Voice-"+key+".png"));
                }
            }
        }
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists("Library/tour.cmd"))return;
        var cmd=File.ReadAllText("Library/tour.cmd").Trim(); File.Delete("Library/tour.cmd");
        Debug.Log("TOUR_COMMAND "+cmd);
        try{
            if(cmd=="final"){
                var data=AssetDatabase.LoadAssetAtPath<CasinoConfig>("Assets/Casino/CasinoConfig.asset");
                if(data.story.symbols==4)data.story.symbols=5;
                data.story.voices[9].rule="Bloque mes trois rouleaux. Une paire suffit. Sans paire, tu peux relancer un rouleau {relances} fois. Il avance d’un ou deux signes dans l’ordre indiqué.";
                EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);
                TowerChecks.Verify();TowerChecks.Play();
            }
            if(cmd=="balance"){
                var data=AssetDatabase.LoadAssetAtPath<CasinoConfig>("Assets/Casino/CasinoConfig.asset");
                var c=data.story;
                var old=new[]{85,79,79,76,76,72,60,55,60,80,100};
                var odds=new[]{0,14,15,20,16,12,15,12,12,10,0};
                for(int i=0;i<11;i++)if(c.stages[i].chance==old[i]) c.stages[i].chance=odds[i];
                if(c.retryBonus==12)c.retryBonus=5;
                if(c.stages[9].victory.StartsWith("TROIS DIFF")) c.stages[9].victory="Deux pareils… Même le frein me lâche !";
                if(c.stages[10].welcome.StartsWith("INTERDIT")) c.stages[10].welcome="Il reste un contrat à signer. Lis bien.";
                EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);
            }
            if(cmd=="test"||cmd=="balance"){TowerChecks.Verify(); TowerChecks.Play();}
            if(cmd=="build")TowerChecks.Build();
        }catch(System.Exception ex){Debug.LogException(ex);}
    }
}
