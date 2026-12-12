using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class CasinoConfigurationWindow : EditorWindow
{
    public const string ConfigPath = "Assets/Casino/CasinoConfig.asset";
    Vector2 scroll;
    int tab=3, selected, floorIndex;
    bool general, grimaces, captions, lines;

    [MenuItem("Gambling Tower/Configuration")]
    public static void Open() => GetWindow<CasinoConfigurationWindow>("Casino — configuration");

    void OnGUI()
    {
        var config = AssetDatabase.LoadAssetAtPath<CasinoConfig>(ConfigPath);
        if (config == null)
        {
            return;
        }
        tab = GUILayout.Toolbar(tab, new[] { "Libre", "Jeux", "Textes", "Histoire" });
        scroll = EditorGUILayout.BeginScrollView(scroll);
        var data = new SerializedObject(config);
        data.Update();
        if (tab == 0)
        {
            EditorGUILayout.PropertyField(data.FindProperty("games"), new GUIContent("Jeux disponibles"), true);
            if (config.games != null)
            {
                var total = config.games.Where(g => g != null && g.available && g.drawWeight > 0).Sum(g => (double)g.drawWeight);
                foreach (var game in config.games.Where(g => g != null))
                    EditorGUILayout.LabelField(game.displayName, (game.available && total > 0 ? 100 * game.drawWeight / total : 0).ToString("0.##") + " % au premier tirage");
            }
            if (GUILayout.Button("tester le menu")) CasinoSceneBuilder.PreviewMenu();
            if (GUILayout.Button("Vérifier les boutons et les jeux")) CasinoPlayChecks.Run();
        }
        else if (tab == 1 && config.games != null && config.games.Length > 0)
        {
            selected = Mathf.Clamp(selected, 0, config.games.Length - 1);
            selected = EditorGUILayout.Popup("Jeu", selected,
                config.games.Select(g => g != null ? g.displayName : "Référence manquante").ToArray());
            var game = config.games[selected];
            if (game != null)
            {
                var settings = new SerializedObject(game);
                settings.Update();
                foreach (var field in new[] { "displayName", "game", "available", "drawWeight", "rules" })
                    EditorGUILayout.PropertyField(settings.FindProperty(field), true);
                var rules = settings.FindProperty("settings");
                if (game.game == CasinoGame.Memory)
                {
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("memoryPairs"), new GUIContent("Nombre de paires"));
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("memoryAttempts"), new GUIContent("Nombre d'essais"));
                }
                if (game.game == CasinoGame.RouletteLite)
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("rouletteNumbers"), new GUIContent("Nombre de numéros"));
                if (game.game == CasinoGame.Bataille || game.game == CasinoGame.President)
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("handSize"), new GUIContent("Cartes par joueur"));
                if (game.game == CasinoGame.President)
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("opponentPassPercent"), new GUIContent("Passes volontaires de l'IA (%)"));
                foreach (var field in new[] { "background", "dealerSprites", "dialogue", "gamePrefab" })
                    EditorGUILayout.PropertyField(settings.FindProperty(field), true);
                settings.ApplyModifiedProperties();
                if (GUILayout.Button("Sélectionner l'asset")) Selection.activeObject = game;
            }
        }
        else if (tab == 2) EditorGUILayout.PropertyField(data.FindProperty("texts"), new GUIContent("Textes et boutons"), true);
        else if(tab==3)
        {
            var story=data.FindProperty("story");
            var stages=story.FindPropertyRelative("stages");
            void Fields(string keys,string labels)
            {
                var ids=keys.Split(',');var titles=labels.Split(',');
                for(int i=0;i<ids.Length;i++)
                    EditorGUILayout.PropertyField(story.FindPropertyRelative(ids[i]),new GUIContent(titles[i]),true);
            }
            Fields("route,shuffle,seed,stakeVariation,diceVariation,maxBias,tutorialHint",
                "Parcours,Mélanger chaque groupe,Graine,Variation des mises (%),Variation du plafond,Plafond du biais (%),Indice de départ");
            try{TowerRun.Route(story.FindPropertyRelative("route").stringValue,false,new System.Random());}
            catch(ArgumentException e){EditorGUILayout.HelpBox(e.Message,MessageType.Error);}
            if(stages.arraySize==11)
            {
                floorIndex=EditorGUILayout.Popup("Jeu",floorIndex,config.story.stages.Select((s,i)=>(i+1)+"  /  "+s.title).ToArray());
                var stage=stages.GetArrayElementAtIndex(floorIndex);
                string[] names={"title","welcome","victory","defeat","stake","chance","angerFloor","breakdown","backdrop","tint"};
                string[] labels={"Nom","Arrivée","Victoire","Défaite","Mise en $","Biais de base (%)","Colère de cet étage","Dérapage de référence","Décor","Filtre"};
                for(int i=0;i<names.Length;i++) EditorGUILayout.PropertyField(stage.FindPropertyRelative(names[i]),new GUIContent(labels[i]),true);
                EditorGUILayout.LabelField("Voix de la croupière",EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("Sépare les variantes avec |. Variables : {paires} {essais} {cible} {but} {mise} {solde} {étage} {relances} {fautes}.",MessageType.Info);
                var voice=story.FindPropertyRelative("voices").GetArrayElementAtIndex(floorIndex);
                var modes=new[]{"rule","turn","idle","angry","retry"};
                var titles=new[]{"Règle dite à voix haute","Pendant le jeu","Si le joueur attend","Sous tension","Nouvelle tentative"};
                for(int i=0;i<modes.Length;i++)EditorGUILayout.PropertyField(voice.FindPropertyRelative(modes[i]),new GUIContent(titles[i]),true);
                lines=EditorGUILayout.Foldout(lines,"Réactions et rythme",true);
                if(lines)Fields("dealerName,lettersPerSecond,chatterDelay,liftLine,matched,missed,ahead,behind,reroll,invalidClause,draw",
                    "Nom,Lettres par seconde,Silence en secondes,Ascenseur,Paire trouvée,Paire ratée,Le joueur mène,La maison mène,Relance,Clause ratée,Égalité");
                captions=EditorGUILayout.Foldout(captions,"Écrans et libellés",true);
                if(captions)
                {
                    Fields("upperHeight,title,startLabel,resumeLabel,exitLabel,paperName,headline,article,prize,ending",
                        "Hauteur du haut,Titre du jeu,Début,Reprise,Sortie,Journal,Manchette,Article,Objet,Fin");
                    foreach(var name in new[]{"actions","reelLabels"})
                    {
                        var items=story.FindPropertyRelative(name);
                        for(int i=0;i<items.arraySize;i++)
                            EditorGUILayout.PropertyField(items.GetArrayElementAtIndex(i),new GUIContent((name=="actions"?"Commande ":"Symbole ")+(i+1)));
                    }
                }
                EditorGUILayout.Space();
                general=EditorGUILayout.Foldout(general,"Réglages communs, illustrations et fin",true);
                if(general)Fields("freeSpins,strikes,rageBonus,initialCash,credit,retryBonus,perfectAnger,lossAnger,shake,expressions,portrait,player,scenery,table,diceTarget,auctionWins,cupWins,symbols,roofLocks",
                    "Relances machine,Erreurs du contrat,Biais de colère,Caisse initiale,Avance,Biais par échec,Colère sans faute,Colère défaite,Secousses,Visages,Portrait,Personnage,Maquette,Tapis,Plafond du dé,Ventes requises,Points au bonneteau,Nombre de symboles,Verrous");
                grimaces=EditorGUILayout.Foldout(grimaces,"Les six grimaces",true);
                if(grimaces)
                    for(int i=0;i<6;i++)
                    {
                        EditorGUILayout.LabelField("Grimace "+(i+1),EditorStyles.boldLabel);
                        foreach(var field in new[]{"faces","power","reactions"})
                            EditorGUILayout.PropertyField(story.FindPropertyRelative(field).GetArrayElementAtIndex(i),new GUIContent(field=="faces"?"Nom":field=="power"?"Colère ajoutée":"Réplique"));
                    }
                if(GUILayout.Button("Enregistrer les réglages")){data.ApplyModifiedProperties();AssetDatabase.SaveAssetIfDirty(config);}
                if(GUILayout.Button("Lancer l'histoire")) CasinoSceneBuilder.PreviewMenu();
            }
            else EditorGUILayout.HelpBox("config invalide",MessageType.Error);
        }
        data.ApplyModifiedProperties();
        try { config.Validate(); }
        catch (InvalidOperationException error) { EditorGUILayout.HelpBox(error.Message, MessageType.Error); }
        EditorGUILayout.EndScrollView();
    }
}
