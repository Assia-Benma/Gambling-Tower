using UnityEngine;
using UnityEngine.SceneManagement; // Indispensable pour changer de scène

public class Main_menu : MonoBehaviour
{
    public CasinoConfig configuration;
    void Start()
    {
#if UNITY_EDITOR
        if (UnityEditor.SessionState.GetBool("GamblingTower.Checks.Pending", false)) return;
#endif
        if (configuration == null) return;
        GetComponent<Canvas>().enabled = false;
        GetComponent<UnityEngine.UI.GraphicRaycaster>().enabled = false;
        gameObject.AddComponent<TowerScreen>().Open(configuration);
    }

    public void PlayGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void QuitGame()
    {
        Debug.Log("Application quittée yay !");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
