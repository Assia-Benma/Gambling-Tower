using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class CasinoConfigurationWindow : EditorWindow
{
    public const string ConfigPath = "Assets/Casino/CasinoConfig.asset";
    Vector2 scroll;
    int tab, selected;

    [MenuItem("Gambling Tower/Configuration")]
    public static void Open() => GetWindow<CasinoConfigurationWindow>("Casino — configuration");

    void OnGUI()
    {
        var config = AssetDatabase.LoadAssetAtPath<CasinoConfig>(ConfigPath);
        if (config == null)
        {
            EditorGUILayout.HelpBox("Crée d'abord la scène via Gambling Tower → Créer la scène du casino.", MessageType.Info);
            return;
        }
        tab = GUILayout.Toolbar(tab, new[] { "Session", "Jeux", "Textes" });
        scroll = EditorGUILayout.BeginScrollView(scroll);
        var data = new SerializedObject(config);
        data.Update();
        if (tab == 0)
        {
            EditorGUILayout.HelpBox("L'ordre de la liste n'est pas l'ordre des parties. Le tirage utilise les poids des jeux activés et évite de répéter immédiatement le même jeu.", MessageType.Info);
            EditorGUILayout.PropertyField(data.FindProperty("games"), new GUIContent("Jeux disponibles"), true);
            if (config.games != null)
            {
                var total = config.games.Where(g => g != null && g.available && g.drawWeight > 0).Sum(g => (double)g.drawWeight);
                foreach (var game in config.games.Where(g => g != null))
                    EditorGUILayout.LabelField(game.displayName, (game.available && total > 0 ? 100 * game.drawWeight / total : 0).ToString("0.##") + " % au premier tirage");
            }
            if (GUILayout.Button("Tester le menu")) CasinoSceneBuilder.PreviewMenu();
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
                EditorGUILayout.HelpBox("Le poids règle la probabilité de tirer ce jeu, pas ses chances de victoire.", MessageType.None);
                var rules = settings.FindProperty("settings");
                if (game.game == CasinoGame.Memory)
                {
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("memoryPairs"), new GUIContent("Nombre de paires"));
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("memoryAttempts"), new GUIContent("Nombre d'essais"));
                }
                if (game.game == CasinoGame.RouletteLite)
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("rouletteNumbers"), new GUIContent("Nombre de numéros (zéro inclus)"));
                if (game.game == CasinoGame.Bataille || game.game == CasinoGame.President)
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("handSize"), new GUIContent("Cartes par joueur"));
                if (game.game == CasinoGame.President)
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("opponentPassPercent"), new GUIContent("Passes volontaires de l'IA (%)"));
                foreach (var field in new[] { "background", "dealerSprites", "dialogue", "gamePrefab" })
                    EditorGUILayout.PropertyField(settings.FindProperty(field), true);
                EditorGUILayout.HelpBox("Game Prefab est facultatif : vide = jeu de base intégré. Remplis-le pour remplacer ce jeu par votre propre interface.", MessageType.None);
                settings.ApplyModifiedProperties();
                if (GUILayout.Button("Sélectionner l'asset")) Selection.activeObject = game;
            }
        }
        else if (tab == 2) EditorGUILayout.PropertyField(data.FindProperty("texts"), new GUIContent("Textes et boutons"), true);
        data.ApplyModifiedProperties();
        try { config.Validate(); }
        catch (InvalidOperationException error) { EditorGUILayout.HelpBox(error.Message, MessageType.Error); }
        EditorGUILayout.EndScrollView();
    }
}
