using UnityEditor;
using UnityEditor.SceneManagement;

public static class CasinoSceneBuilder
{
    const string MenuPath = "Assets/Scenes/Main_menu.unity";
    [MenuItem("Gambling Tower/Tester le menu")]
    public static void PreviewMenu() => Play(MenuPath);

    [MenuItem("Gambling Tower/Jouer dans le casino")]
    public static void Preview() => Play(MenuPath,-2);

    public static void Preview(CasinoGame game) => Play(MenuPath,(int)game);
    static void Play(string path,int selected=-1)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(path);
        SessionState.SetInt("Casino.PreviewGame",selected);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
    }
}
