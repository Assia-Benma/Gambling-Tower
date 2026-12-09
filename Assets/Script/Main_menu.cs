using UnityEngine;
using UnityEngine.SceneManagement; // Indispensable pour changer de scène

public class Main_menu : MonoBehaviour
{
    public void PlayGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void QuitGame()
    {
        Debug.Log("Application quittée yay !");
        Application.Quit();
    }
}
