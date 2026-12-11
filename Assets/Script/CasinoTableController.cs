using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CasinoTableController : MonoBehaviour
{
    public CasinoConfig configuration;
    public CasinoFloor floor;
    public RectTransform gameArea;
    public Image background;
    public Image dealerPortrait;
    public CasinoDialogue dialogue;
    public CasinoGameView view;
    public CasinoRound Round { get; private set; }
    public string Error { get; private set; }
    readonly System.Random random = new System.Random();
    GameObject currentGame;

    void Start() => NextGame();

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (dialogue.gameObject.activeSelf) dialogue.Close();
        else ReturnToMenu();
    }

    [ContextMenu("Charger ce jeu")]
    public void LoadSelectedFloor() => SetFloor(floor);

    public void NextGame()
    {
        try
        {
            if (configuration == null) throw new InvalidOperationException("Configuration du casino manquante.");
            SetFloor(configuration.PickNext(random, floor));
        }
        catch (InvalidOperationException error)
        {
            Error = error.Message;
            Round = null;
            view.Render();
        }
    }

    public void RestartRound() => SetFloor(floor);

    public void SetFloor(CasinoFloor next)
    {
        if (next == null) throw new ArgumentNullException(nameof(next));
        floor = next;
        dialogue.Close();
        background.sprite = floor.background;
        dealerPortrait.gameObject.SetActive(false);
        SetDealerSprite(0);
        view.Clear();
        if (currentGame != null)
        {
            currentGame.SetActive(false);
            if (Application.isPlaying) Destroy(currentGame);
            else DestroyImmediate(currentGame);
        }
        Error = null;
        Round = new CasinoRound(floor, random, configuration.texts);
        currentGame = floor.gamePrefab != null ? Instantiate(floor.gamePrefab, gameArea, false) : null;
        if (currentGame == null) view.OpenRound();
    }

    public bool SetDealerSprite(int index)
    {
        if (floor == null || floor.dealerSprites == null || index < 0 || index >= floor.dealerSprites.Length ||
            floor.dealerSprites[index] == null) return false;
        dealerPortrait.sprite = floor.dealerSprites[index];
        dealerPortrait.gameObject.SetActive(true);
        return true;
    }

    public void ShowDialogue() => dialogue.Show(floor.dialogue);
    public void ReturnToMenu() => SceneManager.LoadScene("Main_menu");
}
