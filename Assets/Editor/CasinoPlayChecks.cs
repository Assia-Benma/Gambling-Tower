using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

[InitializeOnLoad]
public static class CasinoPlayChecks
{
    const string Pending = "GamblingTower.Checks.Pending";
    const string Passed = "GamblingTower.Checks.Passed";
    static int phase;
    static double deadline;

    static CasinoPlayChecks() => EditorApplication.playModeStateChanged += OnStateChanged;

    [MenuItem("Gambling Tower/Vérifier boutons et jeux")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Arrête le mode Jeu avant de lancer les vérifications.");
            return;
        }
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SessionState.SetBool(Pending, true);
        SessionState.SetBool(Passed, false);
        EditorSceneManager.OpenScene("Assets/Scenes/Main_menu.unity");
        EditorApplication.EnterPlaymode();
    }

    static void OnStateChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Pending, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            phase = 0;
            deadline = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update -= Tick;
            var passed = SessionState.GetBool(Passed, false);
            SessionState.SetBool(Pending, false);
            if (passed) Debug.Log("CASINO_PLAYMODE_OK — Start Game, règles, actions des six jeux, Rejouer, Jeu suivant, Menu et Exit.");
            else Debug.LogError("CASINO_PLAYMODE_FAILED");
            if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        }
    }

    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Délai dépassé pendant les tests du menu.");
            if (!EditorApplication.isPlaying || Time.frameCount < 2) return;
            if (phase == 0)
            {
                Assert.AreEqual("Main_menu", SceneManager.GetActiveScene().name);
                var button = GameObject.Find("btn_start").GetComponent<Button>();
                Assert.IsTrue(button.interactable);
                CheckPointer(button);
                phase = 1;
                button.onClick.Invoke();
            }
            else if (phase == 1 && SceneManager.GetActiveScene().name == "CasinoTable")
            {
                var controller = UnityEngine.Object.FindFirstObjectByType<CasinoTableController>();
                if (controller == null || controller.Round == null) return;
                Assert.IsTrue(controller.gameArea.childCount > 0);
                CheckPointer(controller.view.FindButton("start"));
                CasinoChecks.CheckButtons(controller);
                phase = 2;
                CasinoChecks.Click(controller.view, "menu");
            }
            else if (phase == 2 && SceneManager.GetActiveScene().name == "Main_menu")
            {
                var exit = GameObject.Find("btn_exit").GetComponent<Button>();
                Assert.IsTrue(exit.interactable);
                CheckPointer(exit);
                SessionState.SetBool(Passed, true);
                EditorApplication.update -= Tick;
                exit.onClick.Invoke();
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            SessionState.SetBool(Passed, false);
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }
    }

    static void CheckPointer(Button button)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.IsTrue(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button,
            "Un élément bloque le clic sur " + button.name + " : " + string.Join(", ", hits.ConvertAll(hit => hit.gameObject.name)) + " ; position=" + pointer.position);
    }
}
