using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CasinoGameView : MonoBehaviour
{
    public CasinoTableController owner;
    public TMP_FontAsset font;
    public Sprite rounded;
    readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();
    RectTransform root;
    bool showingRules, started;
    CasinoTexts Texts => owner.configuration != null && owner.configuration.texts != null ? owner.configuration.texts : fallback;
    readonly CasinoTexts fallback = new CasinoTexts();
    CasinoRound Round => owner.Round;

    public Button FindButton(string id) => buttons.TryGetValue(id, out var button) ? button : null;
    public void OpenRound() { started = false; showingRules = true; Render(); }
    public void ShowRules() { showingRules = true; Render(); }

    public void Clear()
    {
        buttons.Clear();
        if (root == null) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        root.gameObject.SetActive(false);
        if (Application.isPlaying) Destroy(root.gameObject);
        else DestroyImmediate(root.gameObject);
        root = null;
    }

    public void Render()
    {
        Clear();
        root = Rect("Jeu", owner.gameArea, Vector2.zero, Vector2.one);
        var panel = root.gameObject.AddComponent<Image>();
        panel.sprite = rounded;
        panel.type = Image.Type.Sliced;
        panel.color = new Color(.15f, .045f, .075f, .98f);
        panel.raycastTarget = false;
        if (Round == null)
        {
            Label(owner.Error, new Vector2(.04f, .3f), new Vector2(.96f, .9f), 23);
            Button("menu", Texts.menu, new Vector2(.35f, .04f), new Vector2(.65f, .15f), owner.ReturnToMenu);
            return;
        }
        Label(owner.floor.displayName, new Vector2(.02f, .89f), new Vector2(.98f, .99f), 27);
        if (showingRules)
        {
            Label(owner.floor.rules, new Vector2(.06f, .28f), new Vector2(.94f, .85f), 24);
            Button("start", started ? Texts.resume : Texts.start, new Vector2(.34f, .12f), new Vector2(.66f, .25f),
                () => { showingRules = false; started = true; Render(); });
            Button("menu", Texts.menu, new Vector2(.02f, .03f), new Vector2(.18f, .13f), owner.ReturnToMenu);
            DialogueButton();
            return;
        }

        var outcome = Round.result == CasinoResult.Win ? Texts.won : Round.result == CasinoResult.Loss ? Texts.lost :
            Round.result == CasinoResult.Draw ? Texts.tied : string.Empty;
        Label(outcome + (outcome.Length > 0 ? "  " : "") + Round.message,
            new Vector2(.02f, .76f), new Vector2(.98f, .89f), 19);
        switch (owner.floor.game)
        {
            case CasinoGame.Memory: Memory(); break;
            case CasinoGame.Pouilleux:
                CardGrid(Round.opponent, .39f, .73f, true, true);
                Label(Texts.player + " : " + string.Join("  ", Round.player.Select(CardName)),
                    new Vector2(.03f, .19f), new Vector2(.97f, .34f), 23);
                break;
            case CasinoGame.RouletteLite:
                var bets = new[] { Texts.even, Texts.odd, Texts.zero };
                for (var i = 0; i < bets.Length; i++)
                {
                    var choice = i;
                    var favorable = i == 2 ? 1 : Enumerable.Range(1, owner.floor.settings.rouletteNumbers - 1).Count(n => n % 2 == i);
                    var caption = bets[i] + "\n" + (100f * favorable / owner.floor.settings.rouletteNumbers).ToString("0.#") + " %";
                    Button("bet-" + i, caption, new Vector2(.13f + i * .26f, .35f), new Vector2(.35f + i * .26f, .61f),
                        () => Choose(choice), !Round.Finished);
                }
                break;
            case CasinoGame.Poker:
                CardGrid(Round.opponent, .50f, .72f, !Round.Finished, false);
                CardGrid(Round.player, .24f, .46f, false, true);
                break;
            case CasinoGame.Bataille:
                Label(Texts.player + "\n" + (Round.lastPlayer < 0 ? Texts.hiddenCard : CardName(Round.lastPlayer)),
                    new Vector2(.13f, .3f), new Vector2(.45f, .72f), 31);
                Label(Texts.opponent + "\n" + (Round.lastOpponent < 0 ? Texts.hiddenCard : CardName(Round.lastOpponent)),
                    new Vector2(.55f, .3f), new Vector2(.87f, .72f), 31);
                break;
            case CasinoGame.President:
                Label(Texts.opponent + " : " + Round.opponent.Count + "     " +
                    (Round.tableCard < 0 ? "—" : CardName(Round.tableCard)),
                    new Vector2(.1f, .57f), new Vector2(.9f, .72f), 27);
                CardGrid(Round.player, .21f, .54f, false, true);
                break;
        }
        Footer();
    }

    void Memory()
    {
        Label(Texts.pairs + " : " + Round.pairs + "/" + owner.floor.settings.memoryPairs + "    " +
            Texts.remainingAttempts + " : " + Round.attempts, new Vector2(.05f, .17f), new Vector2(.95f, .24f), 17);
        var rows = Mathf.CeilToInt(Round.memory.Length / 4f);
        for (var i = 0; i < Round.memory.Length; i++)
        {
            var index = i;
            var x = .14f + i % 4 * .18f;
            var y = .73f - (i / 4 + 1) * (.47f / rows);
            Button("card-" + i, Round.revealed[i] ? new[] { "A", "K", "Q", "J", "10", "9", "8", "7" }[Round.memory[i]] : Texts.hiddenCard,
                new Vector2(x, y), new Vector2(x + .15f, y + .41f / rows), () => Choose(index),
                !Round.Finished && !Round.matched[i] && !Round.revealed[i] && !Round.WaitingForMemoryReset);
        }
    }

    void CardGrid(IReadOnlyList<int> cards, float bottom, float top, bool hidden, bool clickable)
    {
        var columns = Mathf.Min(8, Mathf.Max(1, cards.Count));
        var rows = Mathf.CeilToInt(cards.Count / (float)columns);
        var width = Mathf.Min(.15f, .9f / columns);
        for (var i = 0; i < cards.Count; i++)
        {
            var index = i;
            var row = i / columns;
            var x = .5f - columns * width * .5f + i % columns * width;
            var y = top - (row + 1) * (top - bottom) / Mathf.Max(1, rows);
            var selected = owner.floor.game == CasinoGame.Poker && clickable && Round.pokerSelection[i];
            var caption = hidden ? Texts.hiddenCard : CardName(cards[i]);
            if (selected) caption += "\n" + Texts.selected;
            var id = (clickable ? "card-" : "opponent-") + i;
            var legal = owner.floor.game != CasinoGame.President || Round.CanPlayPresident(cards[i]);
            Button(id, caption, new Vector2(x + .004f, y + .01f), new Vector2(x + width - .004f,
                y + (top - bottom) / Mathf.Max(1, rows) - .01f), () => Choose(index), clickable && !Round.Finished && legal);
        }
    }

    void Footer()
    {
        Button("menu", Texts.menu, new Vector2(.02f, .03f), new Vector2(.17f, .14f), owner.ReturnToMenu);
        Button("rules", Texts.rules, new Vector2(.19f, .03f), new Vector2(.34f, .14f), ShowRules);
        DialogueButton();
        if (Round.Finished)
        {
            Button("retry", Texts.retry, new Vector2(.52f, .03f), new Vector2(.72f, .14f), owner.RestartRound);
            Button("next", Texts.next, new Vector2(.74f, .03f), new Vector2(.98f, .14f), owner.NextGame);
            return;
        }
        var game = owner.floor.game;
        var primary = game == CasinoGame.Memory ? Texts.continueAction : game == CasinoGame.Poker ? Texts.exchange :
            game == CasinoGame.President ? Texts.pass : Texts.drawCards;
        if (game == CasinoGame.Memory && !Round.WaitingForMemoryReset || game == CasinoGame.Pouilleux || game == CasinoGame.RouletteLite)
            return;
        Button("primary", primary, new Vector2(.55f, .03f), new Vector2(.98f, .14f),
            () => { if (Round.Primary()) Render(); }, game != CasinoGame.President || Round.tableCard >= 0);
    }

    void Choose(int index) { if (Round.Choose(index)) Render(); }

    void DialogueButton()
    {
        if (owner.floor.dialogue != null && owner.floor.dialogue.Length > 0)
            Button("dialogue", Texts.dialogueAction, new Vector2(.36f, .03f), new Vector2(.5f, .14f), owner.ShowDialogue);
    }

    static string CardName(int card)
    {
        var rank = CasinoRound.Rank(card);
        return (rank == 14 ? "A" : rank == 13 ? "K" : rank == 12 ? "Q" : rank == 11 ? "J" : rank.ToString()) +
            new[] { "♣", "♦", "♥", "♠" }[card / 13];
    }

    void Label(string value, Vector2 min, Vector2 max, float size)
    {
        var label = Rect("Texte", root, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.color = new Color(1, .95f, .84f);
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
    }

    Button Button(string id, string caption, Vector2 min, Vector2 max, Action action, bool enabled = true)
    {
        var rect = Rect(id, root, min, max);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = new Color(.97f, .90f, .75f);
        var button = rect.gameObject.AddComponent<Button>();
        button.interactable = enabled;
        var colors = button.colors;
        colors.selectedColor = new Color(.65f, .8f, 1);
        button.colors = colors;
        button.onClick.AddListener(() => action());
        buttons.Add(id, button);
        var label = Rect("Texte", rect, Vector2.zero, Vector2.one).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = caption;
        label.fontSize = id.StartsWith("card-") || id.StartsWith("opponent-") ? 21 : 18;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12;
        label.fontSizeMax = label.fontSize;
        label.color = new Color(.17f, .04f, .07f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        if (enabled && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
        return button;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
