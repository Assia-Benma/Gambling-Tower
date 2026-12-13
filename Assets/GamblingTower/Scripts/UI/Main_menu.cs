using UnityEngine;

public class Main_menu : MonoBehaviour
{
    public CasinoConfig configuration;
    void Start()
    {
        if (configuration == null) return;
        gameObject.AddComponent<TowerScreen>().Open(configuration);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
