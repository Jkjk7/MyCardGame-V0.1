using System.Collections.Generic;

public class PlayerClass
{
    public string className;
    public List<string> startingDeckIds;
    public List<PassiveEffect> passives;

    public static PlayerClass Ranger()
    {
        return new PlayerClass
        {
            className = "Ranger",
            startingDeckIds = new List<string>
            {
                "ranger_claude",
                "ranger_claude",
                "ranger_cursor",
                "ranger_cursor",
                "ranger_move",
                "ranger_move",
                "ranger_draw_two",
                "ranger_empower",
            },
            passives = new List<PassiveEffect>
            {
                new RangerMovePassive(extra: 1)
            }
        };
    }
}
