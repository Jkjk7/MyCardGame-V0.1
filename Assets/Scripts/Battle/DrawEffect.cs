using UnityEngine;

public class DrawEffect : SpellEffect
{
    public int drawCount;

    public override void Execute(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        string spellName = ctx.playingCard != null ? ctx.playingCard.name : "法术";
        Debug.Log($"[打出法术] {spellName} → 抽 {drawCount} 张牌");

        ctx.battleManager.DrawCards(drawCount);
    }

    public override SpellEffect Clone()
    {
        var clone = new DrawEffect { drawCount = drawCount };
        CopyTargetFlagsTo(clone);
        return clone;
    }
}
