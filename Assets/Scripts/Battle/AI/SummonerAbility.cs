public abstract class SummonerAbility
{
    public string abilityId;
    public string displayName;

    public abstract bool CanExecute(Board board, BattleContext ctx);

    public abstract void Execute(Board board, BattleContext ctx);

    /// <summary>参与召唤者行动池加权时的额外系数；返回 0 表示不可选。</summary>
    public virtual float GetActionWeight(Board board, BattleContext ctx)
    {
        return CanExecute(board, ctx) ? 1f : 0f;
    }
}
