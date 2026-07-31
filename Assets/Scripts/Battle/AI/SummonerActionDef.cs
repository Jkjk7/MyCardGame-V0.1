public enum SummonerActionType
{
    Summon,
    Ability
}

public class SummonerActionDef
{
    public string actionId;
    public SummonerActionType actionType;
    public string cardId;
    public string abilityId;
    public int summonCount = 1;
    public float baseWeight = 1f;
}
