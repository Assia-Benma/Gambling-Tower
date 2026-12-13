using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class TowerExport
{
    [MenuItem("Gambling Tower/Exporter/Windows")]
    public static void Windows()=>Build(BuildTarget.StandaloneWindows64,"Builds/Windows/GamblingTower.exe");

    [MenuItem("Gambling Tower/Exporter/Web")]
    public static void Web()=>Build(BuildTarget.WebGL,"Builds/Web");

    static void Build(BuildTarget target,string path)
    {
        if(!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target))
            throw new System.InvalidOperationException("Module Unity manquant • "+target);
        RewardImporter.Sync();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/Main_menu.unity"},locationPathName=path,target=target});
        if(report.summary.result!=BuildResult.Succeeded)
            throw new System.Exception("Échec de la compilation • "+target);
        Debug.Log("EXPORT_OK "+path);
    }
}
