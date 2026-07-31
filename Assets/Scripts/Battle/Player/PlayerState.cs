using System.Collections.Generic;

public class PlayerState
{
    public PlayerClass playerClass;
    public List<string> currentDeckIds;
    public List<PassiveEffect> tempPassives;
    public int currentHp;
    public int maxHp;

    public static PlayerState CreateNew(PlayerClass playerClass, int maxHp = 100)
    {
        return new PlayerState
        {
            playerClass = playerClass,
            currentDeckIds = new List<string>(playerClass.startingDeckIds),
            tempPassives = new List<PassiveEffect>(),
            maxHp = maxHp,
            currentHp = maxHp
        };
    }

    public void RegisterAllPassives()
    {
        foreach (PassiveEffect passive in playerClass.passives)
            passive.Register();

        foreach (PassiveEffect passive in tempPassives)
            passive.Register();
    }
}
