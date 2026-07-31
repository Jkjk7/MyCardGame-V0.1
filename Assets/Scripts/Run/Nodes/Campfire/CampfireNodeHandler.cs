using UnityEngine;

public static class CampfireNodeHandler
{
    public static void Open(INodePanelView view, MapNode node, RunState run)
    {
        view.SetCurrentNode(node);
        ChapterDefinition chapter = run.Chapter;
        int healPercent = Mathf.RoundToInt(chapter.campfireHealRatio * 100f);
        view.SetBody($"篝火\n当前 HP: {run.currentHp}/{run.maxHp}\n恢复 {healPercent}% 最大生命值");
        view.ClearButtons();
        view.ClearFooterButtons();
        view.AddButton("休息", () =>
        {
            int heal = Mathf.Max(1, Mathf.RoundToInt(run.maxHp * chapter.campfireHealRatio));
            run.currentHp = Mathf.Min(run.maxHp, run.currentHp + heal);
            view.CompleteAndClose();
        });
        view.AddButton("离开", view.CompleteAndClose);
        view.Show();
    }
}
