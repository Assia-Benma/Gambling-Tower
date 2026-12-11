using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class CasinoDialogue : MonoBehaviour
{
    public TMP_Text body;
    string[] lines;
    int current;

    public void Show(string[] messages)
    {
        if (messages == null || messages.Length == 0)
        {
            Close();
            return;
        }
        lines = messages;
        current = 0;
        body.text = lines[current] ?? string.Empty;
        gameObject.SetActive(true);
    }

    public void Next()
    {
        if (lines == null || ++current >= lines.Length) Close();
        else body.text = lines[current] ?? string.Empty;
    }

    public void Close()
    {
        lines = null;
        body.text = string.Empty;
        gameObject.SetActive(false);
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            Next();
    }
}
