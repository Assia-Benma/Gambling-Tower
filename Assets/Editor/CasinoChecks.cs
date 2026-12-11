using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CasinoChecks
{
    [MenuItem("Gambling Tower/Vérifier les règles")]
    public static void Run()
    {
        var config = AssetDatabase.LoadAssetAtPath<CasinoConfig>(CasinoConfigurationWindow.ConfigPath);
        Assert.IsNotNull(config);
        config.Validate();
        CheckProbabilities(config);
        CheckPoker();
        CheckMemory(config);
        CheckRoulette(config);
        foreach (var definition in config.games)
        {
            Assert.IsFalse(System.IO.Path.GetFileName(AssetDatabase.GetAssetPath(definition)).StartsWith("Etage"));
            for (var seed = 0; seed < 32; seed++)
            {
                var round = new CasinoRound(definition, new System.Random(seed), config.texts);
                Assert.AreEqual(round.player.Count + round.opponent.Count, round.player.Concat(round.opponent).Distinct().Count());
                Complete(round, i => Assert.IsTrue(round.Choose(i)), () => Assert.IsTrue(round.Primary()));
                Assert.IsTrue(round.Finished);
                Assert.IsFalse(round.Choose(0), "Une manche terminée ne doit plus accepter de coups.");
                Assert.IsFalse(round.Primary());
            }
        }
        EditorSceneManager.OpenScene("Assets/Scenes/Main_menu.unity");
        var start = GameObject.Find("btn_start").GetComponent<Button>();
        Assert.AreEqual("PlayGame", start.onClick.GetPersistentMethodName(0));
        Assert.IsNotNull(start.onClick.GetPersistentTarget(0) as Main_menu);
        Assert.AreEqual("QuitGame", GameObject.Find("btn_exit").GetComponent<Button>().onClick.GetPersistentMethodName(0));
        foreach (var rect in Object.FindObjectsByType<RectTransform>())
            Assert.IsFalse(float.IsNaN(rect.anchoredPosition.x) || float.IsNaN(rect.anchoredPosition.y), rect.name);
        foreach (var size in new[] { new Vector2(1920, 1080), new Vector2(3440, 1440), new Vector2(1024, 768) })
        {
            var viewport = ClassicScreenLayout.FitViewport(size.x, size.y);
            Assert.IsTrue(Mathf.Approximately(viewport.width * size.x / (viewport.height * size.y), 16f / 9));
        }
        EditorSceneManager.OpenScene("Assets/Scenes/CasinoTable.unity");
        var controller = Object.FindFirstObjectByType<CasinoTableController>();
        controller.dialogue.Show(new[] { "Première réplique", "Deuxième réplique" });
        Assert.IsTrue(controller.dialogue.gameObject.activeSelf);
        controller.dialogue.Next();
        Assert.AreEqual("Deuxième réplique", controller.dialogue.body.text);
        controller.dialogue.Next();
        Assert.IsFalse(controller.dialogue.gameObject.activeSelf);
        CheckButtons(controller);
        controller.SetFloor(controller.configuration.games[0]);
        Debug.Log("CASINO_VERIFY_OK — règles, probabilités, cartes et boutons des six jeux vérifiés.");
    }

    public static void CheckButtons(CasinoTableController controller)
    {
        foreach (var definition in controller.configuration.games)
        {
            controller.SetFloor(definition);
            var round = controller.Round;
            Click(controller.view, "start");
            Click(controller.view, "rules");
            Assert.AreEqual(round, controller.Round, "Consulter les règles ne doit pas recommencer la partie.");
            Click(controller.view, "start");
            CompleteView(controller);
            Assert.IsNotNull(controller.view.FindButton("next"));
            Click(controller.view, "retry");
            Assert.IsTrue(round != controller.Round);
            Click(controller.view, "start");
            CompleteView(controller);
            var previous = controller.floor;
            Click(controller.view, "next");
            if (controller.configuration.games.Count(g => g.available && g.drawWeight > 0) > 1)
                Assert.IsTrue(previous != controller.floor, "Le jeu suivant ne doit pas répéter le précédent.");
        }
    }

    public static void CompleteView(CasinoTableController controller)
    {
        var game = controller.floor.game;
        Complete(controller.Round,
            i => Click(controller.view, (game == CasinoGame.RouletteLite ? "bet-" : "card-") + i),
            () => Click(controller.view, "primary"));
    }

    public static void Click(CasinoGameView view, string id)
    {
        var button = view.FindButton(id);
        Assert.IsNotNull(button, "Bouton absent : " + id);
        Assert.IsTrue(button.interactable && button.gameObject.activeInHierarchy, "Bouton inactif : " + id);
        button.onClick.Invoke();
    }

    public static void Complete(CasinoRound round, Action<int> choose, Action primary)
    {
        for (var turn = 0; !round.Finished && turn < 2000; turn++)
        {
            switch (round.definition.game)
            {
                case CasinoGame.Memory:
                    var first = Array.FindIndex(round.matched, matched => !matched);
                    var second = Array.FindIndex(round.memory, value => value == round.memory[first]);
                    if (second == first) second = Array.FindLastIndex(round.memory, value => value == round.memory[first]);
                    choose(first); choose(second);
                    break;
                case CasinoGame.Pouilleux:
                case CasinoGame.RouletteLite: choose(0); break;
                case CasinoGame.Poker: choose(0); primary(); break;
                case CasinoGame.Bataille: primary(); break;
                case CasinoGame.President:
                    var index = round.player.FindIndex(round.CanPlayPresident);
                    if (index >= 0) choose(index);
                    else primary();
                    break;
            }
        }
        Assert.IsTrue(round.Finished, "La partie ne se termine pas : " + round.definition.game);
    }

    static void CheckProbabilities(CasinoConfig source)
    {
        var config = ScriptableObject.CreateInstance<CasinoConfig>();
        var a = Object.Instantiate(source.games[0]);
        var b = Object.Instantiate(source.games[1]);
        try
        {
            a.available = b.available = true;
            a.drawWeight = 1; b.drawWeight = 3;
            config.games = new[] { a, b };
            Assert.AreEqual(a, config.PickNext(new FixedRandom(0), null));
            Assert.AreEqual(a, config.PickNext(new FixedRandom(.24999), null));
            Assert.AreEqual(b, config.PickNext(new FixedRandom(.25), null));
            Assert.AreEqual(b, config.PickNext(new FixedRandom(.99999), null));
            Assert.AreEqual(b, config.PickNext(new FixedRandom(0), a));
            b.available = false;
            Assert.AreEqual(a, config.PickNext(new FixedRandom(0), a));
            a.drawWeight = 0;
            Throws<InvalidOperationException>(config.Validate);
            a.drawWeight = float.NaN;
            Throws<InvalidOperationException>(config.Validate);
            a.drawWeight = 1;
            config.games = new[] { a, a };
            Throws<InvalidOperationException>(config.Validate);
        }
        finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(config); }
    }

    static void CheckMemory(CasinoConfig config)
    {
        var definition = Object.Instantiate(config.games.First(g => g.game == CasinoGame.Memory));
        try
        {
            definition.settings.memoryPairs = 2;
            definition.settings.memoryAttempts = 2;
            var round = new CasinoRound(definition, new System.Random(5), config.texts);
            Assert.IsFalse(round.Choose(-1));
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var other = Array.FindIndex(round.memory, value => value != round.memory[0]);
                Assert.IsTrue(round.Choose(0));
                Assert.IsFalse(round.Choose(0));
                Assert.IsTrue(round.Choose(other));
                Assert.IsFalse(round.Choose(Array.FindLastIndex(round.memory, value => value == round.memory[0])));
                Assert.IsTrue(round.Primary());
                Assert.IsFalse(round.revealed.Any(value => value));
            }
            Assert.AreEqual(CasinoResult.Loss, round.result);
        }
        finally { Object.DestroyImmediate(definition); }
        var cards = new List<int> { Card(4, 0), Card(4, 1), Card(4, 2), Card(7, 0), Card(7, 1) };
        CasinoRound.DiscardPairs(cards);
        Assert.AreEqual(1, cards.Count);
        Assert.AreEqual(4, CasinoRound.Rank(cards[0]));
        Assert.IsTrue(CasinoRound.PresidentStrength(Card(2, 0)) > CasinoRound.PresidentStrength(Card(14, 0)));
    }

    static void CheckRoulette(CasinoConfig config)
    {
        var definition = config.games.First(g => g.game == CasinoGame.RouletteLite);
        for (var bet = 0; bet < 3; bet++)
        {
            var round = new CasinoRound(definition, new FixedRandom(0), config.texts);
            Assert.IsTrue(round.Choose(bet));
            Assert.AreEqual(0, round.rouletteNumber);
            Assert.AreEqual(bet == 2 ? CasinoResult.Win : CasinoResult.Loss, round.result);
        }
    }

    static void CheckPoker()
    {
        var hands = new[]
        {
            new[] { Card(2,0), Card(5,1), Card(7,2), Card(9,3), Card(11,0) },
            new[] { Card(2,0), Card(2,1), Card(7,2), Card(9,3), Card(11,0) },
            new[] { Card(2,0), Card(2,1), Card(7,2), Card(7,3), Card(11,0) },
            new[] { Card(2,0), Card(2,1), Card(2,2), Card(9,3), Card(11,0) },
            new[] { Card(2,0), Card(3,1), Card(4,2), Card(5,3), Card(6,0) },
            new[] { Card(2,0), Card(5,0), Card(7,0), Card(9,0), Card(11,0) },
            new[] { Card(2,0), Card(2,1), Card(2,2), Card(9,3), Card(9,0) },
            new[] { Card(2,0), Card(2,1), Card(2,2), Card(2,3), Card(11,0) },
            new[] { Card(2,0), Card(3,0), Card(4,0), Card(5,0), Card(6,0) }
        };
        for (var i = 0; i < hands.Length; i++)
        {
            Assert.AreEqual(i, CasinoRound.PokerCategory(hands[i]));
            if (i > 0) Assert.IsTrue(CasinoRound.PokerScore(hands[i]) > CasinoRound.PokerScore(hands[i - 1]));
        }
        var wheel = new[] { Card(14,0), Card(2,1), Card(3,2), Card(4,3), Card(5,0) };
        Assert.AreEqual(4, CasinoRound.PokerCategory(wheel));
        Assert.IsTrue(CasinoRound.PokerScore(wheel) < CasinoRound.PokerScore(hands[4]));
        var sameRanks = hands[0].Select(c => (c + 13) % 52).ToArray();
        Assert.AreEqual(CasinoRound.PokerScore(hands[0]), CasinoRound.PokerScore(sameRanks));
        Throws<ArgumentException>(() => CasinoRound.PokerScore(new[] { 0, 0, 1, 2, 3 }));
    }

    static int Card(int rank, int suit) => suit * 13 + rank - 2;
    static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new Exception("Exception attendue : " + typeof(T).Name);
    }

    class FixedRandom : System.Random
    {
        readonly double value;
        public FixedRandom(double value) => this.value = value;
        public override double NextDouble() => value;
        public override int Next(int maximum) => (int)(value * maximum);
    }
}
