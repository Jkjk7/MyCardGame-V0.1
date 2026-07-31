using System.Collections.Generic;

public static class ShopNodeHandler
{
    public static void Open(INodePanelView view, MapNode node, RunState run)
    {
        view.SetCurrentNode(node);
        BuildShop(view, node, run);
    }

    public static void BuildShop(INodePanelView view, MapNode node, RunState run)
    {
        ChapterDefinition chapter = run.Chapter;
        ShopInventory inventory = ShopInventory.Generate(run.seed + node.id, run.relicIds);
        view.SetBody($"商店\n金币: {run.gold}\n删卡费用: {chapter.removeCardCost}");
        view.ClearButtons();
        view.ClearFooterButtons();

        foreach (ShopCardOffer offer in inventory.cards)
        {
            ShopCardOffer captured = offer;
            view.AddButton($"{CardRewardPool.GetDisplayName(offer.cardId)} [{captured.RarityLabel}] ({captured.Price}金)", () =>
            {
                if (run.gold < captured.Price)
                    return;
                run.gold -= captured.Price;
                run.deckIds.Add(captured.cardId);
                BuildShop(view, node, run);
            });
        }

        foreach (RelicDefinition relic in inventory.relics)
        {
            RelicDefinition captured = relic;
            view.AddButton($"{relic.displayName} [{captured.RarityLabel}] ({captured.Price}金)", () =>
            {
                if (run.gold < captured.Price || run.relicIds.Contains(captured.id))
                    return;
                run.gold -= captured.Price;
                run.relicIds.Add(captured.id);
                BuildShop(view, node, run);
            });
        }

        bool canRemoveCard = run.gold >= chapter.removeCardCost && run.deckIds.Count > 0;
        view.AddFooterButton(
            canRemoveCard ? $"删卡 ({chapter.removeCardCost}金)" : $"删卡 ({chapter.removeCardCost}金，金币或卡组不足)",
            () => OpenRemoveCard(view, node, run));
        view.AddFooterButton("离开", view.CompleteAndClose);
        view.Show();
    }

    private static void OpenRemoveCard(INodePanelView view, MapNode node, RunState run)
    {
        ChapterDefinition chapter = run.Chapter;
        if (run.gold < chapter.removeCardCost || run.deckIds.Count == 0)
            return;

        view.SetBody($"删卡\n费用: {chapter.removeCardCost}金\n当前金币: {run.gold}\n选择要移除的卡牌");
        view.ClearButtons();
        view.ClearFooterButtons();

        var seen = new HashSet<string>();
        foreach (string cardId in run.deckIds)
        {
            if (!seen.Add(cardId))
                continue;

            string captured = cardId;
            view.AddButton(CardRewardPool.GetDisplayName(cardId), () =>
            {
                run.gold -= chapter.removeCardCost;
                run.deckIds.Remove(captured);
                view.CompleteAndClose();
            });
        }

        view.AddFooterButton("返回商店", () => BuildShop(view, node, run));
        view.AddFooterButton("离开", view.CompleteAndClose);
        view.Show();
    }
}
