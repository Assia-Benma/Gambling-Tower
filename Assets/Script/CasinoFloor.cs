using UnityEngine;

public enum CasinoGame { Memory, Pouilleux, RouletteLite, Poker, Bataille, President }

[CreateAssetMenu(menuName = "Gambling Tower/Jeu")]
public class CasinoFloor : ScriptableObject
{
    public string displayName;
    public CasinoGame game;
    public bool available = true;
    [Min(0)] public float drawWeight = 1;
    [TextArea(3, 10)] public string rules;
    public CasinoRules settings = new CasinoRules();
    public Sprite background;
    public Sprite[] dealerSprites = new Sprite[0];
    [TextArea(2, 6)] public string[] dialogue = new string[0];
    public GameObject gamePrefab;
}

[System.Serializable]
public class CasinoRules
{
    [Range(2, 8)] public int memoryPairs = 4;
    [Min(1)] public int memoryAttempts = 12;
    [Range(2, 37)] public int rouletteNumbers = 37;
    [Range(2, 26)] public int handSize = 8;
    [Range(0, 100)] public int opponentPassPercent;

    public void Validate(CasinoGame game)
    {
        if (memoryPairs < 2 || memoryPairs > 8 || memoryAttempts < 1 ||
            rouletteNumbers < 2 || rouletteNumbers > 37 || handSize < 2 || handSize > 26 ||
            opponentPassPercent < 0 || opponentPassPercent > 100)
            throw new System.InvalidOperationException("Un réglage de jeu est hors limites.");
        if (game == CasinoGame.Memory && memoryAttempts < memoryPairs)
            throw new System.InvalidOperationException("Le Memory doit autoriser au moins un essai par paire.");
    }
}
