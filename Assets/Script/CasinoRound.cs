using System;
using System.Collections.Generic;
using System.Linq;

public enum CasinoResult { Playing, Win, Loss, Draw }

public class CasinoRound
{
    public readonly CasinoFloor definition;
    readonly Random random;
    readonly CasinoTexts text;
    readonly List<int> deck;
    public readonly List<int> player = new List<int>();
    public readonly List<int> opponent = new List<int>();
    public int[] memory;
    public bool[] revealed, matched;
    public readonly bool[] pokerSelection = new bool[5];
    public CasinoResult result { get; private set; }
    public string message { get; private set; }
    public int attempts { get; private set; }
    public int pairs { get; private set; }
    public int lastPlayer { get; private set; } = -1;
    public int lastOpponent { get; private set; } = -1;
    public int playerScore { get; private set; }
    public int opponentScore { get; private set; }
    public int rouletteNumber { get; private set; } = -1;
    public int tableCard { get; private set; } = -1;
    int first = -1, second = -1;
    public bool Finished => result != CasinoResult.Playing;
    public bool WaitingForMemoryReset => second >= 0;

    public CasinoRound(CasinoFloor definition, Random random, CasinoTexts text)
    {
        this.definition = definition ?? throw new ArgumentNullException(nameof(definition));
        this.random = random ?? throw new ArgumentNullException(nameof(random));
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        definition.settings.Validate(definition.game);
        deck = Enumerable.Range(0, 52).ToList();
        Shuffle(deck);
        switch (definition.game)
        {
            case CasinoGame.Memory:
                var cards = Enumerable.Range(0, definition.settings.memoryPairs).SelectMany(i => new[] { i, i }).ToList();
                Shuffle(cards);
                memory = cards.ToArray();
                revealed = new bool[memory.Length];
                matched = new bool[memory.Length];
                attempts = definition.settings.memoryAttempts;
                message = text.choosePair;
                break;
            case CasinoGame.Pouilleux:
                deck.Remove(deck.First(c => Rank(c) == 12));
                for (var i = 0; i < deck.Count; i++) (i % 2 == 0 ? player : opponent).Add(deck[i]);
                DiscardPairs(player);
                DiscardPairs(opponent);
                message = text.chooseCard;
                CheckEmptyHands();
                break;
            case CasinoGame.RouletteLite:
                message = text.rouletteInstruction;
                break;
            case CasinoGame.Poker:
                Deal(player, 5);
                Deal(opponent, 5);
                message = text.pokerInstruction;
                break;
            case CasinoGame.Bataille:
            case CasinoGame.President:
                Deal(player, definition.settings.handSize);
                Deal(opponent, definition.settings.handSize);
                if (definition.game == CasinoGame.President)
                {
                    player.Sort((a, b) => PresidentStrength(a).CompareTo(PresidentStrength(b)));
                    opponent.Sort((a, b) => PresidentStrength(a).CompareTo(PresidentStrength(b)));
                }
                message = definition.game == CasinoGame.Bataille ? text.drawInstruction : text.presidentInstruction;
                break;
            default: throw new ArgumentOutOfRangeException(nameof(definition.game));
        }
    }

    public bool Choose(int index)
    {
        if (Finished) return false;
        switch (definition.game)
        {
            case CasinoGame.Memory: return Reveal(index);
            case CasinoGame.Pouilleux:
                if (index < 0 || index >= opponent.Count) return false;
                player.Add(opponent[index]);
                opponent.RemoveAt(index);
                DiscardPairs(player);
                if (CheckEmptyHands()) return true;
                var taken = random.Next(player.Count);
                opponent.Add(player[taken]);
                player.RemoveAt(taken);
                DiscardPairs(opponent);
                CheckEmptyHands();
                return true;
            case CasinoGame.Poker:
                if (index < 0 || index >= player.Count) return false;
                pokerSelection[index] = !pokerSelection[index];
                return true;
            case CasinoGame.President:
                if (index < 0 || index >= player.Count || !CanPlayPresident(player[index]))
                {
                    message = text.invalidMove;
                    return false;
                }
                tableCard = player[index];
                player.RemoveAt(index);
                if (CheckEmptyHands()) return true;
                OpponentPresidentTurn(false);
                return true;
            case CasinoGame.RouletteLite:
                if (index < 0 || index > 2) return false;
                rouletteNumber = random.Next(definition.settings.rouletteNumbers);
                var win = index == 2 ? rouletteNumber == 0 : rouletteNumber != 0 && rouletteNumber % 2 == index;
                result = win ? CasinoResult.Win : CasinoResult.Loss;
                message = text.rouletteResult + " : " + rouletteNumber;
                return true;
            default: return false;
        }
    }

    public bool Primary()
    {
        if (Finished) return false;
        switch (definition.game)
        {
            case CasinoGame.Memory:
                if (!WaitingForMemoryReset) return false;
                revealed[first] = revealed[second] = false;
                first = second = -1;
                message = text.choosePair;
                if (attempts == 0) result = CasinoResult.Loss;
                return true;
            case CasinoGame.Bataille:
                PlayBattle();
                return true;
            case CasinoGame.Poker:
                for (var i = 0; i < 5; i++) if (pokerSelection[i]) player[i] = Draw();
                var repeated = opponent.GroupBy(Rank).Where(g => g.Count() >= 2).Select(g => g.Key).ToArray();
                var keep = repeated.Length > 0 ? opponent.Where(c => repeated.Contains(Rank(c))).ToArray()
                    : opponent.OrderByDescending(Rank).Take(3).ToArray();
                for (var i = 0; i < 5; i++) if (!keep.Contains(opponent[i])) opponent[i] = Draw();
                result = Compare(PokerScore(player), PokerScore(opponent));
                message = text.player + " : " + text.pokerHands[PokerCategory(player)] + " — " +
                    text.opponent + " : " + text.pokerHands[PokerCategory(opponent)];
                return true;
            case CasinoGame.President:
                if (tableCard < 0) return false;
                tableCard = -1;
                OpponentPresidentTurn(true);
                return true;
            default: return false;
        }
    }

    bool Reveal(int index)
    {
        if (index < 0 || index >= memory.Length || revealed[index] || matched[index] || WaitingForMemoryReset)
            return false;
        revealed[index] = true;
        if (first < 0) { first = index; return true; }
        second = index;
        attempts--;
        if (memory[first] == memory[second])
        {
            matched[first] = matched[second] = true;
            pairs++;
            first = second = -1;
            message = text.match;
            if (pairs == definition.settings.memoryPairs) result = CasinoResult.Win;
            else if (attempts == 0) result = CasinoResult.Loss;
        }
        else message = text.mismatch;
        return true;
    }

    void PlayBattle()
    {
        var pot = 0;
        var comparison = 0;
        while (player.Count > 0 && opponent.Count > 0)
        {
            lastPlayer = TakeFirst(player);
            lastOpponent = TakeFirst(opponent);
            pot += 2;
            comparison = Rank(lastPlayer).CompareTo(Rank(lastOpponent));
            if (comparison != 0) break;
            if (player.Count > 1 && opponent.Count > 1)
            {
                TakeFirst(player);
                TakeFirst(opponent);
                pot += 2;
            }
        }
        if (comparison > 0) playerScore += pot;
        else if (comparison < 0) opponentScore += pot;
        else { playerScore += pot / 2; opponentScore += pot / 2; }
        message = text.player + " : " + playerScore + " — " + text.opponent + " : " + opponentScore;
        if (player.Count == 0 || opponent.Count == 0) result = Compare(playerScore, opponentScore);
    }

    public void ConcedeTrick()
    {
        if (definition.game != CasinoGame.President || Finished) return;
        tableCard = -1;
        message = text.opponentPassed;
    }

    public bool CanPlayPresident(int card) => tableCard < 0 || PresidentStrength(card) > PresidentStrength(tableCard);

    void OpponentPresidentTurn(bool leads)
    {
        var legal = opponent.Where(CanPlayPresident).OrderBy(PresidentStrength).ToArray();
        if (legal.Length == 0 || (!leads && random.Next(100) < definition.settings.opponentPassPercent))
        {
            tableCard = -1;
            message = text.opponentPassed;
            return;
        }
        tableCard = legal[0];
        opponent.Remove(tableCard);
        message = text.presidentInstruction;
        CheckEmptyHands();
    }

    bool CheckEmptyHands()
    {
        if (player.Count == 0) result = CasinoResult.Win;
        else if (opponent.Count == 0) result = CasinoResult.Loss;
        return Finished;
    }

    public static void DiscardPairs(List<int> hand)
    {
        var remaining = hand.GroupBy(Rank).Where(g => g.Count() % 2 != 0).Select(g => g.Last()).ToArray();
        hand.Clear();
        hand.AddRange(remaining);
    }

    void Deal(List<int> hand, int count) { for (var i = 0; i < count; i++) hand.Add(Draw()); }
    int Draw() { var index = deck.Count - 1; var card = deck[index]; deck.RemoveAt(index); return card; }
    static int TakeFirst(List<int> hand) { var card = hand[0]; hand.RemoveAt(0); return card; }
    void Shuffle(List<int> cards)
    {
        for (var i = cards.Count - 1; i > 0; i--)
        {
            var other = random.Next(i + 1);
            var card = cards[i]; cards[i] = cards[other]; cards[other] = card;
        }
    }

    public static int Rank(int card) => card % 13 + 2;
    public static int PresidentStrength(int card) => Rank(card) == 2 ? 15 : Rank(card);
    static CasinoResult Compare(long player, long opponent) => player > opponent ? CasinoResult.Win :
        player < opponent ? CasinoResult.Loss : CasinoResult.Draw;
    public static int PokerCategory(IReadOnlyList<int> hand) => (int)(PokerScore(hand) / 759375);

    public static long PokerScore(IReadOnlyList<int> hand)
    {
        if (hand == null || hand.Count != 5 || hand.Distinct().Count() != 5 || hand.Any(c => c < 0 || c >= 52))
            throw new ArgumentException("Une main de poker doit contenir cinq cartes distinctes.");
        var ranks = hand.Select(Rank).OrderByDescending(r => r).ToArray();
        var groups = ranks.GroupBy(r => r).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).ToArray();
        var flush = hand.All(c => c / 13 == hand[0] / 13);
        var straight = ranks.Distinct().Count() == 5 && ranks[0] - ranks[4] == 4 ? ranks[0] :
            ranks.SequenceEqual(new[] { 14, 5, 4, 3, 2 }) ? 5 : 0;
        var category = 0;
        int[] kickers;
        if (flush && straight > 0) { category = 8; kickers = new[] { straight }; }
        else if (groups[0].Count() == 4) { category = 7; kickers = groups.Select(g => g.Key).ToArray(); }
        else if (groups[0].Count() == 3 && groups[1].Count() == 2) { category = 6; kickers = groups.Select(g => g.Key).ToArray(); }
        else if (flush) { category = 5; kickers = ranks; }
        else if (straight > 0) { category = 4; kickers = new[] { straight }; }
        else if (groups[0].Count() == 3) { category = 3; kickers = groups.Select(g => g.Key).ToArray(); }
        else if (groups[0].Count() == 2 && groups[1].Count() == 2) { category = 2; kickers = groups.Select(g => g.Key).ToArray(); }
        else if (groups[0].Count() == 2) { category = 1; kickers = groups.Select(g => g.Key).ToArray(); }
        else kickers = ranks;
        long score = category;
        for (var i = 0; i < 5; i++) score = score * 15 + (i < kickers.Length ? kickers[i] : 0);
        return score;
    }
}
