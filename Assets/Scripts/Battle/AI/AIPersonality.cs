public class AIPersonality
{
    public string personalityName;
    public float directDamageToPlayerWeight;
    public float clearBoardWeight;

    public static AIPersonality Aggressive() => new AIPersonality
    {
        personalityName = "激进打脸",
        directDamageToPlayerWeight = 0.8f,
        clearBoardWeight = 0.1f
    };

    public static AIPersonality Clearer() => new AIPersonality
    {
        personalityName = "清场压制",
        directDamageToPlayerWeight = 0.1f,
        clearBoardWeight = 0.8f
    };

    public static AIPersonality Balanced() => new AIPersonality
    {
        personalityName = "均衡",
        directDamageToPlayerWeight = 0.4f,
        clearBoardWeight = 0.4f
    };
}
