using System.Linq;
using UnityEditor;
using UnityEngine;

class RewardImporter : AssetPostprocessor
{
    public const string Folder="Assets/GamblingTower/Resources/Tour/Art/Rewards";

    static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] from,bool didDomainReload)
    {
        if(didDomainReload || imported.Concat(deleted).Concat(moved).Concat(from).Any(path=>path.StartsWith(Folder)))
            EditorApplication.delayCall+=Sync;
    }

    public static void Sync()
    {
        var config=AssetDatabase.LoadAssetAtPath<CasinoConfig>(CasinoConfigurationWindow.ConfigPath);
        if(!config || !AssetDatabase.IsValidFolder(Folder))return;
        var items=AssetDatabase.FindAssets("t:Texture2D",new[]{Folder}).OrderBy(id=>id).Select(id=>{
            var art=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(id));
            if(!art)return null;
            var saved=config.rewards.FirstOrDefault(x=>x.id==id);
            if(saved!=null && saved.art==art)return saved;
            return new TowerReward{id=id,art=art,french=art.name,english=art.name};
        }).Where(x=>x!=null).ToArray();
        if(items.SequenceEqual(config.rewards))return;
        config.rewards=items;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssetIfDirty(config);
    }
}
