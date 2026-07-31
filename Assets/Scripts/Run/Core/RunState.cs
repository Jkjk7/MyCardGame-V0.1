using System.Collections.Generic;

public class RunState
{
    public string chapterId = ChapterPaths.Id;
    public int seed;
    public int currentHp;
    public int maxHp;
    public int gold;
    public string playerClassId;
    public List<string> deckIds = new List<string>();
    public List<string> relicIds = new List<string>();
    public MapGraph map;
    public int currentNodeId = -1;
    public int completedCombatCount;
    public bool runCompleted;
    public bool runFailed;

    public ChapterDefinition Chapter => ChapterDatabase.Get(chapterId);

    public static RunState CreateNew(string classId, int seed, string chapterId = ChapterPaths.Id)
    {
        PlayerClass playerClass = ResolveClass(classId);
        ChapterDefinition chapter = ChapterDatabase.Get(chapterId);
        var state = new RunState
        {
            chapterId = chapterId,
            seed = seed,
            playerClassId = classId,
            currentHp = chapter.startingHp,
            maxHp = chapter.startingHp,
            gold = chapter.startingGold,
            deckIds = new List<string>(playerClass.startingDeckIds),
            relicIds = new List<string>(),
            map = MapGenerator.Generate(chapter, seed),
            currentNodeId = -1
        };
        state.map.InitializeNavigation(state.currentNodeId);
        return state;
    }

    public static PlayerClass ResolveClass(string classId)
    {
        if (classId == "ranger" || string.IsNullOrEmpty(classId))
            return PlayerClass.Ranger();
        return PlayerClass.Ranger();
    }

    public PlayerState ToPlayerState()
    {
        PlayerClass cls = ResolveClass(playerClassId);
        return new PlayerState
        {
            playerClass = cls,
            currentDeckIds = new List<string>(deckIds),
            tempPassives = RelicPassiveFactory.CreatePassives(relicIds),
            maxHp = maxHp,
            currentHp = currentHp
        };
    }

    public void SyncHpFromBattle(int remainingHp)
    {
        currentHp = UnityEngine.Mathf.Clamp(remainingHp, 0, maxHp);
    }
}
