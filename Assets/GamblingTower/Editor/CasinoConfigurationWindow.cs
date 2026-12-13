using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class CasinoConfigurationWindow : EditorWindow
{
    public const string ConfigPath = "Assets/GamblingTower/Config/CasinoConfig.asset";
    Vector2 scroll;
    int tab=1, floorIndex;
    bool general, expressionsOpen, captions, lines;

    [MenuItem("Gambling Tower/Configuration")]
    public static void Open() => GetWindow<CasinoConfigurationWindow>("Casino • configuration");

    public static void ShowGame(CasinoGame game)
    {
        var window=GetWindow<CasinoConfigurationWindow>("Casino • configuration");
        window.floorIndex=(int)game;
        window.tab=1;
        window.scroll=Vector2.zero;
        window.Repaint();
    }

    void OnGUI()
    {
        var config = AssetDatabase.LoadAssetAtPath<CasinoConfig>(ConfigPath);
        if (config == null)
        {
            return;
        }
        int nextTab=GUILayout.Toolbar(tab, new[] { "Libre", "Jeux", "Textes", "Histoire", "Récompenses" });
        if(nextTab!=tab){tab=nextTab;scroll=Vector2.zero;}
        scroll = EditorGUILayout.BeginScrollView(scroll);
        var data = new SerializedObject(config);
        data.Update();
        var story=data.FindProperty("story");
        var stages=story.FindPropertyRelative("stages");
        void Fields(string keys,string labels)
        {
            var ids=keys.Split(',');var titles=labels.Split(',');
            for(int i=0;i<ids.Length;i++)
                EditorGUILayout.PropertyField(story.FindPropertyRelative(ids[i]),new GUIContent(titles[i]),true);
        }
        if(tab==4)
        {
            var items=data.FindProperty("rewards");
            double total=config.RewardWeight;
            for(int i=0;i<items.arraySize;i++)
            {
                var item=items.GetArrayElementAtIndex(i);
                var reward=config.rewards[i];
                using(new EditorGUILayout.VerticalScope(GUI.skin.box))
                {
                    if(reward.art)GUILayout.Label(reward.art,GUILayout.Width(60),GUILayout.Height(60));
                    EditorGUILayout.LabelField(reward.art?reward.art.name:"?",(total>0?100d*reward.weight/total:0).ToString("0.####")+" %",EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("weight"),new GUIContent("Poids"));
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("french"),new GUIContent("Français"));
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("english"),new GUIContent("Anglais"));
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("descriptionFr"),new GUIContent("Description FR"));
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("descriptionEn"),new GUIContent("Description EN"));
                }
            }
            if(GUILayout.Button("Enregistrer les réglages")){data.ApplyModifiedProperties();AssetDatabase.SaveAssetIfDirty(config);}
        }
        else if(stages.arraySize!=11 || story.FindPropertyRelative("voices").arraySize!=11)
            EditorGUILayout.LabelField("Onze jeux et onze voix sont nécessaires.",EditorStyles.wordWrappedLabel);
        else
        {
            floorIndex=EditorGUILayout.Popup("Jeu",floorIndex,config.story.stages.Select(s=>s.title).ToArray());
            var game=config.games.FirstOrDefault(g=>g && (int)g.game==floorIndex);
            if(tab==2) EditorGUILayout.PropertyField(data.FindProperty("texts"), new GUIContent("Textes du mode libre"), true);
            if(tab==0)
            {
                double total=config.games.Where(g=>g && g.available && g.drawWeight>0).Sum(g=>(double)g.drawWeight);
                foreach(var g in config.games.Where(g=>g))
                    EditorGUILayout.LabelField(config.NameOf(g),(g.available && total>0?100*g.drawWeight/total:0).ToString("0.##")+" % au premier tirage");
                if(GUILayout.Button("Vérifier les onze jeux libres")) CasinoPlayChecks.Run();
            }
            if(!game)
            {
                EditorGUILayout.LabelField("Référence manquante dans la liste des jeux.",EditorStyles.wordWrappedLabel);
                EditorGUILayout.PropertyField(data.FindProperty("games"),true);
            }
            else
            {
                var settings=new SerializedObject(game);
                settings.Update();
                void Field(string key,string label)=>EditorGUILayout.PropertyField(settings.FindProperty(key),new GUIContent(label),true);
                void Rule(string key,string label)=>EditorGUILayout.PropertyField(settings.FindProperty("settings").FindPropertyRelative(key),new GUIContent(label));
                using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                if(GUILayout.Button("Tester ce jeu en libre"))
                {
                    data.ApplyModifiedProperties();
                    AssetDatabase.SaveAssetIfDirty(config);
                    AssetDatabase.SaveAssetIfDirty(game);
                    CasinoSceneBuilder.Preview(game.game);
                    GUIUtility.ExitGUI();
                }
                if(GUILayout.Button("Sélectionner le fichier du jeu")) Selection.activeObject=game;
                if(tab==3 && GUILayout.Button("Parcours automatique des onze jeux")) TowerChecks.Play();
                EditorGUILayout.LabelField("Réglages communs aux deux modes",EditorStyles.boldLabel);
                if(floorIndex>=8)Fields("sprintSeconds,sprintGoal,strikes","Sprint • secondes au départ,Points pour gagner,Erreurs pour perdre");
                switch(game.game)
                {
                    case CasinoGame.Memory: Rule("memoryPairs","Paires"); Rule("memoryAttempts","Essais"); break;
                    case CasinoGame.RouletteLite: Rule("rouletteNumbers","Numéros"); break;
                    case CasinoGame.Bataille: Rule("handSize","Cartes par joueur"); break;
                    case CasinoGame.President: Rule("handSize","Cartes par joueur"); Rule("opponentPassPercent","Passes de la maison (%)"); break;
                    case CasinoGame.OnzeSec: Fields("diceTarget,diceVariation","Plafond du dé,Variation du plafond"); break;
                    case CasinoGame.CourseDeChevaux:
                        for(int i=0;i<3;i++) EditorGUILayout.PropertyField(story.FindPropertyRelative("horseNames").GetArrayElementAtIndex(i),new GUIContent("Cheval "+(i+1)));
                        break;
                    case CasinoGame.JackpotEnPanne: Fields("symbols,freeSpins","Symboles,Relances"); break;
                }
                if(game.game==CasinoGame.JackpotEnPanne || game.game==CasinoGame.FolieMinute)
                {
                    var items=story.FindPropertyRelative("reelLabels");
                    for(int i=0;i<items.arraySize;i++) EditorGUILayout.PropertyField(items.GetArrayElementAtIndex(i),new GUIContent("Symbole "+(i+1)));
                }
                if(tab!=3)
                {
                    EditorGUILayout.LabelField("Mode libre",EditorStyles.boldLabel);
                    Field("available","Actif au tirage"); Field("drawWeight","Poids de tirage");
                    Field("displayName","Nom en libre"); Field("rules","Règles en libre"); Field("dialogue","Dialogues en libre");
                }
                settings.ApplyModifiedProperties();
                if(tab==3)
                {
                    Fields("route,shuffle,mysteryFloor,mysteryBalance,seed,stakeVariation,maxBias,tutorialHint",
                        "Parcours,Mélanger chaque groupe,Étage mystère,Seuil de caisse ($),Graine,Variation des mises (%),Plafond du biais (%),Indice de départ");
                    try{TowerRun.Route(story.FindPropertyRelative("route").stringValue,false,new System.Random());}
                    catch(ArgumentException e){EditorGUILayout.LabelField(e.Message,EditorStyles.wordWrappedLabel);}
                }
                EditorGUILayout.LabelField("Histoire",EditorStyles.boldLabel);
                var stage=stages.GetArrayElementAtIndex(floorIndex);
                string[] names={"title","welcome","victory","defeat","stake","chance","angerFloor","breakdown","backdrop","tint"};
                string[] labels={"Nom","Arrivée","Victoire","Défaite","Mise en $","Biais de base (%)","Colère de cet étage","Dérapage de référence","Décor","Filtre"};
                for(int i=0;i<names.Length;i++) EditorGUILayout.PropertyField(stage.FindPropertyRelative(names[i]),new GUIContent(labels[i]),true);
                EditorGUILayout.LabelField("Voix de la croupière",EditorStyles.boldLabel);
                var voice=story.FindPropertyRelative("voices").GetArrayElementAtIndex(floorIndex);
                var modes=new[]{"rule","turn","idle","angry","retry"};
                var titles=new[]{"Règle dite à voix haute","Pendant le jeu","Si le joueur attend","Sous tension","Nouvelle tentative"};
                for(int i=0;i<modes.Length;i++)EditorGUILayout.PropertyField(voice.FindPropertyRelative(modes[i]),new GUIContent(titles[i]),true);
                if(tab==3)
                {
                    lines=EditorGUILayout.Foldout(lines,"Réactions et rythme",true);
                    if(lines)Fields("introduction,departures,dealerName,lettersPerSecond,chatterDelay,liftLine,matched,missed,ahead,behind,reroll,invalidClause,draw",
                        "Accueil,Ascenseur par étage,Nom,Lettres par seconde,Silence en secondes,Ascenseur,Paire trouvée,Paire ratée,Le joueur mène,La maison mène,Relance,Clause ratée,Égalité");
                    captions=EditorGUILayout.Foldout(captions,"Écrans et libellés",true);
                    if(captions)
                    {
                        Fields("upperHeight,startLabel,resumeLabel,exitLabel,paperName,headline,article,ending",
                            "Hauteur du haut,Début,Reprise,Sortie,Journal,Manchette,Article,Fin");
                        var actions=story.FindPropertyRelative("actions");
                        for(int i=0;i<actions.arraySize;i++)
                            EditorGUILayout.PropertyField(actions.GetArrayElementAtIndex(i),new GUIContent("Commande "+(i+1)));
                    }
                    EditorGUILayout.Space();
                    general=EditorGUILayout.Foldout(general,"Réglages communs, illustrations et fin",true);
                    if(general)Fields("rageBonus,initialCash,credit,retryBonus,perfectAnger,lossAnger,shake,expressions,portrait,player,scenery,table",
                        "Biais de colère,Caisse initiale,Avance,Biais par échec,Colère sans faute,Colère défaite,Secousses,Visages,Portrait,Tour et personnage,Décor,Écran titre");
                    expressionsOpen=EditorGUILayout.Foldout(expressionsOpen,"Les cinq expressions",true);
                    if(expressionsOpen)
                        for(int i=0;i<5;i++)
                        {
                            EditorGUILayout.LabelField("Expression "+(i+1),EditorStyles.boldLabel);
                            foreach(var field in new[]{"faces","faceHints","power","reactions"})
                                EditorGUILayout.PropertyField(story.FindPropertyRelative(field).GetArrayElementAtIndex(i),new GUIContent(field=="faces"?"Nom":field=="faceHints"?"Texte au survol":field=="power"?"Colère ajoutée":"Réplique"));
                        }
                }
                if(GUILayout.Button("Enregistrer les réglages")){data.ApplyModifiedProperties();AssetDatabase.SaveAssetIfDirty(game);AssetDatabase.SaveAssetIfDirty(config);}
                if(GUILayout.Button("Lancer l'histoire")) CasinoSceneBuilder.PreviewMenu();
            }

        }
        data.ApplyModifiedProperties();
        try { config.Validate(); }
        catch (InvalidOperationException error) { EditorGUILayout.LabelField(error.Message, EditorStyles.wordWrappedLabel); }
        EditorGUILayout.EndScrollView();
    }
}

[CustomEditor(typeof(CasinoFloor))]
public class CasinoFloorInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var floor=(CasinoFloor)target;
        if(GUILayout.Button("Ouvrir les réglages des deux modes"))
            CasinoConfigurationWindow.ShowGame(floor.game);
        serializedObject.Update();
        if(floor.game>=CasinoGame.OnzeSec)
            DrawPropertiesExcluding(serializedObject,"m_Script","settings");
        else DrawPropertiesExcluding(serializedObject,"m_Script");
        serializedObject.ApplyModifiedProperties();
    }
}
