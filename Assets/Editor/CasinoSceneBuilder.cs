using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CasinoSceneBuilder
{
    const string ScenePath = "Assets/Scenes/CasinoTable.unity";
    const string MenuPath = "Assets/Scenes/Main_menu.unity";
    const string SketchPath = "Assets/Images/CasinoSketch.jpg";
    const string FloorsPath = "Assets/Casino/Games";

    [MenuItem("Gambling Tower/Créer la scène du casino")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!Application.isBatchMode && File.Exists(ScenePath) && !EditorUtility.DisplayDialog(
                "Reconstruire le casino ?", "La scène CasinoTable sera remplacée. Les configurations d'étage sont conservées.",
                "Reconstruire", "Annuler")) return;
        AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath(SketchPath);
        Assert.IsNotNull(importer, "Le croquis d'Assiette est requis.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.SaveAndReimport();
        var sketch = AssetDatabase.LoadAssetAtPath<Sprite>(SketchPath);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.transform.position = new Vector3(0, 2, -10);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        new GameObject("Décor 3D — emplacement vide");
        var canvas = new GameObject("Interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            .GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var content = ConfigureLayout(canvas, camera, .52f);
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule))
            .GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var background = Image("Croquis d'Assiette", content, Vector2.zero, Vector2.one, Color.white);
        background.sprite = sketch;
        var area = Rect("Zone de jeu — vide", content, new Vector2(.125f, .05f), new Vector2(.89f, .50f));
        var portrait = Image("Croupière — vos sprites", content, new Vector2(.32f, .52f), new Vector2(.68f, .96f), Color.white);
        portrait.preserveAspect = true;
        portrait.gameObject.SetActive(false);

        var dialogueImage = Image("Dialogue — masqué par défaut", content,
            new Vector2(.16f, .06f), new Vector2(.84f, .28f), new Color(.15f, .09f, .14f, .98f));
        var dialogue = dialogueImage.gameObject.AddComponent<CasinoDialogue>();
        var body = Rect("Texte du dialogue", dialogue.transform, Vector2.zero, Vector2.one);
        body.offsetMin = new Vector2(30, 20);
        body.offsetMax = new Vector2(-30, -20);
        var text = body.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        text.fontSize = 28;
        text.color = Color.white;
        text.text = string.Empty;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        dialogue.body = text;
        dialogueImage.raycastTarget = true;
        var advance = dialogueImage.gameObject.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(advance.onClick, dialogue.Next);
        dialogue.Close();

        var controller = new GameObject("Casino — session").AddComponent<CasinoTableController>();
        controller.gameArea = area;
        controller.background = background;
        controller.dealerPortrait = portrait;
        controller.dialogue = dialogue;
        var floors = CreateFloors(sketch);
        var config = AssetDatabase.LoadAssetAtPath<CasinoConfig>(CasinoConfigurationWindow.ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<CasinoConfig>();
            config.games = floors;
            AssetDatabase.CreateAsset(config, CasinoConfigurationWindow.ConfigPath);
        }
        controller.configuration = config;
        controller.floor = null;
        var view = controller.gameObject.AddComponent<CasinoGameView>();
        view.owner = controller;
        view.font = text.font;
        view.rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Casino/Rounded.png");
        controller.view = view;
        EditorSceneManager.SaveScene(scene, ScenePath);
        ConfigureMenu();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuPath, true),
            new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.defaultIsNativeResolution = false;
        AssetDatabase.SaveAssets();
        Verify();
        Debug.Log("CASINO_SETUP_OK");
    }

    static CasinoFloor[] CreateFloors(Sprite sketch)
    {
        if (AssetDatabase.IsValidFolder("Assets/Casino/Floors") && !AssetDatabase.IsValidFolder(FloorsPath))
            Assert.AreEqual(string.Empty, AssetDatabase.MoveAsset("Assets/Casino/Floors", FloorsPath));
        Directory.CreateDirectory(FloorsPath);
        AssetDatabase.Refresh();
        var games = new[] { CasinoGame.Memory, CasinoGame.Pouilleux, CasinoGame.RouletteLite,
            CasinoGame.Poker, CasinoGame.Bataille, CasinoGame.President };
        var floors = new CasinoFloor[games.Length];
        for (var i = 0; i < games.Length; i++)
        {
            var assetName = games[i] == CasinoGame.RouletteLite ? "Roulette" : games[i].ToString();
            var path = $"{FloorsPath}/{assetName}.asset";
            var legacy = $"{FloorsPath}/Etage{i + 1}-{games[i]}.asset";
            if (!File.Exists(path) && File.Exists(legacy))
                Assert.AreEqual(string.Empty, AssetDatabase.MoveAsset(legacy, path));
            floors[i] = AssetDatabase.LoadAssetAtPath<CasinoFloor>(path);
            if (floors[i] == null)
            {
                floors[i] = ScriptableObject.CreateInstance<CasinoFloor>();
                floors[i].game = games[i];
                floors[i].background = sketch;
                AssetDatabase.CreateAsset(floors[i], path);
            }
            floors[i].name = assetName;
            if (string.IsNullOrWhiteSpace(floors[i].displayName))
                floors[i].displayName = games[i] == CasinoGame.President ? "Président" : assetName;
            if (string.IsNullOrWhiteSpace(floors[i].rules)) floors[i].rules = DefaultRules(games[i]);
            EditorUtility.SetDirty(floors[i]);
        }
        return floors;
    }

    static string DefaultRules(CasinoGame game)
    {
        switch (game)
        {
            case CasinoGame.Memory: return "Retournez deux cartes. Une paire identique reste visible. Retrouvez toutes les paires avant d'épuiser vos essais.";
            case CasinoGame.Pouilleux: return "Une dame est retirée du paquet. Les paires de même valeur sont défaussées. Piochez une carte chez la croupière, puis elle pioche chez vous. Videz votre main : la dernière dame est le pouilleux.";
            case CasinoGame.RouletteLite: return "Pariez sur Pair, Impair ou Zéro. Les numéros commencent à zéro. Le zéro ne gagne que pour le pari Zéro. Les chances affichées correspondent au nombre de numéros configuré.";
            case CasinoGame.Poker: return "Vous et la croupière recevez cinq cartes. Sélectionnez de zéro à cinq cartes à échanger une seule fois. La meilleure combinaison gagne ; les cartes restantes départagent les égalités.";
            case CasinoGame.Bataille: return "Manche courte : tirez une carte chacun. La plus forte remporte le pli. En cas d'égalité, une carte cachée puis une nouvelle comparaison, si possible. À la fin du paquet, le plus de cartes remportées gagne.";
            case CasinoGame.President: return "Duel à cartes seules. Posez une carte strictement plus forte ou passez. Le 2 est plus fort que l'As. Après une passe, l'autre joueur ouvre un nouveau pli. Le premier à vider sa main gagne.";
            default: throw new System.ArgumentOutOfRangeException(nameof(game));
        }
    }

    static RectTransform ConfigureLayout(Canvas canvas, Camera camera, float bottomFraction)
    {
        canvas.transform.localScale = Vector3.one;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var content = canvas.transform.Find("Écran 16-9") as RectTransform;
        if (content == null)
        {
            content = Rect("Écran 16-9", canvas.transform, Vector2.zero, Vector2.one);
            for (var i = canvas.transform.childCount - 1; i >= 0; i--)
            {
                var child = canvas.transform.GetChild(i);
                if (child == content) continue;
                var rect = (RectTransform)child;
                var position = rect.anchoredPosition;
                var size = rect.sizeDelta;
                rect.SetParent(content, false);
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
            }
            var fitter = content.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9;
        }
        var layout = canvas.GetComponent<ClassicScreenLayout>();
        if (layout == null)
        {
            layout = canvas.gameObject.AddComponent<ClassicScreenLayout>();
            layout.leftBar = Image("Bande noire gauche", canvas.transform, Vector2.zero, Vector2.zero, Color.black).rectTransform;
            layout.rightBar = Image("Bande noire droite", canvas.transform, Vector2.zero, Vector2.zero, Color.black).rectTransform;
            layout.topBar = Image("Bande noire haute", canvas.transform, Vector2.zero, Vector2.zero, Color.black).rectTransform;
            layout.bottomBar = Image("Bande noire basse", canvas.transform, Vector2.zero, Vector2.zero, Color.black).rectTransform;
        }
        layout.contentCamera = camera;
        layout.bottomFraction = bottomFraction;
        layout.Refresh();
        return content;
    }

    static void ConfigureMenu()
    {
        var menu = EditorSceneManager.OpenScene(MenuPath);
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var camera = Camera.main;
        if (camera == null)
        {
            camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }
        ConfigureLayout(canvas, camera, 0);
        var events = Object.FindFirstObjectByType<EventSystem>();
        foreach (var graphic in Object.FindObjectsByType<Graphic>())
            if (graphic.GetComponentInParent<Button>() == null) graphic.raycastTarget = false;
        foreach (var button in Object.FindObjectsByType<Button>())
        {
            button.image.color = new Color(.98f, .94f, .86f, 1);
            if (button.name == "btn_start") events.firstSelectedGameObject = button.gameObject;
            if (button.name == "btn_settings" && button.onClick.GetPersistentEventCount() == 0)
                button.interactable = false;
        }
        foreach (var label in Object.FindObjectsByType<TMP_Text>())
            label.color = new Color(.16f, .04f, .07f, 1);
        EditorSceneManager.SaveScene(menu);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static Image Image(string name, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        var image = Rect(name, parent, min, max).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    [MenuItem("Gambling Tower/Tester le menu")]
    public static void PreviewMenu() => Play(MenuPath);

    [MenuItem("Gambling Tower/Jouer dans le casino")]
    public static void Preview() => Play(ScenePath);

    static void Play(string path)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(path);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
    }

    public static void Verify() => CasinoChecks.Run();

    public static void BuildAndCapture()
    {
        Build();
        Capture("Logs/CasinoPreview.png");
        EditorSceneManager.OpenScene(MenuPath);
        Capture("Logs/MenuPreview.png");
    }

    static void Capture(string path)
    {
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var layout = canvas.GetComponent<ClassicScreenLayout>();
        layout.enabled = false;
        layout.leftBar.gameObject.SetActive(false);
        layout.rightBar.gameObject.SetActive(false);
        layout.topBar.gameObject.SetActive(false);
        layout.bottomBar.gameObject.SetActive(false);
        canvas.GetComponent<CanvasScaler>().enabled = false;
        var camera = Camera.main;
        var target = RenderTexture.GetTemporary(1920, 1080, 24);
        camera.rect = new Rect(0, 0, 1, 1);
        camera.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        canvas.scaleFactor = 1;
        canvas.transform.localScale = Vector3.one;
        var content = (RectTransform)canvas.transform.Find("Écran 16-9");
        content.GetComponent<AspectRatioFitter>().enabled = false;
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        content.offsetMin = content.offsetMax = Vector2.zero;
        foreach (var graphic in canvas.GetComponentsInChildren<Graphic>()) graphic.SetAllDirty();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform);
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(image);
    }
}
