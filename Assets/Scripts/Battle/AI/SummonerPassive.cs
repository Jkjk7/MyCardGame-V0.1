public abstract class SummonerPassive
{
    public string passiveId;

    public virtual void OnBattleStart(Board board, BattleContext ctx) { }

    public virtual bool HasHalfHpTrigger => false;

    public virtual void OnHalfHp(Board board, BattleContext ctx) { }
}
